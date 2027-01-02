// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class PixelFunctions
{
    private const int BytesPerPixel = 4;

    public static void Shrink(
        ReadOnlySpan<byte> pixels,
        int width,
        int height,
        Span<byte> shrunk,
        int shrunkWidth,
        int shrunkHeight)
    {
        for (var y = 0; y < shrunkHeight; y++)
        {
            var top = GetPosition(y, shrunkHeight, height);
            var bottom = GetPosition(y + 1, shrunkHeight, height);
            for (var x = 0; x < shrunkWidth; x++)
            {
                var left = GetPosition(x, shrunkWidth, width);
                var right = GetPosition(x + 1, shrunkWidth, width);
                WriteAverage(
                    pixels[(((top * width) + left) * BytesPerPixel)..],
                    width * BytesPerPixel,
                    right - left,
                    bottom - top,
                    shrunk.Slice(((y * shrunkWidth) + x) * BytesPerPixel, BytesPerPixel));
            }
        }
    }

    private static int GetPosition(
        int shrunkPosition,
        int shrunkSide,
        int side)
    {
        return (int)((long)shrunkPosition * side / shrunkSide);
    }

    private static void WriteAverage(
        ReadOnlySpan<byte> pixels,
        int rowBytes,
        int width,
        int height,
        Span<byte> average)
    {
        for (var channel = 0; channel < BytesPerPixel; channel++)
        {
            var sum = 0;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    sum += pixels[(y * rowBytes) + (x * BytesPerPixel) + channel];
                }
            }

            average[channel] = (byte)(sum / (width * height));
        }
    }
}
