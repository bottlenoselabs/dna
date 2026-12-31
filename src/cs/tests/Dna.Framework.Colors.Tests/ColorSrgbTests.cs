// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class ColorSrgbTests : IDisposable
{
    private const float Tolerance = 0.0001f;

    public ColorSrgbTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void GivenNoAlpha_WhenAColorIsCreated_ThenItIsOpaque()
    {
        var color = new ColorSrgb(1, 2, 3);

        Assert.Equal(255, color.A);
    }

    [Theory]
    [InlineData("#4c9dff", 0x4C, 0x9D, 0xFF, 0xFF)]
    [InlineData("4C9DFF", 0x4C, 0x9D, 0xFF, 0xFF)]
    [InlineData("#0a0b0d99", 0x0A, 0x0B, 0x0D, 0x99)]
    [InlineData("0A0B0D00", 0x0A, 0x0B, 0x0D, 0x00)]
    public void GivenHexadecimalDigits_WhenAColorIsMadeOfThem_ThenItIsOpaqueUnlessTheyHaveAnOpacity(
        string hex,
        byte red,
        byte green,
        byte blue,
        byte alpha)
    {
        var utf8 = Encoding.UTF8.GetBytes(hex);

        var color = ColorSrgb.FromHex(utf8);

        Assert.Equal(new ColorSrgb(red, green, blue, alpha), color);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenTextThatIsNotAColor_WhenAColorIsMadeOfIt_ThenItIsAProblem()
    {
        _ = ColorSrgb.FromHex("#4c9dfg"u8);

        Assert.Contains("ColorSrgb.FromHex takes", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#4c9")]
    [InlineData("#4c9df")]
    [InlineData("#4c9dff9")]
    [InlineData("#4c9dff990")]
    [InlineData("#4c9dfg")]
    [InlineData("#4c9d ff")]
    [InlineData("##4c9dff")]
    public void GivenTextThatIsNotAColor_WhenItIsParsed_ThenThereIsNone(string hex)
    {
        var utf8 = Encoding.UTF8.GetBytes(hex);

        var isColor = ColorSrgb.TryParse(utf8, out var color);

        Assert.False(isColor);
        Assert.Equal(default, color);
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

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(0.6f, 153)]
    [InlineData(0.9f, 230)]
    [InlineData(1, 255)]
    [InlineData(2, 255)]
    public void GivenAVector_WhenItIsMadeAColor_ThenEachPartIsTheNearestByte(float part, byte expected)
    {
        var vector = new Vector4(part);

        var color = ColorSrgb.FromVector4(vector);

        Assert.Equal(new ColorSrgb(expected, expected, expected, expected), color);
    }

    [Fact]
    public void GivenEveryByte_WhenAColorIsMadeAVectorAndBack_ThenItIsTheSame()
    {
        for (var part = 0; part <= byte.MaxValue; part++)
        {
            var color = new ColorSrgb((byte)part, (byte)(byte.MaxValue - part), (byte)part, (byte)part);

            Assert.Equal(color, ColorSrgb.FromVector4(color.ToVector4()));
        }
    }

    [Theory]
    [InlineData(0, 10, 200, 0, 255)]
    [InlineData(0.5f, 20, 150, 50, 155)]
    [InlineData(1, 30, 100, 100, 55)]
    public void GivenTwoColors_WhenTheyAreMixed_ThenEachPartIsThatShareOfTheWay(
        float share,
        byte red,
        byte green,
        byte blue,
        byte alpha)
    {
        var start = new ColorSrgb(10, 200, 0);
        var end = new ColorSrgb(30, 100, 100, 55);

        var mixed = ColorSrgb.Lerp(start, end, share);

        Assert.Equal(new ColorSrgb(red, green, blue, alpha), mixed);
    }

    [Fact]
    public void GivenAColor_WhenItGetsAnOpacity_ThenOnlyItsAlphaChanges()
    {
        var color = new ColorSrgb(1, 2, 3, 4);

        var faded = color.WithOpacity(0.2f);

        Assert.Equal(new ColorSrgb(1, 2, 3, 51), faded);
        Assert.Equal(0.2f, faded.Opacity);
    }

    [Theory]
    [InlineData(1, 2, 3, 4, true)]
    [InlineData(0, 2, 3, 4, false)]
    [InlineData(1, 0, 3, 4, false)]
    [InlineData(1, 2, 0, 4, false)]
    [InlineData(1, 2, 3, 0, false)]
    public void GivenTwoColors_WhenTheyAreCompared_ThenTheyAreEqualOnlyIfEachPartIs(
        byte red,
        byte green,
        byte blue,
        byte alpha,
        bool expected)
    {
        var color = new ColorSrgb(1, 2, 3, 4);
        var other = new ColorSrgb(red, green, blue, alpha);

        var isEqual = color == other;

        Assert.Equal(expected, isEqual);
        Assert.Equal(!expected, color != other);
        Assert.Equal(expected, color.GetHashCode() == other.GetHashCode());
    }
}
