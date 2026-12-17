using System.Text;

public static class HashCli
{
    public static int Run(string[] args)
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = new UTF8Encoding(false);

        if (args.Length == 1 && args[0] is "--help" or "-h")
        {
            PrintUsage(Console.Out);
            return 0;
        }

        try
        {
            if (args is ["--experiment", var experiment])
            {
                switch (experiment)
                {
                    case "effectiveness":
                        EffectivenessExperiment.Run();
                        return 0;
                    case "collisions":
                        CollisionExperiment.Run();
                        return 0;
                    case "avalanche":
                        AvalancheExperiment.Run();
                        return 0;
                    case "guessing":
                        GuessingExperiment.Run();
                        return 0;
                    default:
                        return Fail($"Unknown experiment: {experiment}");
                }
            }

            string? error = ValidateArguments(args);
            if (error is not null)
                return Fail(error);

            return HashInput(args);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException or System.Security.SecurityException
            or OutOfMemoryException)
        {
            return Fail($"Unable to read or hash input: {ex.Message}");
        }
    }

    private static string? ValidateArguments(string[] args)
    {
        if (args.Length == 0)
            return null;

        if (args[0] is not ("--file" or "--text"))
            return $"Unknown argument: {args[0]}";

        if (args.Length < 2 || args[1] is "--file" or "--text" or "--help" or "-h")
            return $"Missing value for {args[0]}.";

        if (args.Length != 2)
            return "Specify exactly one input mode and its value; extra arguments are not allowed.";

        return null;
    }

    private static int HashInput(string[] args)
    {
        string digest;
        string mode;

        if (args.Length == 0)
        {
            string? text = ReadInteractiveText();
            if (text is null)
                return Fail("No input received (end of input).");

            digest = SimpleHash.ComputeHash(Encoding.UTF8.GetBytes(text));
            mode = "interactive text";
        }
        else if (args[0] == "--text")
        {
            digest = SimpleHash.ComputeHash(Encoding.UTF8.GetBytes(args[1]));
            mode = "text";
        }
        else
        {
            digest = HashFile(args[1]);
            mode = "file";
        }

        PrintHash(digest, mode);
        return 0;
    }

    private static string HashFile(string path)
    {
        using FileStream input = File.OpenRead(path);
        return SimpleHash.ComputeHash(input);
    }

    private static string? ReadInteractiveText()
    {
        Console.WriteLine("Enter one line of text:");
        return Console.ReadLine();
    }

    private static void PrintHash(string digest, string mode)
    {
        Console.WriteLine($"Input mode: {mode}");
        Console.WriteLine($"Hash: {digest}");
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"Error: {message}");
        PrintUsage(Console.Error);
        return 1;
    }

    private static void PrintUsage(TextWriter writer)
    {
        writer.WriteLine("Usage: HashGenerator --file <path> | --text <text> | --help | -h");
        writer.WriteLine("Experiments: --experiment effectiveness | collisions | avalanche | guessing");
        writer.WriteLine("With no arguments, enter one line of text interactively.");
        writer.WriteLine("Specify exactly one input mode. Quote paths or text containing spaces.");
    }
}
