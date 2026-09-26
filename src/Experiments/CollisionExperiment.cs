using System.Text;

internal static class CollisionExperiment
{
    private const int PairsPerLength = 100_000;
    private const int Seed = 5;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    internal static void Run()
    {
        const string outputDirectory = "experiments/collisions";
        Directory.CreateDirectory(outputDirectory);
        using StreamWriter results = new(Path.Combine(outputDirectory, "results.csv"));
        using StreamWriter examples = new(Path.Combine(outputDirectory, "examples.csv"));
        results.WriteLine("sample,length_bytes,pairs_checked,pair_collisions,distinct_inputs,collision_groups");
        examples.WriteLine("sample,length_bytes,hash,input_a,input_b");

        Random random = new(Seed);
        int[] lengths = [10, 100, 500, 1_000];
        foreach (int length in lengths)
        {
            CollisionSet randomInputs = new("random", length, examples);
            int pairCollisions = CheckRandomPairs(random, length, randomInputs);
            results.WriteLine(FormattableString.Invariant(
                $"random,{length},{PairsPerLength},{pairCollisions},{randomInputs.DistinctInputs},{randomInputs.CollisionGroups}"));
            Console.WriteLine(
                $"{length} bytes, random: {pairCollisions}/{PairsPerLength} pair collisions, " +
                $"{randomInputs.DistinctInputs} distinct inputs, {randomInputs.CollisionGroups} collision groups");

            CollisionSet structuredInputs = new("structured", length, examples);
            CheckStructuredInputs(length, structuredInputs);
            results.WriteLine(FormattableString.Invariant(
                $"structured,{length},,,{structuredInputs.DistinctInputs},{structuredInputs.CollisionGroups}"));
            Console.WriteLine(
                $"{length} bytes, structured: {structuredInputs.DistinctInputs} distinct inputs, " +
                $"{structuredInputs.CollisionGroups} collision groups");
        }
    }

    private static int CheckRandomPairs(Random random, int length, CollisionSet inputs)
    {
        byte[] first = new byte[length];
        byte[] second = new byte[length];
        int pairCollisions = 0;

        for (int pair = 0; pair < PairsPerLength; pair++)
        {
            FillRandomInput(random, first);
            do
            {
                FillRandomInput(random, second);
            }
            while (first.AsSpan().SequenceEqual(second));

            string firstHash = SimpleHash.ComputeHash(first);
            string secondHash = SimpleHash.ComputeHash(second);
            if (firstHash == secondHash)
                pairCollisions++;

            inputs.Add(firstHash, first);
            inputs.Add(secondHash, second);
        }

        return pairCollisions;
    }

    private static void FillRandomInput(Random random, byte[] input)
    {
        for (int index = 0; index < input.Length; index++)
            input[index] = (byte)Alphabet[random.Next(Alphabet.Length)];
    }

    private static void CheckStructuredInputs(int length, CollisionSet inputs)
    {
        string aBlock = new('a', length / 2);
        string bBlock = new('b', length / 2);
        string alternating = string.Concat(Enumerable.Repeat("ab", length / 2));
        string reversedAlternating = string.Concat(Enumerable.Repeat("ba", length / 2));
        string[] patterns = [aBlock + aBlock, bBlock + bBlock, alternating, reversedAlternating,
            aBlock + bBlock, bBlock + aBlock];

        foreach (string pattern in patterns)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(pattern);
            inputs.Add(SimpleHash.ComputeHash(bytes), bytes);
        }
    }

    private sealed class CollisionSet(string sample, int length, StreamWriter examples)
    {
        private readonly Dictionary<string, List<byte[]>> inputsByHash = new(StringComparer.Ordinal);

        internal int DistinctInputs { get; private set; }
        internal int CollisionGroups { get; private set; }

        internal void Add(string hash, byte[] input)
        {
            if (!inputsByHash.TryGetValue(hash, out List<byte[]>? matches))
            {
                inputsByHash.Add(hash, [input.ToArray()]);
                DistinctInputs++;
                return;
            }

            foreach (byte[] previous in matches)
            {
                if (input.AsSpan().SequenceEqual(previous))
                    return;
            }

            if (matches.Count == 1)
            {
                CollisionGroups++;
                examples.WriteLine(FormattableString.Invariant(
                    $"{sample},{length},{hash},{Encoding.ASCII.GetString(matches[0])},{Encoding.ASCII.GetString(input)}"));
            }

            matches.Add(input.ToArray());
            DistinctInputs++;
        }
    }
}
