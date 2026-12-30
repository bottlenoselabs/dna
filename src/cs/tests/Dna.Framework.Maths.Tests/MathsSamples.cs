// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class MathsSamples
{
    private const int SampleCount = 200_000;

    private static readonly float[] SpecialValues =
    [
        0f, -0f, 1f, -1f, 0.5f, -0.5f, 2f, -2f, 3f, -3f, 0.25f, 10f, -10f, 100f, -100f,
        MathF.PI, -MathF.PI, MathF.PI / 2, -MathF.PI / 2, MathF.PI / 4, MathF.E,
        float.Epsilon, -float.Epsilon, float.MaxValue, -float.MaxValue, 1e-30f, 1e30f, 16777216f, 16777217f,
        88.72f, -103.9f, float.PositiveInfinity, float.NegativeInfinity, float.NaN
    ];

    public static IEnumerable<float> UnaryInputs()
    {
        foreach (var value in SpecialValues)
        {
            yield return value;
        }

        var state = 12345UL;
        for (var i = 0; i < SampleCount; i++)
        {
            state = NextState(state);
            yield return BitConverter.UInt32BitsToSingle((uint)(state >> 32));
            yield return Scale(1 + ((state & 0xFFFFFF) / 16777216f), (int)((state >> 24) % 24) - 12) * ((state & (1UL << 40)) == 0 ? 1 : -1);
        }
    }

    public static IEnumerable<(float First, float Second)> BinaryInputs()
    {
        foreach (var first in SpecialValues)
        {
            foreach (var second in SpecialValues)
            {
                yield return (first, second);
            }
        }

        var state = 67890UL;
        for (var i = 0; i < SampleCount; i++)
        {
            state = NextState(state);
            var first = Scale(1 + ((state & 0xFFFFFF) / 16777216f), (int)((state >> 24) % 16) - 8);
            var second = Scale(1 + (((state >> 28) & 0xFFFFFF) / 16777216f), (int)((state >> 52) % 12) - 6);
            yield return ((state & (1UL << 60)) == 0 ? first : -first, (state & (1UL << 61)) == 0 ? second : -second);
            yield return (BitConverter.UInt32BitsToSingle((uint)state), BitConverter.UInt32BitsToSingle((uint)(state >> 32)));
        }
    }

    private static float Scale(float value, int powerOfTwo)
    {
        return value * BitConverter.Int32BitsToSingle((powerOfTwo + 127) << 23);
    }

    private static ulong NextState(ulong state)
    {
        return (state * 6364136223846793005UL) + 1442695040888963407UL;
    }
}
