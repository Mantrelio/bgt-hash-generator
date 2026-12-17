using System.Diagnostics;
using Xunit;

public sealed class DeterminismTests
{
    [Theory]
    [MemberData(nameof(FormatTests.Fixtures), MemberType = typeof(FormatTests))]
    public void Repeated_calls_produce_the_same_hash(string file)
    {
        byte[] bytes = File.ReadAllBytes(file);
        string baseline = SimpleHash.ComputeHash(bytes);

        for (int i = 0; i < 5; i++)
            Assert.Equal(baseline, SimpleHash.ComputeHash(bytes));
    }

    [Theory]
    [MemberData(nameof(FormatTests.Fixtures), MemberType = typeof(FormatTests))]
    public void A_B_A_sequence_preserves_the_hash_of_A(string file)
    {
        byte[] a = File.ReadAllBytes(file);
        byte[] b = [.. a, 0xFF];

        string firstA = SimpleHash.ComputeHash(a);
        SimpleHash.ComputeHash(b);
        Assert.Equal(firstA, SimpleHash.ComputeHash(a));
    }

    [Theory]
    [MemberData(nameof(FormatTests.Fixtures), MemberType = typeof(FormatTests))]
    public async Task Separate_program_runs_produce_the_same_hash(string file)
    {
        string baseline = SimpleHash.ComputeHash(File.ReadAllBytes(file));
        string expected = $"Input mode: file{Environment.NewLine}Hash: {baseline}{Environment.NewLine}";

        string first = await RunCli(file, expected);
        string second = await RunCli(file, expected);
        Assert.Equal(first, second);
    }

    private static async Task<string> RunCli(string file, string expected)
    {
        ProcessStartInfo startInfo = new("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "HashGenerator.dll"));
        startInfo.ArgumentList.Add("--file");
        startInfo.ArgumentList.Add(file);

        using Process process = new() { StartInfo = startInfo };
        Assert.True(process.Start(), "Could not start the CLI.");
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();

        try
        {
            await Task.WhenAll(process.WaitForExitAsync(), stdout, stderr)
                .WaitAsync(TimeSpan.FromSeconds(10));
        }
        catch (TimeoutException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            Assert.Fail($"CLI exceeded the 10-second timeout for {file}.");
        }

        Assert.Equal(0, process.ExitCode);
        Assert.Equal(string.Empty, await stderr);
        string output = await stdout;
        Assert.Equal(expected, output);
        return output;
    }
}
