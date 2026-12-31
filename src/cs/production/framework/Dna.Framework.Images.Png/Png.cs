// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Png
{
    private const int TextureBytesPerPixel = 4;
    private const int SignatureLength = 8;
    private const int ChunkOverhead = 12;
    private const int HeaderLength = 13;
    private const int ZlibOverhead = 6;
    private const int CrcTableLength = 256;

    public static long GetMostBytes(int width, int height)
    {
        var data = ZlibOverhead + PngCompressor.GetMostBytes(width, height);
        return SignatureLength + ChunkOverhead + HeaderLength + ChunkOverhead + data + ChunkOverhead;
    }

    public static int Write(
        ReadOnlySpan<byte> pixels,
        int width,
        int height,
        bool isBgra,
        Span<byte> destination)
    {
        var isWhole = width > 0 && height > 0 && height <= pixels.Length / TextureBytesPerPixel / width;
        if (!isWhole || destination.Length < GetMostBytes(width, height))
        {
            Checks.Fail("An image of {0} × {1} pixels doesn't fit in the bytes that Png.Write was given."u8, width, height);
            return 0;
        }

        Span<uint> crcTable = stackalloc uint[CrcTableLength];
        MakeCrcTable(crcTable);
        destination[0] = 0x89;
        "PNG\r\n\u001A\n"u8.CopyTo(destination[1..]);
        var position = SignatureLength;

        var headerStart = BeginChunk(destination, ref position, HeaderLength, "IHDR"u8);
        WriteBigEndian(destination, ref position, (uint)width);
        WriteBigEndian(destination, ref position, (uint)height);
        destination[position++] = 8;
        destination[position++] = 2;
        destination[position++] = 0;
        destination[position++] = 0;
        destination[position++] = 0;
        EndChunk(destination, ref position, headerStart, crcTable);

        var lengthStart = position;
        var dataStart = BeginChunk(destination, ref position, 0, "IDAT"u8);
        ReadOnlySpan<uint> colors;
        unsafe
        {
            colors = MemoryMarshal.Cast<byte, uint>(pixels);
        }

        destination[position++] = 0x78;
        destination[position++] = 0x01;
        position += PngCompressor.Compress(colors, width, height, isBgra, destination[position..]);
        WriteBigEndian(destination, ref position, PngCompressor.GetChecksum(colors, width, height, isBgra));
        WriteBigEndian(destination, ref lengthStart, (uint)(position - dataStart - sizeof(uint)));
        EndChunk(destination, ref position, dataStart, crcTable);

        var endStart = BeginChunk(destination, ref position, 0, "IEND"u8);
        EndChunk(destination, ref position, endStart, crcTable);
        return position;
    }

    private static int BeginChunk(
        Span<byte> destination,
        ref int position,
        uint length,
        ReadOnlySpan<byte> type)
    {
        WriteBigEndian(destination, ref position, length);
        var start = position;
        type.CopyTo(destination[position..]);
        position += type.Length;
        return start;
    }

    private static void EndChunk(
        Span<byte> destination,
        ref int position,
        int start,
        ReadOnlySpan<uint> crcTable)
    {
        var crc = uint.MaxValue;
        foreach (var value in destination[start..position])
        {
            crc = crcTable[(int)((crc ^ value) & 0xFF)] ^ (crc >> 8);
        }

        WriteBigEndian(destination, ref position, ~crc);
    }

    private static void WriteBigEndian(
        Span<byte> destination,
        ref int position,
        uint value)
    {
        destination[position++] = (byte)(value >> 24);
        destination[position++] = (byte)(value >> 16);
        destination[position++] = (byte)(value >> 8);
        destination[position++] = (byte)value;
    }

    private static void MakeCrcTable(Span<uint> crcTable)
    {
        for (var i = 0; i < crcTable.Length; i++)
        {
            var crc = (uint)i;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
            }

            crcTable[i] = crc;
        }
    }
}
