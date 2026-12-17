using System.Numerics;

internal static class AvalancheExperiment
{
    private const int PairsPerLength = 25_000;
    private const int Seed = 6;
    private const int DigestHexDigits = 64;
    private const int DigestBits = DigestHexDigits * 4;

    internal static void Run()
    {
        const string outputDirectory = "experiments/avalanche";
        Directory.CreateDirectory(outputDirectory);

        using StreamWriter results = new(Path.Combine(outputDirectory, "results.csv"));
        results.WriteLine("length_bytes,pairs,bit_min_pct,bit_max_pct,bit_mean_pct,hex_min_pct,hex_max_pct,hex_mean_pct");

        Random random = new(Seed);
        int[] lengths = [10, 100, 500, 1_000];
        int[] frequencies = new int[DigestBits + 1];

        DifferenceStatistics overallBits = new(DigestBits);
        DifferenceStatistics overallHex = new(DigestHexDigits);

        foreach (int length in lengths)
        {
            var (bits, hex) = MeasureLength(random, length, frequencies);
            overallBits.Merge(bits);
            overallHex.Merge(hex);

            results.WriteLine(FormattableString.Invariant(
                $"{length},{PairsPerLength},{bits.ToCsv()},{hex.ToCsv()}"));
        }

        int totalPairs = PairsPerLength * lengths.Length;
        results.WriteLine(FormattableString.Invariant(
            $"all,{totalPairs},{overallBits.ToCsv()},{overallHex.ToCsv()}"));

        WriteHistogram(Path.Combine(outputDirectory, "histogram.csv"), frequencies);
    }

    private static (DifferenceStatistics Bits, DifferenceStatistics HexDigits) MeasureLength(
        Random random, int length, int[] frequencies)
    {
        byte[] input = new byte[length];
        DifferenceStatistics bits = new(DigestBits);
        DifferenceStatistics hex = new(DigestHexDigits);

        for (int pair = 0; pair < PairsPerLength; pair++)
        {
            AsciiExperimentInput.Fill(random, input);
            string originalDigest = SimpleHash.ComputeHash(input);

            ReplaceRandomCharacter(random, input);
            string modifiedDigest = SimpleHash.ComputeHash(input);

            var (bitDifference, hexDifference) = CountDifferences(originalDigest, modifiedDigest);
            bits.Add(bitDifference);
            hex.Add(hexDifference);
            frequencies[bitDifference]++;
        }

        return (bits, hex);
    }

    private static void ReplaceRandomCharacter(Random random, Span<byte> input)
    {
        int position = random.Next(input.Length);
        byte original = input[position];
        byte replacement;

        do
        {
            replacement = AsciiExperimentInput.NextByte(random);
        }
        while (replacement == original);

        input[position] = replacement;
    }

    private static void WriteHistogram(string path, int[] frequencies)
    {
        using StreamWriter histogram = new(path);
        histogram.WriteLine("differing_bits,bit_difference_pct,pairs");

        for (int difference = 0; difference < frequencies.Length; difference++)
        {
            double percentage = 100.0 * difference / DigestBits;
            histogram.WriteLine(FormattableString.Invariant(
                $"{difference},{percentage:F6},{frequencies[difference]}"));
        }
    }

    private static (int Bits, int HexDigits) CountDifferences(string first, string second)
    {
        int hexDigits = 0;
        for (int index = 0; index < first.Length; index++)
        {
            if (first[index] != second[index])
            {
                hexDigits++;
            }
        }

        byte[] firstBytes = Convert.FromHexString(first);
        byte[] secondBytes = Convert.FromHexString(second);
        int bits = 0;
        for (int index = 0; index < firstBytes.Length; index++)
        {
            uint differentBits = (uint)(firstBytes[index] ^ secondBytes[index]);
            bits += BitOperations.PopCount(differentBits);
        }

        return (bits, hexDigits);
    }

    private sealed class DifferenceStatistics(int positions)
    {
        private int minimum = int.MaxValue;
        private int maximum;
        private long sum;
        private int count;

        internal void Add(int difference)
        {
            minimum = Math.Min(minimum, difference);
            maximum = Math.Max(maximum, difference);
            sum += difference;
            count++;
        }

        internal void Merge(DifferenceStatistics other)
        {
            minimum = Math.Min(minimum, other.minimum);
            maximum = Math.Max(maximum, other.maximum);
            sum += other.sum;
            count += other.count;
        }

        internal string ToCsv()
        {
            double minimumPercent = 100.0 * minimum / positions;
            double maximumPercent = 100.0 * maximum / positions;
            double meanPercent = 100.0 * sum / count / positions;

            return FormattableString.Invariant($"{minimumPercent:F6},{maximumPercent:F6},{meanPercent:F6}");
        }
    }
}
