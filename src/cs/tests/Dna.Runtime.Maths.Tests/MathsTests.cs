// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

public sealed class MathsTests
{
    private const ulong ExpectedHash = 10169488785696946501;

    [Fact]
    public void WhenSinCosIsCalculated_ThenItIsSinAndCos()
    {
        foreach (var x in MathsSamples.UnaryInputs())
        {
            var (sin, cos) = Maths.SinCos(x);

            Assert.Equal(BitConverter.SingleToInt32Bits(Maths.Sin(x)), BitConverter.SingleToInt32Bits(sin));
            Assert.Equal(BitConverter.SingleToInt32Bits(Maths.Cos(x)), BitConverter.SingleToInt32Bits(cos));
        }
    }

    [Theory]
    [InlineData(-0.32438123f, 0.72297454f)]
    [InlineData(-0.32201946f, 0.7246841f)]
    public void WhenExpIsCalculated_ThenItsLastBitIsRightWhereThatOfAWrongSeriesIsNot(float power, float expected)
    {
        AssertSameBits(expected, Maths.Exp(power));
    }

    [Fact]
    public void WhenMaxBranchlessIsCalculated_ThenItGivesWhatMathGives()
    {
        foreach (var (left, right) in MathsSamples.BinaryInputs())
        {
            var isUnordered = float.IsNaN(left) || float.IsNaN(right) || (left == 0 && right == 0);
            if (!isUnordered)
            {
                AssertSameBits(Math.Max(left, right), Maths.MaxBranchless(left, right));
            }
        }
    }

    [Fact]
    public void GivenNaNOrTwoZeros_WhenMaxBranchlessIsCalculated_ThenItGivesTheSecondValue()
    {
        AssertSameBits(2, Maths.MaxBranchless(float.NaN, 2));
        AssertSameBits(float.NaN, Maths.MaxBranchless(2, float.NaN));
        AssertSameBits(-0f, Maths.MaxBranchless(0f, -0f));
    }

    [Fact]
    public void WhenFunctionsAreCalculated_ThenTheResultsAreTheSameOnEveryPlatform()
    {
        var hash = 14695981039346656037UL;
        Func<float, float>[] functions = [Maths.Sin, Maths.Cos, Maths.Tan, Maths.Asin, Maths.Acos, Maths.Atan, Maths.Exp, Maths.Log];
        foreach (var function in functions)
        {
            foreach (var x in MathsSamples.UnaryInputs())
            {
                hash = AddToHash(hash, function(x));
            }
        }

        foreach (var (y, x) in MathsSamples.BinaryInputs())
        {
            hash = AddToHash(hash, Maths.Atan2(y, x));
            hash = AddToHash(hash, Maths.Pow(y, x));
        }

        Assert.Equal(ExpectedHash, hash);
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

    private static void AssertSameBits(float expected, float actual)
    {
        Assert.Equal(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(actual));
    }
}
