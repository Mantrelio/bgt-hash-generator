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
    public void Hash_preserves_leading_zero()
    {
        string hash = SimpleHash.ComputeHash([0x0E]);
        Assert.Matches(@"\A0[0-9a-f]{63}\z", hash);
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
