using System.Diagnostics;
using System.Globalization;
using System.Text;

internal static class GuessingExperiment
{
    private const int CandidateCount = 10_000;
    private const int CandidateLength = 4;
    private const int SaltLength = 16;
    private const int SaltSeed = 7;
    private const string TargetInput = "0427";

    internal static void Run()
    {
        string[] candidates = CreateCandidates();
        byte[] salt = CreatePublicSalt();
        string unsaltedHash = ComputeTargetHash([]);
        string saltedHash = ComputeTargetHash(salt);

        using StreamWriter results = OpenResultsFile();
        results.WriteLine("mode,salt_hex,target_hash,attempts,elapsed_ms,matches");
        RunSearch(results, "unsalted", candidates, unsaltedHash, []);
        RunSearch(results, "salted", candidates, saltedHash, salt);
    }

    private static string[] CreateCandidates()
    {
        string[] candidates = new string[CandidateCount];
        for (int index = 0; index < candidates.Length; index++)
            candidates[index] = index.ToString("D4", CultureInfo.InvariantCulture);

        return candidates;
    }

    private static byte[] CreatePublicSalt()
    {
        byte[] salt = new byte[SaltLength];
        new Random(SaltSeed).NextBytes(salt);
        return salt;
    }

    private static string ComputeTargetHash(ReadOnlySpan<byte> salt)
    {
        byte[] targetBytes = Encoding.ASCII.GetBytes(TargetInput);
        return SimpleHash.ComputeHash([.. targetBytes, .. salt]);
    }

    private static StreamWriter OpenResultsFile()
    {
        const string outputDirectory = "experiments/guessing";
        Directory.CreateDirectory(outputDirectory);
        return new StreamWriter(Path.Combine(outputDirectory, "results.csv"));
    }

    private static void RunSearch(StreamWriter results, string mode, string[] candidates,
        string targetHash, ReadOnlySpan<byte> salt)
    {
        var (matches, elapsedMilliseconds) = FindMatches(candidates, targetHash, salt);
        SearchResult result = new(mode, Convert.ToHexStringLower(salt), targetHash,
            candidates.Length, elapsedMilliseconds, matches);

        WriteCsvRow(results, result);
        PrintResult(result);
    }

    private static (List<string> Matches, double ElapsedMilliseconds) FindMatches(
        string[] candidates, string targetHash, ReadOnlySpan<byte> salt)
    {
        Span<byte> input = stackalloc byte[CandidateLength + salt.Length];
        Span<byte> candidateBytes = input[..CandidateLength];
        salt.CopyTo(input[CandidateLength..]);
        List<string> matches = [];

        Stopwatch stopwatch = Stopwatch.StartNew();
        foreach (string candidate in candidates)
        {
            Encoding.ASCII.GetBytes(candidate, candidateBytes);
            if (SimpleHash.ComputeHash(input) == targetHash)
                matches.Add(candidate);
        }
        stopwatch.Stop();

        return (matches, stopwatch.Elapsed.TotalMilliseconds);
    }

    private static void WriteCsvRow(StreamWriter results, SearchResult result)
    {
        string matches = string.Join("|", result.Matches);
        results.WriteLine(FormattableString.Invariant(
            $"{result.Mode},{result.SaltHex},{result.TargetHash},{result.Attempts},{result.ElapsedMilliseconds:F6},{matches}"));
    }

    private static void PrintResult(SearchResult result)
    {
        Console.WriteLine(FormattableString.Invariant(
            $"{result.Mode}: {result.Attempts} attempts in {result.ElapsedMilliseconds:F3} ms"));
        Console.WriteLine($"  Target hash: {result.TargetHash}");
        if (result.SaltHex.Length > 0)
            Console.WriteLine($"  Public salt (hex): {result.SaltHex}");

        string matches = result.Matches.Count == 0 ? "none" : string.Join(", ", result.Matches);
        Console.WriteLine($"  Matches: {matches}");
    }

    private sealed record SearchResult(string Mode, string SaltHex, string TargetHash, int Attempts,
        double ElapsedMilliseconds, List<string> Matches);
}
