// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Runtime.Tests;

public sealed class PngTests
{
    private const int EndChunkBytes = 12;

    [Theory]
    [InlineData(3, 2, false, 1288563827)]
    [InlineData(3, 2, true, 1689409550)]
    [InlineData(200, 150, true, 4013707018)]
    public void WhenAnImageIsWritten_ThenItsDataHasTheSameChecksumWithEveryCompiler(
        int width,
        int height,
        bool isBgra,
        uint expected)
    {
        var png = new byte[Png.GetLength(width, height)];

        var length = Png.Write(CreatePixels(width, height), width, height, isBgra, png);

        Assert.Equal(png.Length, length);
        Assert.Equal(expected, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(length - EndChunkBytes - sizeof(uint))));
    }

    [Theory]
    [InlineData(3, 2, false)]
    [InlineData(3, 2, true)]
    [InlineData(200, 150, true)]
    public void WhenAnImageThatWasWrittenIsRead_ThenItHasTheSameSizeAndColors(
        int width,
        int height,
        bool isBgra)
    {
        var pixels = CreatePixels(width, height);
        var png = Write(pixels, width, height, isBgra);
        var read = new byte[pixels.Length];

        Assert.True(Png.TryReadSize(png, out var readWidth, out var readHeight));
        Png.ReadPixels(png, readWidth, readHeight, read);

        Assert.Equal((width, height), (readWidth, readHeight));
        for (var i = 0; i < pixels.Length; i += 4)
        {
            Assert.Equal(pixels[isBgra ? i + 2 : i], read[i]);
            Assert.Equal(pixels[i + 1], read[i + 1]);
            Assert.Equal(pixels[isBgra ? i : i + 2], read[i + 2]);
            Assert.Equal(byte.MaxValue, read[i + 3]);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 1)]
    [InlineData(16, 0x7F)]
    [InlineData(19, 200)]
    [InlineData(23, 0)]
    [InlineData(25, 3)]
    public void WhenAByteOfAnImagesStartIsWrong_ThenItIsNotRead(int position, byte value)
    {
        var png = Write(CreatePixels(3, 2), 3, 2, false);
        png[position] = value;

        Assert.False(Png.TryReadSize(png, out _, out _));
    }

    [Fact]
    public void WhenAnImageIsCutOff_ThenItIsNotRead()
    {
        var png = Write(CreatePixels(3, 2), 3, 2, false);

        for (var length = 0; length < png.Length; length++)
        {
            Assert.False(Png.TryReadSize(png.AsSpan(0, length), out _, out _));
        }
    }

    private static byte[] Write(
        byte[] pixels,
        int width,
        int height,
        bool isBgra)
    {
        var png = new byte[Png.GetLength(width, height)];
        _ = Png.Write(pixels, width, height, isBgra, png);
        return png;
    }

    internal static byte[] CreatePixels(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)((i * 7) + (i / 4));
        }

        return pixels;
    }
}
