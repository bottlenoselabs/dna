// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class MathsDotNetTests
{
    public static TheoryData<string> UnaryFunctionNames => ["Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Exp", "Log"];

    [Theory]
    [MemberData(nameof(UnaryFunctionNames))]
    public void WhenAFunctionIsCalculated_ThenItIsWithinOneBitOfDotNetsDouble(string name)
    {
        var (function, exact) = UnaryFunction(name);
        foreach (var x in MathsSamples.UnaryInputs())
        {
            var expected = (float)exact(x);
            var actual = function(x);
            if (!IsWithinOneBit(expected, actual))
            {
                Assert.Fail($"{name}({x:R}) is {actual:R}, not {expected:R}");
            }
        }
    }

    [Fact]
    public void WhenAtan2IsCalculated_ThenItIsWithinOneBitOfDotNetsDouble()
    {
        foreach (var (y, x) in MathsSamples.BinaryInputs())
        {
            var expected = (float)Math.Atan2(y, x);
            var actual = Maths.Atan2(y, x);
            if (!IsWithinOneBit(expected, actual))
            {
                Assert.Fail($"Atan2({y:R}, {x:R}) is {actual:R}, not {expected:R}");
            }
        }
    }

    [Fact]
    public void WhenPowIsCalculated_ThenItIsWithinOneBitOfDotNetsDouble()
    {
        foreach (var (value, power) in MathsSamples.BinaryInputs())
        {
            var expected = (float)Math.Pow(value, power);
            var actual = Maths.Pow(value, power);
            if (!IsWithinOneBit(expected, actual))
            {
                Assert.Fail($"Pow({value:R}, {power:R}) is {actual:R}, not {expected:R}");
            }
        }
    }

    [Fact]
    public void WhenTwoOverPiIsCalculated_ThenItHasTheBitsOfDnasTable()
    {
        const int wordCount = 8;
        var scale = BigInteger.Pow(2, 300);
        var pi = (16 * ArctanOfInverse(5, scale)) - (4 * ArctanOfInverse(239, scale));
        var twoOverPi = 2 * scale * scale / pi;

        for (var i = 0; i < wordCount; i++)
        {
            var expected = (ulong)((twoOverPi >> (300 - (32 * (i + 1)))) & uint.MaxValue);
            Assert.Equal(expected, Maths.TwoOverPiWord(i));
        }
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

    private static bool IsWithinOneBit(float expected, float actual)
    {
        return float.IsNaN(expected) || float.IsNaN(actual)
            ? float.IsNaN(expected) && float.IsNaN(actual)
            : Math.Abs(Ordered(expected) - Ordered(actual)) <= 1;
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
