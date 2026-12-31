// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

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
