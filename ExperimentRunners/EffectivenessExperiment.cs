using System.Diagnostics;
using System.Globalization;

internal static class EffectivenessExperiment
{
    private const int HashesPerBatch = 10000;
    private const int MeasurementCount = 5;

    internal static void Run()
    {
        byte[] fileBytes = File.ReadAllBytes("experiments/effectiveness/konstitucija.txt");
        List<int> lineEndOffsets = FindLineEndOffsets(fileBytes);

        using StreamWriter resultsFile = new("experiments/effectiveness/results.csv");
        resultsFile.WriteLine("lines,bytes,batch1_ms,batch2_ms,batch3_ms,batch4_ms,batch5_ms,mean_us,min_us,max_us");

        WarmUp(fileBytes);

        for (int lineCount = 1; ; lineCount = Math.Min(lineCount * 2, lineEndOffsets.Count))
        {
            byte[] prefixBytes = fileBytes[..lineEndOffsets[lineCount - 1]];
            double[] batchMilliseconds = MeasureBatches(prefixBytes);
            WriteResults(resultsFile, lineCount, prefixBytes.Length, batchMilliseconds);

            if (lineCount == lineEndOffsets.Count)
                break;
        }
    }

    private static List<int> FindLineEndOffsets(byte[] fileBytes)
    {
        List<int> lineEndOffsets = [];
        for (int byteIndex = 0; byteIndex < fileBytes.Length; byteIndex++)
        {
            if (fileBytes[byteIndex] == (byte)'\n')
                lineEndOffsets.Add(byteIndex + 1);
        }
        if (lineEndOffsets.Count == 0 || lineEndOffsets[^1] != fileBytes.Length)
            lineEndOffsets.Add(fileBytes.Length);

        return lineEndOffsets;
    }

    private static void WarmUp(byte[] fileBytes)
    {
        const int warmupBatches = 5;
        const int hashesPerWarmupBatch = 1000;
        string lastHash = "";
        for (int batchIndex = 0; batchIndex < warmupBatches; batchIndex++)
        {
            for (int hashIndex = 0; hashIndex < hashesPerWarmupBatch; hashIndex++)
                lastHash = SimpleHash.ComputeHash(fileBytes);
        }
        GC.KeepAlive(lastHash);
    }

    private static double[] MeasureBatches(byte[] inputBytes)
    {
        double[] batchMilliseconds = new double[MeasurementCount];
        string lastHash = "";
        for (int batchIndex = 0; batchIndex < MeasurementCount; batchIndex++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            for (int hashIndex = 0; hashIndex < HashesPerBatch; hashIndex++)
                lastHash = SimpleHash.ComputeHash(inputBytes);
            stopwatch.Stop();
            batchMilliseconds[batchIndex] = stopwatch.Elapsed.TotalMilliseconds;
        }
        GC.KeepAlive(lastHash);
        return batchMilliseconds;
    }

    private static void WriteResults(StreamWriter resultsFile, int lineCount, int byteCount,
        double[] batchMilliseconds)
    {
        double meanMicroseconds = batchMilliseconds.Average() * 1000 / HashesPerBatch;
        double minMicroseconds = batchMilliseconds.Min() * 1000 / HashesPerBatch;
        double maxMicroseconds = batchMilliseconds.Max() * 1000 / HashesPerBatch;

        string batchTimes = string.Join(",", batchMilliseconds.Select(ms => ms.ToString(CultureInfo.InvariantCulture)));
        resultsFile.WriteLine(FormattableString.Invariant($"{lineCount},{byteCount},{batchTimes},{meanMicroseconds},{minMicroseconds},{maxMicroseconds}"));
        Console.WriteLine(FormattableString.Invariant($"{lineCount} lines, {byteCount} bytes: {meanMicroseconds:F3} us/hash ({minMicroseconds:F3}-{maxMicroseconds:F3})"));
    }
}
