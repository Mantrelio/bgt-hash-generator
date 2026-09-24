using System.Globalization;
using System.Numerics;

public static class SimpleHash
{
    public static string ComputeHash(ReadOnlySpan<byte> input)
    {
        ulong[] lanes = [1, 3, 5, 7];

        foreach (byte value in input)
        {
            MixLanes(lanes, value);
        }

        return FormatHash(lanes);
    }

    private static string FormatHash(ulong[] lanes)
    {
        return string.Concat(
            lanes[0].ToString("x16", CultureInfo.InvariantCulture),
            lanes[1].ToString("x16", CultureInfo.InvariantCulture),
            lanes[2].ToString("x16", CultureInfo.InvariantCulture),
            lanes[3].ToString("x16", CultureInfo.InvariantCulture));
    }

    private static void MixLanes(ulong[] lanes, ulong value)
    {
        lanes[0] = Mix(lanes[0], lanes[3] ^ value);
        lanes[1] = Mix(lanes[1], lanes[0]);
        lanes[2] = Mix(lanes[2], lanes[1]);
        lanes[3] = Mix(lanes[3], lanes[2]);
    }

    private static ulong Mix(ulong value, ulong next)
    {
        return unchecked(BitOperations.RotateLeft(value ^ next, 5) * 31UL);
    }
}
