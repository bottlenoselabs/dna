// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.IO.Compression;

namespace bottlenoselabs.Assetyard;

internal static class PngReader
{
    public const int BytesPerPixel = 4;

    private const int ChunkHeaderSize = 8;
    private const int ChunkChecksumSize = 4;
    private const int PaletteColorSize = 3;
    private const string CutShort = "is cut short";

    private static ReadOnlySpan<byte> Signature => [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

    public static bool TryRead(
        ReadOnlySpan<byte> png,
        out RawImage image,
        out string problem)
    {
        image = default;
        if (!png.StartsWith(Signature))
        {
            problem = "isn't a PNG";
            return false;
        }

        var header = default(PngHeader);
        var hasHeader = false;
        var isEnded = false;
        var palette = default(ReadOnlySpan<byte>);
        var transparency = default(ReadOnlySpan<byte>);
        using var compressed = new MemoryStream();
        var rest = png[Signature.Length..];
        while (!isEnded)
        {
            if (!TryReadChunk(ref rest, out var type, out var data))
            {
                problem = CutShort;
                return false;
            }

            if (!hasHeader)
            {
                if (!type.SequenceEqual("IHDR"u8) || data.Length != PngHeader.Size)
                {
                    problem = "doesn't start with its size";
                    return false;
                }

                if (!PngHeader.TryRead(data, out header, out problem))
                {
                    return false;
                }

                hasHeader = true;
            }
            else if (type.SequenceEqual("PLTE"u8))
            {
                palette = data;
            }
            else if (type.SequenceEqual("tRNS"u8))
            {
                transparency = data;
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                compressed.Write(data);
            }

            isEnded = type.SequenceEqual("IEND"u8);
        }

        if (!transparency.IsEmpty && header.ColorType != PngColorType.Palette)
        {
            problem = "has one color that's transparent: save it with alpha";
            return false;
        }

        if (!TryDecompress(
            compressed,
            header,
            out var rows,
            out problem))
        {
            return false;
        }

        if (!TryUndoFilters(rows, header))
        {
            problem = "has a row with a filter that PNG doesn't have";
            return false;
        }

        var pixels = new byte[header.Width * (long)header.Height * BytesPerPixel];
        for (var y = 0; y < header.Height; y++)
        {
            var row = rows.AsSpan((y * (1 + header.RowSize)) + 1, header.RowSize);
            for (var x = 0; x < header.Width; x++)
            {
                var pixel = pixels.AsSpan(((y * header.Width) + x) * BytesPerPixel, BytesPerPixel);
                if (!TryReadPixel(
                    row,
                    x,
                    header,
                    palette,
                    transparency,
                    pixel))
                {
                    problem = "has a pixel with a color that isn't in its palette";
                    return false;
                }
            }
        }

        image = new RawImage
        {
            Width = header.Width,
            Height = header.Height,
            Pixels = pixels
        };
        return true;
    }

    private static bool TryReadChunk(
        scoped ref ReadOnlySpan<byte> rest,
        out ReadOnlySpan<byte> type,
        out ReadOnlySpan<byte> data)
    {
        type = default;
        data = default;
        if (rest.Length < ChunkHeaderSize + ChunkChecksumSize)
        {
            return false;
        }

        var length = BinaryPrimitives.ReadUInt32BigEndian(rest);
        if (length > rest.Length - ChunkHeaderSize - ChunkChecksumSize)
        {
            return false;
        }

        type = rest.Slice(sizeof(uint), sizeof(uint));
        data = rest.Slice(ChunkHeaderSize, (int)length);
        rest = rest[(ChunkHeaderSize + (int)length + ChunkChecksumSize)..];
        return true;
    }

    private static bool TryDecompress(
        MemoryStream compressed,
        in PngHeader header,
        out byte[] rows,
        out string problem)
    {
        rows = [];
        problem = CutShort;
        var size = header.Height * (1L + header.RowSize);
        if (size > Array.MaxLength)
        {
            problem = "has more pixels than can be read";
            return false;
        }

        rows = new byte[size];
        compressed.Position = 0;
        try
        {
            using var stream = new ZLibStream(compressed, CompressionMode.Decompress);
            return stream.ReadAtLeast(rows, rows.Length, false) == rows.Length;
        }
        catch (InvalidDataException)
        {
            problem = "is damaged";
            return false;
        }
    }

    private static bool TryUndoFilters(byte[] rows, in PngHeader header)
    {
        var above = new byte[header.RowSize].AsSpan();
        for (var y = 0; y < header.Height; y++)
        {
            var start = y * (1 + header.RowSize);
            var filter = rows[start];
            var row = rows.AsSpan(start + 1, header.RowSize);
            for (var i = 0; i < row.Length; i++)
            {
                var hasLeft = i >= header.BytesPerPixel;
                var left = hasLeft ? row[i - header.BytesPerPixel] : 0;
                var aboveLeft = hasLeft ? above[i - header.BytesPerPixel] : 0;
                var predicted = filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => above[i],
                    3 => (left + above[i]) / 2,
                    4 => PredictFromNearest(left, above[i], aboveLeft),
                    _ => -1
                };
                if (predicted < 0)
                {
                    return false;
                }

                row[i] = (byte)(row[i] + predicted);
            }

            above = row;
        }

        return true;
    }

    private static int PredictFromNearest(
        int left,
        int above,
        int aboveLeft)
    {
        var estimate = left + above - aboveLeft;
        var toLeft = Math.Abs(estimate - left);
        var toAbove = Math.Abs(estimate - above);
        var toAboveLeft = Math.Abs(estimate - aboveLeft);
        if (toLeft <= toAbove && toLeft <= toAboveLeft)
        {
            return left;
        }

        return toAbove <= toAboveLeft ? above : aboveLeft;
    }

    private static bool TryReadPixel(
        ReadOnlySpan<byte> row,
        int x,
        in PngHeader header,
        ReadOnlySpan<byte> palette,
        ReadOnlySpan<byte> transparency,
        Span<byte> pixel)
    {
        pixel[3] = byte.MaxValue;
        var samples = row[(x * header.SampleCount * header.BitDepth / 8)..];
        switch (header.ColorType)
        {
            case PngColorType.Color:
                samples[..3].CopyTo(pixel);
                return true;
            case PngColorType.ColorAndAlpha:
                samples[..4].CopyTo(pixel);
                return true;
            case PngColorType.GrayAndAlpha:
                pixel[..3].Fill(samples[0]);
                pixel[3] = samples[1];
                return true;
        }

        var pixelsPerByte = 8 / header.BitDepth;
        var bitsAfter = (pixelsPerByte - 1 - (x % pixelsPerByte)) * header.BitDepth;
        var largest = (1 << header.BitDepth) - 1;
        var value = (samples[0] >> bitsAfter) & largest;
        if (header.ColorType == PngColorType.Gray)
        {
            pixel[..3].Fill((byte)(value * byte.MaxValue / largest));
            return true;
        }

        var colorStart = value * PaletteColorSize;
        if (colorStart + PaletteColorSize > palette.Length)
        {
            return false;
        }

        palette.Slice(colorStart, PaletteColorSize).CopyTo(pixel);
        if (value < transparency.Length)
        {
            pixel[3] = transparency[value];
        }

        return true;
    }
}
