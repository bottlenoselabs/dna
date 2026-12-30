// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Maths
{
    private const double Pi = 3.141592653589793;
    private const double HalfPi = 1.5707963267948966;
    private const double QuarterPi = 0.7853981633974483;
    private const double SixthPi = 0.5235987755982988;
    private const double TwoToMinus62 = 2.168404344971009E-19;
    private const double TwoToMinus126 = 1.1754943508222875E-38;
    private const int SingleMantissaBits = 0x7FFFFF;
    private const int SingleMantissaBitCount = 23;
    private const int SingleExponentBias = 127;
    private const double Sqrt3 = 1.7320508075688772;
    private const double TanOfTwelfthPi = 0.2679491924311227;

    private const double Sine1 = -1.0 / 6;
    private const double Sine2 = 1.0 / 120;
    private const double Sine3 = -1.0 / 5040;
    private const double Sine4 = 1.0 / 362880;
    private const double Sine5 = -1.0 / 39916800;
    private const double Sine6 = 1.0 / 6227020800;
    private const double Sine7 = -1.0 / 1307674368000;
    private const double Sine8 = 1.0 / 355687428096000;

    private const double Cosine1 = -1.0 / 2;
    private const double Cosine2 = 1.0 / 24;
    private const double Cosine3 = -1.0 / 720;
    private const double Cosine4 = 1.0 / 40320;
    private const double Cosine5 = -1.0 / 3628800;
    private const double Cosine6 = 1.0 / 479001600;
    private const double Cosine7 = -1.0 / 87178291200;
    private const double Cosine8 = 1.0 / 20922789888000;
    private const double Cosine9 = -1.0 / 6402373705728000;

    public static float Sin(float angle)
    {
        var (sine, _) = SinCosOf(angle);
        return (float)sine;
    }

    public static float Cos(float angle)
    {
        var (_, cosine) = SinCosOf(angle);
        return (float)cosine;
    }

    public static (float Sin, float Cos) SinCos(float angle)
    {
        var (sine, cosine) = SinCosOf(angle);
        return ((float)sine, (float)cosine);
    }

    public static float Tan(float angle)
    {
        var (sine, cosine) = SinCosOf(angle);
        return (float)(sine / cosine);
    }

    public static float Asin(float value)
    {
        double x = value;
        return (float)AtanOf(x / Math.Sqrt((1 - x) * (1 + x)));
    }

    public static float Acos(float value)
    {
        double x = value;
        return (float)(2 * AtanOf(Math.Sqrt((1 - x) / (1 + x))));
    }

    public static float Atan(float value)
    {
        return (float)AtanOf(value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Lerp(
        float from,
        float to,
        float amount)
    {
        return (from * (1 - amount)) + (to * amount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static float Min(float left, float right)
    {
        return left < right ? left : right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static float Max(float left, float right)
    {
        return left > right ? left : right;
    }

    public static float Atan2(
        float y,
        float x)
    {
        if (float.IsNaN(y) || float.IsNaN(x))
        {
            return float.NaN;
        }

        var isYNegative = float.IsNegative(y);
        var isXNegative = float.IsNegative(x);
        double angle;
        if (y == 0)
        {
            angle = isXNegative ? Pi : 0;
        }
        else if (float.IsInfinity(y))
        {
            angle = float.IsInfinity(x) ? (isXNegative ? 3 * QuarterPi : QuarterPi) : HalfPi;
        }
        else if (float.IsInfinity(x))
        {
            angle = isXNegative ? Pi : 0;
        }
        else if (x == 0)
        {
            angle = HalfPi;
        }
        else
        {
            var atan = AtanOf(Math.Abs((double)y / x));
            angle = isXNegative ? Pi - atan : atan;
        }

        return (float)(isYNegative ? -angle : angle);
    }

    private static (double Sin, double Cos) SinCosOf(float angle)
    {
        if (!float.IsFinite(angle))
        {
            return (double.NaN, double.NaN);
        }

        double x = angle;
        if (Math.Abs(x) <= QuarterPi)
        {
            return (SinNearZero(x), CosNearZero(x));
        }

        var (quarter, reduced) = ReduceByHalfPi(angle);
        var sine = SinNearZero(reduced);
        var cosine = CosNearZero(reduced);
        var (sin, cos) = quarter switch
        {
            0 => (sine, cosine),
            1 => (cosine, -sine),
            2 => (-sine, -cosine),
            _ => (-cosine, sine)
        };
        return float.IsNegative(angle) ? (-sin, cos) : (sin, cos);
    }

    private static (int Quarter, double Reduced) ReduceByHalfPi(float angle)
    {
        var bits = BitConverter.SingleToInt32Bits(angle);
        ulong mantissa = (uint)((bits & SingleMantissaBits) | (SingleMantissaBits + 1));
        var firstBit = ((bits >> SingleMantissaBitCount) & 0xFF) - SingleExponentBias - SingleMantissaBitCount - 1;

        var product = mantissa * TwoOverPiBits(firstBit + 96);
        var word3 = (uint)product;
        product = (mantissa * TwoOverPiBits(firstBit + 64)) + (product >> 32);
        var word2 = (uint)product;
        product = (mantissa * TwoOverPiBits(firstBit + 32)) + (product >> 32);
        var word1 = (uint)product;
        product = (mantissa * TwoOverPiBits(firstBit)) + (product >> 32);
        var word0 = (uint)product;

        var quarter = (int)(word0 >> 30);
        var high = ((ulong)(word0 & 0x3FFFFFFF) << 32) | word1;
        var low = ((ulong)word2 << 32) | word3;
        var isPastHalf = (high >> 61) != 0;
        if (isPastHalf)
        {
            quarter = (quarter + 1) & 3;
            var borrow = low == 0 ? 0UL : 1UL;
            low = 0 - low;
            high = (1UL << 62) - high - borrow;
        }

        var fraction = (high * TwoToMinus62) + (low * TwoToMinus126);
        var reduced = fraction * HalfPi;
        return (quarter, isPastHalf ? -reduced : reduced);
    }

    private static ulong TwoOverPiBits(int firstBit)
    {
        var index = firstBit - 1;
        if (index <= -32)
        {
            return 0;
        }

        if (index < 0)
        {
            return TwoOverPiWord(0) >> -index;
        }

        var shift = index % 32;
        var word = TwoOverPiWord(index / 32);
        if (shift == 0)
        {
            return word;
        }

        return ((word << shift) | (TwoOverPiWord((index / 32) + 1) >> (32 - shift))) & uint.MaxValue;
    }

    internal static ulong TwoOverPiWord(int index)
    {
        return index switch
        {
            0 => 0xA2F9836E,
            1 => 0x4E441529,
            2 => 0xFC2757D1,
            3 => 0xF534DDC0,
            4 => 0xDB629599,
            5 => 0x3C439041,
            6 => 0xFE5163AB,
            7 => 0xDEBBC561,
            _ => 0
        };
    }

    private static double SinNearZero(double x)
    {
        var square = x * x;
        var series = Sine1 + (square * (Sine2 + (square * (Sine3 + (square * (Sine4 + (square * (Sine5 + (square * (Sine6 + (square * (Sine7 + (square * Sine8)))))))))))));
        return x + (x * square * series);
    }

    private static double CosNearZero(double x)
    {
        var square = x * x;
        var series = Cosine1 + (square * (Cosine2 + (square * (Cosine3 + (square * (Cosine4 + (square * (Cosine5 + (square * (Cosine6 + (square * (Cosine7 + (square * (Cosine8 + (square * Cosine9)))))))))))))));
        return 1 + (square * series);
    }

    private static double AtanOf(double x)
    {
        if (double.IsNaN(x))
        {
            return double.NaN;
        }

        var size = Math.Abs(x);
        var atan = size > 1 ? HalfPi - AtanUpToOne(1 / size) : AtanUpToOne(size);
        return double.IsNegative(x) ? -atan : atan;
    }

    private static double AtanUpToOne(double x)
    {
        if (x <= TanOfTwelfthPi)
        {
            return AtanNearZero(x);
        }

        return SixthPi + AtanNearZero(((x * Sqrt3) - 1) / (x + Sqrt3));
    }

    private static double AtanNearZero(double x)
    {
        var square = x * x;
        var series = 0.0;
        for (var term = 14; term >= 1; term--)
        {
            var coefficient = 1.0 / ((2 * term) + 1);
            series = ((term % 2 == 0) ? coefficient : -coefficient) + (square * series);
        }

        return x + (x * square * series);
    }
}
