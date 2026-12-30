// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class StringFormatSamples
{
    public static string[] IntegerFormats { get; } = ["", "D", "D5", "d3", "X", "X2", "X8", "x", "x4", "0", "00", "0000", "F0", "F2", "0.00", "0.##"];

    public static string[] FixedFormats { get; } = ["F", "F0", "F1", "F2", "F3", "F6", "0", "0.0", "0.00", "0.000", "00", "000.0", "0.##", "0.0#", "#.##"];

    public static long[] Integers { get; } = [0, 1, 7, 9, 10, 42, 99, 100, 255, 1000, 65535, 123456789, int.MaxValue, long.MaxValue, -1, -9, -42, -1000, int.MinValue, long.MinValue];

    public static double[] Doubles { get; } =
    [
        0, 1, 0.5, 1.5, 2.5, 0.125, 0.375, 1.005, 9.996, 99.95, 123.456, 0.001, 0.0005, 1e-7, 3.14159265358979, 1e10, 12345678.9,
        987654321.123, 1e15, -1, -0.75, -2.5, -123.456, -99.95, 0.1, 0.2, 0.3, 0.7, 1.0 / 3, 2.0 / 3, 100.0 / 7, 6.02214076e23
    ];

    private static readonly double[] PowersOfTen = [1, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14];

    public static double GetFraction(int index)
    {
        var bits = (ulong)(index + 1) * 0x9E3779B97F4A7C15;
        bits ^= bits >> 31;
        bits *= 0xBF58476D1CE4E5B9;
        bits ^= bits >> 29;
        return ((double)(bits >> 11) / (1UL << 53)) - 0.5;
    }

    public static double GetNumber(int index)
    {
        return GetFraction(index) * PowersOfTen[index % PowersOfTen.Length] / 1000;
    }
}
