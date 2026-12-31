// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework;

internal static class PngCompressor
{
    private const int BytesPerPixel = 3;
    private const int MostRepeatedPixels = 86;
    private const int MostDistance = 32768;
    private const int MostBitsPerPixel = 27;
    private const int LiteralCount = 256;
    private const int HashBits = 10;
    private const ulong HashMultiplier = 0x9E3779B97F4A7C15;
    private const uint ChecksumModulus = 65521;
    private const int PixelsBeforeModulus = 1024;

    public static long GetMostBytes(int width, int height)
    {
        var bits = 10 + (height * (8 + ((long)width * MostBitsPerPixel)));
        return (bits + 7) / 8;
    }

    public static int Compress(
        ReadOnlySpan<uint> pixels,
        int width,
        int height,
        bool isBgra,
        Span<byte> destination)
    {
        Span<PngCode> literals = stackalloc PngCode[LiteralCount];
        Span<PngCode> lengths = stackalloc PngCode[MostRepeatedPixels + 1];
        Span<int> table = stackalloc int[1 << HashBits];
        table.Clear();
        MakeLiterals(literals);
        MakeLengths(lengths);
        var bits = new PngBits(destination);
        bits.Write(new PngCode(0b011, 3));
        for (var y = 0; y < height; y++)
        {
            bits.Write(literals[0]);
            var rowStart = y * width;
            var rowEnd = rowStart + width;
            var index = rowStart;
            while (index < rowEnd)
            {
                var repeat = FindRepeat(pixels, table, width, rowStart, index);
                if (repeat.PixelCount == 0)
                {
                    WriteColor(pixels[index], isBgra, literals, ref bits);
                    index++;
                    continue;
                }

                WriteRepeat(repeat, lengths, ref bits);
                index += repeat.PixelCount;
            }
        }

        bits.Write(PngCode.FromHuffman(0, 7));
        return bits.Finish();
    }

    public static uint GetChecksum(
        ReadOnlySpan<uint> pixels,
        int width,
        int height,
        bool isBgra)
    {
        var sum = 1U;
        var sumOfSums = 0U;
        var redShift = isBgra ? 16 : 0;
        var blueShift = isBgra ? 0 : 16;
        for (var y = 0; y < height; y++)
        {
            sumOfSums += sum;
            var row = pixels.Slice(y * width, width);
            while (!row.IsEmpty)
            {
                var part = row[..Math.Min(row.Length, PixelsBeforeModulus)];
                foreach (var pixel in part)
                {
                    var red = (pixel >> redShift) & byte.MaxValue;
                    var green = (pixel >> 8) & byte.MaxValue;
                    var blue = (pixel >> blueShift) & byte.MaxValue;
                    sumOfSums += (3 * (sum + red)) + (2 * green) + blue;
                    sum += red + green + blue;
                }

                sum %= ChecksumModulus;
                sumOfSums %= ChecksumModulus;
                row = row[part.Length..];
            }
        }

        return (sumOfSums << 16) | sum;
    }

    private static PngRepeat FindRepeat(
        ReadOnlySpan<uint> pixels,
        Span<int> table,
        int width,
        int rowStart,
        int index)
    {
        var repeat = default(PngRepeat);
        var most = rowStart + width - index;
        if (index > rowStart)
        {
            TryLonger(pixels, index, index - 1, most, BytesPerPixel, ref repeat);
        }

        var rowBytes = 1 + (width * BytesPerPixel);
        if (rowStart > 0 && rowBytes <= MostDistance)
        {
            TryLonger(pixels, index, index - width, most, rowBytes, ref repeat);
        }

        if (most < 2)
        {
            return repeat;
        }

        var twoPixels = pixels[index] | ((ulong)pixels[index + 1] << 32);
        ref var entry = ref table[(int)((twoPixels * HashMultiplier) >> (64 - HashBits))];
        var candidate = entry - 1;
        entry = index + 1;
        if (candidate < 0 || index - candidate > MostDistance / BytesPerPixel)
        {
            return repeat;
        }

        var rowsBack = (rowStart - candidate + width - 1) / width;
        var candidateRowEnd = rowStart - (rowsBack * width) + width;
        var distance = ((index - candidate) * BytesPerPixel) + rowsBack;
        if (distance <= MostDistance)
        {
            TryLonger(pixels, index, candidate, Math.Min(most, candidateRowEnd - candidate), distance, ref repeat);
        }

        return repeat;
    }

    private static void TryLonger(
        ReadOnlySpan<uint> pixels,
        int index,
        int candidate,
        int most,
        int distance,
        ref PngRepeat repeat)
    {
        if (repeat.PixelCount >= most)
        {
            return;
        }

        var here = pixels.Slice(index, most);
        var there = pixels.Slice(candidate, most);
        if (here[repeat.PixelCount] != there[repeat.PixelCount])
        {
            return;
        }

        var pixelCount = 0;
        while (pixelCount < here.Length && here[pixelCount] == there[pixelCount])
        {
            pixelCount++;
        }

        if (pixelCount > repeat.PixelCount)
        {
            repeat = new PngRepeat(pixelCount, distance);
        }
    }

    private static void WriteColor(
        uint pixel,
        bool isBgra,
        scoped ReadOnlySpan<PngCode> literals,
        ref PngBits bits)
    {
        var first = literals[(byte)pixel];
        var green = literals[(byte)(pixel >> 8)];
        var third = literals[(byte)(pixel >> 16)];
        bits.Write(isBgra ? third.Then(green).Then(first) : first.Then(green).Then(third));
    }

    private static void WriteRepeat(
        PngRepeat repeat,
        scoped ReadOnlySpan<PngCode> lengths,
        ref PngBits bits)
    {
        var distance = MakeDistance(repeat.Distance);
        var left = repeat.PixelCount;
        while (left > 0)
        {
            var count = Math.Min(left, MostRepeatedPixels);
            bits.Write(lengths[count].Then(distance));
            left -= count;
        }
    }

    private static void MakeLiterals(Span<PngCode> literals)
    {
        for (var i = 0; i < literals.Length; i++)
        {
            literals[i] = i < 144 ? PngCode.FromHuffman(0x30 + i, 8) : PngCode.FromHuffman(0x190 + i - 144, 9);
        }
    }

    private static void MakeLengths(Span<PngCode> lengths)
    {
        for (var pixelCount = 1; pixelCount < MostRepeatedPixels; pixelCount++)
        {
            var value = (pixelCount * BytesPerPixel) - 3;
            var extraCount = Math.Max(BitOperations.Log2((uint)value | 1) - 2, 0);
            var symbol = 1 + (extraCount * 4) + (value >> extraCount);
            var code = symbol < 24 ? PngCode.FromHuffman(symbol, 7) : PngCode.FromHuffman(0xC0 + symbol - 24, 8);
            lengths[pixelCount] = code.Then(new PngCode((uint)value & ((1U << extraCount) - 1), extraCount));
        }

        lengths[MostRepeatedPixels] = PngCode.FromHuffman(0xC5, 8);
    }

    private static PngCode MakeDistance(int distance)
    {
        var value = distance - 1;
        var extraCount = Math.Max(BitOperations.Log2((uint)value | 1) - 1, 0);
        var symbol = (extraCount * 2) + (value >> extraCount);
        var extra = new PngCode((uint)value & ((1U << extraCount) - 1), extraCount);
        return PngCode.FromHuffman(symbol, 5).Then(extra);
    }
}
