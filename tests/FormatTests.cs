using System.Text;
using Xunit;

public sealed class FormatTests
{
    public static IEnumerable<object[]> Fixtures()
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "fixtures");
        string[] files = Directory.GetFiles(directory, "*.txt");
        Assert.Equal(27, files.Length);

        foreach (string file in files.Order())
            yield return [file];
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Hash_is_64_lowercase_hex_digits(string file)
    {
        byte[] bytes = File.ReadAllBytes(file);
        string hash = SimpleHash.ComputeHash(bytes);
        Assert.Matches(@"\A[0-9a-f]{64}\z", hash);
    }

    [Fact]
    public void Empty_input_keeps_leading_zeros()
    {
        const string expected =
            "0000000000000001000000000000000300000000000000050000000000000007";

        Assert.Equal(expected, SimpleHash.ComputeHash(Array.Empty<byte>()));
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Fixture_bytes_round_trip_as_utf8(string file)
    {
        byte[] fileBytes = File.ReadAllBytes(file);
        string text = new UTF8Encoding(false, true).GetString(fileBytes);
        byte[] textBytes = Encoding.UTF8.GetBytes(text);
        Assert.Equal(fileBytes, textBytes);
    }
}
