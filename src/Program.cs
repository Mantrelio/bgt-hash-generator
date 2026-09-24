using System.Text;

Console.OutputEncoding = new UTF8Encoding(false);

try
{
    switch (args)
    {
        case ["--file" or "--text", "--file" or "--text"]:
            break;
        case ["--text", var value]:
            return PrintHash("text", SimpleHash.ComputeHash(Encoding.UTF8.GetBytes(value)));
        case ["--file", var path]:
            return PrintHash("file", SimpleHash.ComputeHash(File.ReadAllBytes(path)));
    }

    return Fail("Invalid command or arguments.");
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
    or ArgumentException or NotSupportedException or System.Security.SecurityException)
{
    return Fail($"Unable to read or hash input: {ex.Message}");
}

static int PrintHash(string mode, string digest)
{
    Console.WriteLine($"Input mode: {mode}");
    Console.WriteLine($"Hash: {digest}");
    return 0;
}

static int Fail(string message)
{
    Console.Error.WriteLine($"Error: {message}");
    return 1;
}
