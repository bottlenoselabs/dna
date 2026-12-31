// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class PngDotNetTests
{
    [Theory]
    [InlineData(3, 2, false)]
    [InlineData(3, 2, true)]
    [InlineData(1, 1, true)]
    [InlineData(200, 150, true)]
    [InlineData(1280, 720, false)]
    public void WhenAnImageIsWritten_ThenItIsAPngOfItsColors(
        int width,
        int height,
        bool isBgra)
    {
        var pixels = PngTests.CreatePixels(width, height);

        var png = Write(pixels, width, height, isBgra);

        AssertImage(pixels, width, height, isBgra, png);
    }

    [Theory]
    [InlineData(1, 300, 1)]
    [InlineData(85, 3, 1)]
    [InlineData(86, 3, 1)]
    [InlineData(87, 3, 1)]
    [InlineData(300, 200, 2)]
    [InlineData(300, 200, 40)]
    [InlineData(300, 200, 100000)]
    [InlineData(12000, 3, 1000)]
    public void GivenColorsThatRepeat_WhenAnImageIsWritten_ThenItIsAPngOfItsColors(
        int width,
        int height,
        int colorCount)
    {
        var pixels = CreateRepeatingPixels(width, height, colorCount);

        var png = Write(pixels, width, height, true);

        AssertImage(pixels, width, height, true, png);
    }

    [Fact]
    public void GivenColorsThatNeverRepeat_WhenAnImageIsWritten_ThenItTakesTheMostBytes()
    {
        const int Width = 300;
        const int Height = 200;
        var pixels = CreateDifferentPixels(Width, Height, 1, 1);

        var png = Write(pixels, Width, Height, true);

        Assert.Equal(Png.GetMostBytes(Width, Height), png.Length);
        AssertImage(pixels, Width, Height, true, png);
    }

    [Theory]
    [InlineData(300, 200, 2, 1)]
    [InlineData(1, 200, 1, 4)]
    [InlineData(10922, 2, 1, 2)]
    public void GivenColorsNextToTheSameColor_WhenAnImageIsWritten_ThenItTakesFewerBytes(
        int width,
        int height,
        int sameColumnCount,
        int sameRowCount)
    {
        var pixels = CreateDifferentPixels(width, height, sameColumnCount, sameRowCount);

        var png = Write(pixels, width, height, true);

        Assert.InRange(png.Length, 1, Png.GetMostBytes(width, height) * 3 / 4);
        AssertImage(pixels, width, height, true, png);
    }

    [Fact]
    public void GivenARowTooWideToRepeat_WhenAnImageIsWritten_ThenItIsAPngOfItsColors()
    {
        const int Width = 10923;
        const int Height = 2;
        var pixels = CreateDifferentPixels(Width, Height, 1, Height);

        var png = Write(pixels, Width, Height, true);

        AssertImage(pixels, Width, Height, true, png);
    }

    [Fact]
    public void GivenARepeatTooManyRowsBack_WhenAnImageIsWritten_ThenItIsAPngOfItsColors()
    {
        const int Width = 2;
        const int Height = 5401;
        const int LastRowStart = (Height - 1) * Width * 4;
        var pixels = new byte[Width * Height * 4];
        var row = CreateDifferentPixels(Width, 1, 1, 1);
        row.CopyTo(pixels, 0);
        row.CopyTo(pixels, LastRowStart);

        var png = Write(pixels, Width, Height, true);

        AssertImage(pixels, Width, Height, true, png);
    }

    [Fact]
    public void GivenAWhiteImage_WhenItIsWritten_ThenItIsAPngOfItsColors()
    {
        const int Width = 2048;
        const int Height = 2;
        var pixels = new byte[Width * Height * 4];
        Array.Fill(pixels, byte.MaxValue);

        var png = Write(pixels, Width, Height, true);

        AssertImage(pixels, Width, Height, true, png);
    }

    private static byte[] CreateDifferentPixels(
        int width,
        int height,
        int sameColumnCount,
        int sameRowCount)
    {
        const int FirstLongLiteral = 144;
        const int LongLiteralCount = 112;
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++)
        {
            var color = (i / width / sameRowCount * width) + (i % width / sameColumnCount);
            pixels[i * 4] = (byte)(FirstLongLiteral + (color % LongLiteralCount));
            pixels[(i * 4) + 1] = (byte)(FirstLongLiteral + (color / LongLiteralCount % LongLiteralCount));
            pixels[(i * 4) + 2] = (byte)(FirstLongLiteral + (color / LongLiteralCount / LongLiteralCount));
        }

        return pixels;
    }

    private static byte[] CreateRepeatingPixels(
        int width,
        int height,
        int colorCount)
    {
        var pixels = new byte[width * height * 4];
        var state = 1U;
        var color = 0U;
        var left = 0U;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (left == 0)
            {
                state = (state * 1664525) + 1013904223;
                left = 1 + ((state >> 8) % 200);
                color = ((state >> 16) % (uint)colorCount) * 2654435761;
            }

            BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(i), color);
            left--;
        }

        return pixels;
    }

    private static byte[] Write(
        byte[] pixels,
        int width,
        int height,
        bool isBgra)
    {
        var png = new byte[Png.GetMostBytes(width, height)];
        var length = Png.Write(pixels, width, height, isBgra, png);
        return png[..length];
    }

    private static void AssertImage(
        byte[] pixels,
        int width,
        int height,
        bool isBgra,
        byte[] png)
    {
        var image = PngImage.Read(png);
        Assert.Equal(width, image.Width);
        Assert.Equal(height, image.Height);
        var expected = new byte[pixels.Length / 4 * 3];
        for (var i = 0; i < pixels.Length / 4; i++)
        {
            expected[i * 3] = isBgra ? pixels[(i * 4) + 2] : pixels[i * 4];
            expected[(i * 3) + 1] = pixels[(i * 4) + 1];
            expected[(i * 3) + 2] = isBgra ? pixels[i * 4] : pixels[(i * 4) + 2];
        }

        Assert.True(expected.AsSpan().SequenceEqual(image.Pixels));
    }
}
