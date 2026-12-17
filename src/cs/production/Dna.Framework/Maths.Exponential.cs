// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Maths
{
    private const double Ln2 = 0.6931471805599453;
    private const double Ln2High = 0.6931467056274414;
    private const double Ln2Low = 4.7493250387997676E-07;
    private const double Log2OfE = 1.4426950408889634;
    private const double Sqrt2 = 1.4142135623730951;
    private const double LargestExponent = 100;
    private const double SmallestExponent = -110;
    private const long ExponentBits = 0x7FF0000000000000;
    private const long MantissaBits = 0x000FFFFFFFFFFFFF;
    private const int MantissaBitCount = 52;
    private const int ExponentBias = 1023;

    public static float Exp(float power)
    {
        return (float)ExpOf(power);
    }

    public static float Log(float value)
    {
        return (float)LogOf(value);
    }

    public static float Pow(
        float value,
        float power)
    {
        if (power == 0 || value == 1)
        {
            return 1;
        }

        if (float.IsNaN(value) || float.IsNaN(power))
        {
            return float.NaN;
        }

        if (value == -1 && float.IsInfinity(power))
        {
            return 1;
        }

        var size = ExpOf(power * LogOf(Math.Abs((double)value)));
        if (!float.IsNegative(value))
        {
            return (float)size;
        }

        var isWhole = float.IsInfinity(power) || Math.Floor(power) == power;
        if (!isWhole)
        {
            return value == 0 || float.IsInfinity(value) ? (float)size : float.NaN;
        }

        var isOdd = Math.Abs(power) < 16777216 && Math.Floor(power * 0.5) != power * 0.5;
        return (float)(isOdd ? -size : size);
    }

    private static double ExpOf(double power)
    {
        if (double.IsNaN(power))
        {
            return double.NaN;
        }

        if (power > LargestExponent)
        {
            return double.PositiveInfinity;
        }

        if (power < SmallestExponent)
        {
            return 0;
        }

        var twos = Math.Round(power * Log2OfE);
        var reduced = power - (twos * Ln2High) - (twos * Ln2Low);
        var series = 0.0;
        for (var term = 14; term >= 1; term--)
        {
            series = 1 + (reduced * series / term);
        }

        var scale = BitConverter.Int64BitsToDouble((long)(twos + ExponentBias) << MantissaBitCount);
        return series * scale;
    }

    private static double LogOf(double value)
    {
        if (double.IsNaN(value) || value < 0)
        {
            return double.NaN;
        }

        if (value == 0)
        {
            return double.NegativeInfinity;
        }

        if (double.IsPositiveInfinity(value))
        {
            return double.PositiveInfinity;
        }

        var bits = BitConverter.DoubleToInt64Bits(value);
        var twos = (int)((bits & ExponentBits) >> MantissaBitCount) - ExponentBias;
        var mantissa = BitConverter.Int64BitsToDouble((bits & MantissaBits) | ((long)ExponentBias << MantissaBitCount));
        if (mantissa > Sqrt2)
        {
            mantissa *= 0.5;
            twos++;
        }

        var ratio = (mantissa - 1) / (mantissa + 1);
        var square = ratio * ratio;
        var series = 0.0;
        for (var term = 11; term >= 0; term--)
        {
            series = (1.0 / ((2 * term) + 1)) + (square * series);
        }

        return (twos * Ln2) + (2 * ratio * series);
    }
}
