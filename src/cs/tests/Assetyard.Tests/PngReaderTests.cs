// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard.Tests;

public sealed class PngReaderTests
{
    private const byte Gray = 0;
    private const byte Color = 2;
    private const byte Palette = 3;
    private const byte GrayAndAlpha = 4;
    private const byte ColorAndAlpha = 6;

    [Fact]
    public void WhenPixelsWithAlphaAreRead_ThenTheyAreAsTheyWere()
    {
        var png = Write(2, 1, 8, ColorAndAlpha, 0, 1, 2, 3, 4, 5, 6, 7, 0);

        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 0], Read(png, 2, 1));
    }

    [Fact]
    public void WhenPixelsWithoutAlphaAreRead_ThenTheyAreOpaque()
    {
        var png = Write(1, 2, 8, Color, 0, 1, 2, 3, 0, 4, 5, 6);

        Assert.Equal([1, 2, 3, 255, 4, 5, 6, 255], Read(png, 1, 2));
    }

    [Fact]
    public void WhenGrayPixelsWithAlphaAreRead_ThenTheGrayIsTheSameInRedGreenAndBlue()
    {
        Assert.Equal([9, 9, 9, 40], Read(Write(1, 1, 8, GrayAndAlpha, 0, 9, 40), 1, 1));
    }

    [Fact]
    public void WhenGrayPixelsOfTwoBitsAreRead_ThenTheGrayIsTheSameInRedGreenAndBlue()
    {
        Assert.Equal([0, 0, 0, 255, 85, 85, 85, 255, 255, 255, 255, 255], Read(Write(3, 1, 2, Gray, 0, 0b00_01_11_00), 3, 1));
    }

    [Theory]
    [InlineData(1, 0b0_1_0_00000)]
    [InlineData(2, 0b00_01_00_00)]
    public void WhenPixelsOfAPaletteAreRead_ThenTheyHaveItsColorsAndTheirAlpha(byte bitDepth, byte row)
    {
        var png = PngWriter.Write(
            PngWriter.CreateHeader(3, 1, bitDepth, Palette),
            ("PLTE", [1, 2, 3, 4, 5, 6]),
            ("tRNS", [0]),
            ("IDAT", PngWriter.Compress(0, row)));

        Assert.Equal([1, 2, 3, 0, 4, 5, 6, 255, 1, 2, 3, 0], Read(png, 3, 1));
    }

    [Theory]
    [InlineData(0, 60, 80, 90)]
    [InlineData(1, 60, 20, 10)]
    [InlineData(2, 50, 60, 60)]
    [InlineData(3, 55, 40, 35)]
    [InlineData(4, 50, 20, 10)]
    public void GivenARowWithAFilter_WhenItIsRead_ThenTheFilterIsUndone(
        byte filter,
        byte first,
        byte second,
        byte third)
    {
        var png = Write(3, 2, 8, Gray, 0, 10, 20, 30, filter, first, second, third);

        var pixels = Read(png, 3, 2);

        Assert.Equal([10, 20, 30, 60, 80, 90], pixels.Where(static (_, i) => i % 4 == 0));
    }

    [Fact]
    public void GivenPixelsInSeveralChunks_WhenTheyAreRead_ThenTheyAreReadTogether()
    {
        var compressed = PngWriter.Compress(0, 1, 2, 3);
        var png = PngWriter.Write(
            PngWriter.CreateHeader(1, 1, 8, Color),
            ("IDAT", compressed[..5]),
            ("IDAT", compressed[5..]));

        Assert.Equal([1, 2, 3, 255], Read(png, 1, 1));
    }

    [Fact]
    public void WhenAFileThatEndsEarlyIsRead_ThenTheProblemIsThatItIsCutShort()
    {
        var png = Write(2, 1, 8, ColorAndAlpha, 0, 1, 2, 3, 4, 5, 6, 7, 0);
        for (var length = 8; length < png.Length; length++)
        {
            Assert.False(PngReader.TryRead(png.AsSpan(0, length), out _, out var problem));
            Assert.Equal("is cut short", problem);
        }
    }

    [Fact]
    public void WhenAFileThatIsNotAnImageIsRead_ThenTheProblemIsThatItIsNotAPng()
    {
        AssertProblem("isn't a PNG", "Not an image."u8.ToArray());
    }

    [Fact]
    public void WhenAnImageOf16BitsIsRead_ThenTheProblemSaysSo()
    {
        AssertProblem("16 bits", Write(1, 1, 16, Color, 0));
    }

    [Fact]
    public void WhenAnInterlacedImageIsRead_ThenTheProblemSaysSo()
    {
        AssertProblem("interlaced", PngWriter.Write(PngWriter.CreateHeader(1, 1, 8, Color, 1)));
    }

    [Fact]
    public void WhenAnImageWithoutAWidthIsRead_ThenTheProblemHasItsSize()
    {
        AssertProblem("0 by 1", Write(0, 1, 8, Color, 0));
    }

    [Fact]
    public void WhenAnImageThatIsTooWideIsRead_ThenTheProblemHasItsWidth()
    {
        AssertProblem("16385", Write(16385, 1, 8, Color, 0));
    }

    [Fact]
    public void WhenAnImageWithColorsThatPngDoesNotHaveIsRead_ThenTheProblemSaysSo()
    {
        AssertProblem("colors that PNG doesn't have", Write(1, 1, 8, 5, 0));
        AssertProblem("colors that PNG doesn't have", Write(1, 1, 4, Color, 0));
    }

    [Fact]
    public void WhenAnImageWithTooFewPixelsIsRead_ThenTheProblemIsThatItIsCutShort()
    {
        AssertProblem("cut short", Write(2, 2, 8, Color, 0, 1, 2, 3));
    }

    [Fact]
    public void WhenAnImageWithAnUnknownFilterIsRead_ThenTheProblemIsTheFilter()
    {
        AssertProblem("filter", Write(1, 1, 8, Gray, 9, 1));
    }

    [Fact]
    public void WhenAPixelThatIsNotInThePaletteIsRead_ThenTheProblemSaysSo()
    {
        AssertProblem("isn't in its palette", Write(1, 1, 8, Palette, 0, 1));
    }

    [Fact]
    public void WhenAnImageWithDamagedPixelsIsRead_ThenTheProblemSaysSo()
    {
        AssertProblem("damaged", PngWriter.Write(PngWriter.CreateHeader(1, 1, 8, Gray), ("IDAT", [1, 2, 3, 4])));
    }

    [Fact]
    public void WhenAnImageWithATransparentGrayIsRead_ThenTheProblemSaysToSaveItWithAlpha()
    {
        AssertProblem("save it with alpha", PngWriter.Write(PngWriter.CreateHeader(1, 1, 8, Gray), ("tRNS", [0, 1])));
    }

    private static void AssertProblem(string expected, byte[] png)
    {
        Assert.False(PngReader.TryRead(png, out _, out var problem));
        Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    private static byte[] Write(
        int width,
        int height,
        byte bitDepth,
        byte colorType,
        params byte[] rows)
    {
        return PngWriter.Write(PngWriter.CreateHeader(width, height, bitDepth, colorType), ("IDAT", PngWriter.Compress(rows)));
    }

    private static byte[] Read(
        byte[] png,
        int width,
        int height)
    {
        Assert.True(PngReader.TryRead(png, out var image, out var problem), problem);
        Assert.Equal(width, image.Width);
        Assert.Equal(height, image.Height);
        return image.Pixels;
    }
}
