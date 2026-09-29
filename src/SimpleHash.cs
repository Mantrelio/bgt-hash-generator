using System.Globalization;
using System.Numerics;

public static class SimpleHash
{
    private const ulong InputExpansionMultiplier = 0x9E3779B97F4A7C15UL;
    private const int InputRotationStep = 7;

    public static string ComputeHash(ReadOnlySpan<byte> input)
    {
        ulong[] lanes = [1, 3, 5, 7, 9, 11, 13, 15];

        foreach (byte value in input)
        {
            MixLanes(lanes, value);
        }

        MixLanes(lanes, (ulong)input.Length);
        MixLanes(lanes, 0);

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

    private static void MixLanes(ulong[] lanes, ulong roundInput)
    {
        ulong expandedInput = unchecked((roundInput + 1) * InputExpansionMultiplier);
        ulong previousLaneValue = lanes[lanes.Length - 1];

        for (int lane = 0; lane < lanes.Length; lane++)
        {
            int rotation = lane * InputRotationStep;
            ulong rotatedInput = BitOperations.RotateLeft(expandedInput, rotation);

            ulong updatedLaneValue = Mix(lanes[lane], previousLaneValue ^ rotatedInput);

            lanes[lane] = updatedLaneValue;
            previousLaneValue = updatedLaneValue;
        }
    }

    private static ulong Mix(ulong laneValue, ulong contribution)
    {
        return unchecked(BitOperations.RotateLeft(laneValue ^ contribution, 5) * 31UL);
    }
}
