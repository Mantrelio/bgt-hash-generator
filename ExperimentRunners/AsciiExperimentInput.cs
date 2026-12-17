internal static class AsciiExperimentInput
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    internal static void Fill(Random random, Span<byte> input)
    {
        for (int index = 0; index < input.Length; index++)
            input[index] = NextByte(random);
    }

    internal static byte NextByte(Random random) => (byte)Alphabet[random.Next(Alphabet.Length)];
}
