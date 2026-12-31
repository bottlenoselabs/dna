// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ColorSrgbTests
{
    private const float Tolerance = 0.0001f;

    [Fact]
    public void GivenNoAlpha_WhenAColorIsCreated_ThenItIsOpaque()
    {
        var color = new ColorSrgb(1, 2, 3);

        Assert.Equal(255, color.A);
    }

    [Fact]
    public void GivenAColor_WhenItIsMadeAVector_ThenEachPartIsAShareOf255()
    {
        var color = new ColorSrgb(0, 51, 255, 102);

        var vector = color.ToVector4();

        Assert.Equal(new Vector4(0, 0.2f, 1, 0.4f), vector);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 0.003035f)]
    [InlineData(11, 0.003347f)]
    [InlineData(128, 0.215861f)]
    [InlineData(255, 1)]
    public void GivenAnSrgbByte_WhenAColorIsMadeLinear_ThenItIsTheLightThatTheByteMeans(byte part, float expected)
    {
        var color = new ColorSrgb(part, part, part);

        var linear = color.ToLinear();

        Assert.Equal(expected, linear.X, Tolerance / 100);
        Assert.Equal(expected, linear.Y, Tolerance / 100);
        Assert.Equal(expected, linear.Z, Tolerance / 100);
    }

    [Fact]
    public void GivenAnAlpha_WhenAColorIsMadeLinear_ThenItsAlphaStaysTheSameShare()
    {
        var color = new ColorSrgb(0, 0, 0, 128);

        var linear = color.ToLinear();

        Assert.Equal(128 / 255f, linear.W, Tolerance);
    }
}
