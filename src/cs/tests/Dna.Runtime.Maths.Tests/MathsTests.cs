// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Numerics;

namespace bottlenoselabs.Dna.Runtime.Tests;

public sealed class MathsTests
{
    private const int SampleCount = 200_000;
    private const ulong ExpectedHash = 10169488785696946501;

    private static readonly float[] SpecialValues =
    [
        0f, -0f, 1f, -1f, 0.5f, -0.5f, 2f, -2f, 3f, -3f, 0.25f, 10f, -10f, 100f, -100f,
        MathF.PI, -MathF.PI, MathF.PI / 2, -MathF.PI / 2, MathF.PI / 4, MathF.E,
        float.Epsilon, -float.Epsilon, float.MaxValue, -float.MaxValue, 1e-30f, 1e30f, 16777216f, 16777217f,
        88.72f, -103.9f, float.PositiveInfinity, float.NegativeInfinity, float.NaN
    ];

    public static TheoryData<string> UnaryFunctionNames => ["Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Exp", "Log"];

    [Theory]
    [MemberData(nameof(UnaryFunctionNames))]
    public void EachFunctionIsWithinOneBitOfDotNetsDouble(string name)
    {
        var (function, exact) = UnaryFunction(name);
        foreach (var x in UnaryInputs())
        {
            AssertWithinOneBit((float)exact(x), function(x), $"{name}({x:R})");
        }
    }

    [Fact]
    public void SinCosIsSinAndCos()
    {
        foreach (var x in UnaryInputs())
        {
            var (sin, cos) = Maths.SinCos(x);

            Assert.Equal(BitConverter.SingleToInt32Bits(Maths.Sin(x)), BitConverter.SingleToInt32Bits(sin));
            Assert.Equal(BitConverter.SingleToInt32Bits(Maths.Cos(x)), BitConverter.SingleToInt32Bits(cos));
        }
    }

    [Fact]
    public void Atan2IsWithinOneBitOfDotNetsDouble()
    {
        foreach (var (y, x) in BinaryInputs())
        {
            AssertWithinOneBit((float)Math.Atan2(y, x), Maths.Atan2(y, x), $"Atan2({y:R}, {x:R})");
        }
    }

    [Fact]
    public void PowIsWithinOneBitOfDotNetsDouble()
    {
        foreach (var (value, power) in BinaryInputs())
        {
            AssertWithinOneBit((float)Math.Pow(value, power), Maths.Pow(value, power), $"Pow({value:R}, {power:R})");
        }
    }

    [Theory]
    [InlineData(-0.32438123f, 0.72297454f)]
    [InlineData(-0.32201946f, 0.7246841f)]
    public void ExpHasTheRightLastBitWhereAWrongSeriesHasNot(float power, float expected)
    {
        AssertSameBits(expected, Maths.Exp(power));
    }

    [Fact]
    public void MaxBranchlessGivesWhatMathGives()
    {
        foreach (var (left, right) in BinaryInputs())
        {
            var isUnordered = float.IsNaN(left) || float.IsNaN(right) || (left == 0 && right == 0);
            if (!isUnordered)
            {
                AssertSameBits(Math.Max(left, right), Maths.MaxBranchless(left, right));
            }
        }
    }

    [Fact]
    public void MaxBranchlessGivesTheSecondValueForNaNAndTwoZeros()
    {
        AssertSameBits(2, Maths.MaxBranchless(float.NaN, 2));
        AssertSameBits(float.NaN, Maths.MaxBranchless(2, float.NaN));
        AssertSameBits(-0f, Maths.MaxBranchless(0f, -0f));
    }

    [Fact]
    public void TheResultsAreTheSameOnEveryPlatform()
    {
        var hash = 14695981039346656037UL;
        foreach (var name in UnaryFunctionNames)
        {
            var (function, _) = UnaryFunction(name);
            foreach (var x in UnaryInputs())
            {
                hash = AddToHash(hash, function(x));
            }
        }

        foreach (var (y, x) in BinaryInputs())
        {
            hash = AddToHash(hash, Maths.Atan2(y, x));
            hash = AddToHash(hash, Maths.Pow(y, x));
        }

        Assert.Equal(ExpectedHash, hash);
    }

    [Fact]
    public void TheBitsOfTwoOverPiAreRight()
    {
        var scale = BigInteger.Pow(2, 300);
        var pi = (16 * ArctanOfInverse(5, scale)) - (4 * ArctanOfInverse(239, scale));
        var twoOverPi = 2 * scale * scale / pi;

        Assert.StartsWith("0A2F9836E4E441529FC2757D1F534DDC0DB6295993C439041FE5163ABDEBBC561", twoOverPi.ToString("X", CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private static (Func<float, float> Function, Func<double, double> Exact) UnaryFunction(string name)
    {
        return name switch
        {
            "Sin" => (Maths.Sin, Math.Sin),
            "Cos" => (Maths.Cos, Math.Cos),
            "Tan" => (Maths.Tan, Math.Tan),
            "Asin" => (Maths.Asin, Math.Asin),
            "Acos" => (Maths.Acos, Math.Acos),
            "Atan" => (Maths.Atan, Math.Atan),
            "Exp" => (Maths.Exp, Math.Exp),
            "Log" => (Maths.Log, Math.Log),
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
        };
    }

    private static IEnumerable<float> UnaryInputs()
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
            yield return MathF.ScaleB(1 + ((state & 0xFFFFFF) / 16777216f), (int)((state >> 24) % 24) - 12) * ((state & (1UL << 40)) == 0 ? 1 : -1);
        }
    }

    private static IEnumerable<(float First, float Second)> BinaryInputs()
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
            var first = MathF.ScaleB(1 + ((state & 0xFFFFFF) / 16777216f), (int)((state >> 24) % 16) - 8);
            var second = MathF.ScaleB(1 + (((state >> 28) & 0xFFFFFF) / 16777216f), (int)((state >> 52) % 12) - 6);
            yield return ((state & (1UL << 60)) == 0 ? first : -first, (state & (1UL << 61)) == 0 ? second : -second);
            yield return (BitConverter.UInt32BitsToSingle((uint)state), BitConverter.UInt32BitsToSingle((uint)(state >> 32)));
        }
    }

    private static ulong NextState(ulong state)
    {
        return (state * 6364136223846793005UL) + 1442695040888963407UL;
    }

    private static ulong AddToHash(
        ulong hash,
        float value)
    {
        var bits = (uint)BitConverter.SingleToInt32Bits(value);
        for (var i = 0; i < 4; i++)
        {
            hash = (hash ^ ((bits >> (8 * i)) & 0xFF)) * 1099511628211UL;
        }

        return hash;
    }

    private static void AssertWithinOneBit(
        float expected,
        float actual,
        string call)
    {
        if (float.IsNaN(expected) || float.IsNaN(actual))
        {
            Assert.True(float.IsNaN(expected) && float.IsNaN(actual), $"{call} is {actual:R}, not {expected:R}");
            return;
        }

        var distance = Math.Abs(Ordered(expected) - Ordered(actual));
        Assert.True(distance <= 1, $"{call} is {actual:R}, not {expected:R}");
    }

    private static void AssertSameBits(float expected, float actual)
    {
        Assert.Equal(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(actual));
    }

    private static long Ordered(float value)
    {
        long bits = BitConverter.SingleToInt32Bits(value);
        return bits < 0 ? int.MinValue - bits : bits;
    }

    private static BigInteger ArctanOfInverse(
        int x,
        BigInteger scale)
    {
        var sum = BigInteger.Zero;
        var power = scale / x;
        for (var n = 0; !power.IsZero; n++)
        {
            var term = power / ((2 * n) + 1);
            sum += n % 2 == 0 ? term : -term;
            power /= x * x;
        }

        return sum;
    }
}
