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
        case ["--experiment", "effectiveness"]:
            EffectivenessExperiment.Run();
            return 0;
        case ["--experiment", "collisions"]:
            CollisionExperiment.Run();
            return 0;
        case ["--experiment", "avalanche"]:
            AvalancheExperiment.Run();
            return 0;
        case ["--experiment", "guessing"]:
            GuessingExperiment.Run();
            return 0;
    }

    return Fail("Invalid command or arguments.");
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
    or ArgumentException or NotSupportedException or System.Security.SecurityException)
{
    string operation = args is ["--experiment", ..] ? "run experiment" : "read or hash input";
    return Fail($"Unable to {operation}: {ex.Message}");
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
