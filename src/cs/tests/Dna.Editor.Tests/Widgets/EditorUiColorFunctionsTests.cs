// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

public sealed class EditorUiColorFunctionsTests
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
        int red,
        int green,
        int blue,
        float hue,
        float saturation,
        float brightness)
    {
        var picked = EditorUiColorFunctions.ToHueSaturationBrightness(ToColor(red, green, blue));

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
                    var color = ToColor(red, green, blue);

                    Assert.Equal(color, EditorUiColorFunctions.FromHueSaturationBrightness(EditorUiColorFunctions.ToHueSaturationBrightness(color), 1));
                }
            }
        }
    }

    [Theory]
    [InlineData("#4c9dff", 0x4c, 0x9d, 0xff)]
    [InlineData("4C9DFF", 0x4c, 0x9d, 0xff)]
    public void WhenHexIsReadWithOrWithoutItsSignInEitherCase_ThenItIsTheColorAndTheOpacityIsKept(
        string hex,
        int red,
        int green,
        int blue)
    {
        var color = new Vector4(0, 0, 0, 0.5f);

        Assert.True(EditorUiColorFunctions.TryReadHex(Encoding.UTF8.GetBytes(hex), false, ref color));

        Assert.Equal(ToColor(red, green, blue) with { W = 0.5f }, color);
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
        var color = Vector4.One;

        Assert.False(EditorUiColorFunctions.TryReadHex(Encoding.UTF8.GetBytes(hex), hasOpacity, ref color));

        Assert.Equal(Vector4.One, color);
    }

    [Fact]
    public void WhenHexWithAnOpacityIsRead_ThenTheOpacityIsTheLastTwoDigits()
    {
        var color = Vector4.One;

        Assert.True(EditorUiColorFunctions.TryReadHex("#0a0b0d99"u8, true, ref color));

        Assert.Equal(ToColor(0x0a, 0x0b, 0x0d) with { W = 0x99 / 255f }, color);
    }

    private static Vector4 ToColor(
        int red,
        int green,
        int blue)
    {
        return new Vector4(red / 255f, green / 255f, blue / 255f, 1);
    }
}
