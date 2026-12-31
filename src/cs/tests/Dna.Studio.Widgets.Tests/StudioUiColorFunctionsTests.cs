// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

public sealed class StudioUiColorFunctionsTests
{
    [Theory]
    [InlineData(255, 0, 0, 0f, 1f, 1f)]
    [InlineData(255, 255, 0, 1f / 6, 1f, 1f)]
    [InlineData(0, 255, 0, 1f / 3, 1f, 1f)]
    [InlineData(0, 0, 255, 2f / 3, 1f, 1f)]
    [InlineData(255, 0, 255, 5f / 6, 1f, 1f)]
    [InlineData(255, 255, 255, 0f, 0f, 1f)]
    [InlineData(0, 0, 0, 0f, 0f, 0f)]
    public void WhenAColorIsConverted_ThenItHasAHueASaturationAndABrightness(
        byte red,
        byte green,
        byte blue,
        float hue,
        float saturation,
        float brightness)
    {
        var picked = StudioUiColorFunctions.ToHueSaturationBrightness(new ColorSrgb(red, green, blue));

        Assert.Equal(hue, picked.X, 1e-6f);
        Assert.Equal(saturation, picked.Y);
        Assert.Equal(brightness, picked.Z);
    }

    [Fact]
    public void WhenAColorIsConvertedToHueSaturationAndBrightnessAndBack_ThenItIsTheSame()
    {
        for (var red = 0; red < 256; red += 15)
        {
            for (var green = 0; green < 256; green += 15)
            {
                for (var blue = 0; blue < 256; blue += 15)
                {
                    var color = new ColorSrgb((byte)red, (byte)green, (byte)blue);

                    Assert.Equal(color, StudioUiColorFunctions.FromHueSaturationBrightness(StudioUiColorFunctions.ToHueSaturationBrightness(color), 255));
                }
            }
        }
    }

    [Theory]
    [InlineData("#4c9dff", 0x4c, 0x9d, 0xff)]
    [InlineData("4C9DFF", 0x4c, 0x9d, 0xff)]
    public void WhenHexIsReadWithOrWithoutItsSignInEitherCase_ThenItIsTheColorAndTheOpacityIsKept(
        string hex,
        byte red,
        byte green,
        byte blue)
    {
        var color = new ColorSrgb(0, 0, 0, 128);

        Assert.True(StudioUiColorFunctions.TryReadHex(Encoding.UTF8.GetBytes(hex), false, ref color));

        Assert.Equal(new ColorSrgb(red, green, blue) with { A = 128 }, color);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("#", true)]
    [InlineData("#4c9df", true)]
    [InlineData("#4c9dff9", true)]
    [InlineData("#4c9dfg", true)]
    [InlineData("##4c9dff", true)]
    [InlineData("#4c9dff99", false)]
    [InlineData("#4c9dff9900", true)]
    public void WhenHexThatIsNotAColorIsRead_ThenTheColorIsAsItWas(string hex, bool hasOpacity)
    {
        var color = new ColorSrgb(255, 255, 255);

        Assert.False(StudioUiColorFunctions.TryReadHex(Encoding.UTF8.GetBytes(hex), hasOpacity, ref color));

        Assert.Equal(new ColorSrgb(255, 255, 255), color);
    }

    [Fact]
    public void WhenHexWithAnOpacityIsRead_ThenTheOpacityIsTheLastTwoDigits()
    {
        var color = new ColorSrgb(255, 255, 255);

        Assert.True(StudioUiColorFunctions.TryReadHex("#0a0b0d99"u8, true, ref color));

        Assert.Equal(new ColorSrgb(0x0a, 0x0b, 0x0d) with { A = 0x99 }, color);
    }
}
