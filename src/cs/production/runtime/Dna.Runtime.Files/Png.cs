// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Runtime;

internal static class Png
{
    public const int MaximumSide = 16384;

    private const int StoredBlockLength = 65535;
    private const int BytesPerPixel = 3;
    private const int TextureBytesPerPixel = 4;
    private const int SignatureLength = 8;
    private const int ChunkOverhead = 12;
    private const int HeaderLength = 13;
    private const int ZlibOverhead = 6;
    private const int BlockHeaderLength = 5;
    private const uint AdlerModulus = 65521;
    private const int CrcTableLength = 256;
    private const int BlocksStart = SignatureLength + ChunkOverhead + HeaderLength + 8 + 2;

    private static ReadOnlySpan<byte> StartBeforeSize => [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, HeaderLength, (byte)'I', (byte)'H', (byte)'D', (byte)'R'];

    private static ReadOnlySpan<byte> FormatAfterSize => [8, 2, 0, 0, 0];

    public static long GetLength(int width, int height)
    {
        var raw = GetRawLength(width, height);
        var blocks = (raw + StoredBlockLength - 1) / StoredBlockLength;
        var data = ZlibOverhead + raw + (blocks * BlockHeaderLength);
        return SignatureLength + ChunkOverhead + HeaderLength + ChunkOverhead + data + ChunkOverhead;
    }

    public static int Write(
        ReadOnlySpan<byte> pixels,
        int width,
        int height,
        bool isBgra,
        Span<byte> destination)
    {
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

        var raw = GetRawLength(width, height);
        var blocks = (raw + StoredBlockLength - 1) / StoredBlockLength;
        var dataLength = ZlibOverhead + raw + (blocks * BlockHeaderLength);
        var dataStart = BeginChunk(destination, ref position, (uint)dataLength, "IDAT"u8);
        destination[position++] = 0x78;
        destination[position++] = 0x01;
        var stream = new PngStoredStream
        {
            Position = position,
            RawLeft = raw,
            AdlerA = 1
        };
        var rowLength = width * TextureBytesPerPixel;
        for (var y = 0; y < height; y++)
        {
            Put(destination, ref stream, 0);
            var row = pixels.Slice(y * rowLength, rowLength);
            for (var x = 0; x < rowLength; x += TextureBytesPerPixel)
            {
                Put(destination, ref stream, isBgra ? row[x + 2] : row[x]);
                Put(destination, ref stream, row[x + 1]);
                Put(destination, ref stream, isBgra ? row[x] : row[x + 2]);
            }
        }

        position = stream.Position;
        WriteBigEndian(destination, ref position, (stream.AdlerB << 16) | stream.AdlerA);
        EndChunk(destination, ref position, dataStart, crcTable);

        var endStart = BeginChunk(destination, ref position, 0, "IEND"u8);
        EndChunk(destination, ref position, endStart, crcTable);
        return position;
    }

    public static bool TryReadSize(
        ReadOnlySpan<byte> png,
        out int width,
        out int height)
    {
        width = 0;
        height = 0;
        if (png.Length < BlocksStart || !png.StartsWith(StartBeforeSize))
        {
            return false;
        }

        var size = png[StartBeforeSize.Length..];
        var wantedWidth = BinaryPrimitives.ReadUInt32BigEndian(size);
        var wantedHeight = BinaryPrimitives.ReadUInt32BigEndian(size[sizeof(uint)..]);
        if (wantedWidth is 0 or > MaximumSide || wantedHeight is 0 or > MaximumSide || !size[(2 * sizeof(uint))..].StartsWith(FormatAfterSize))
        {
            return false;
        }

        width = (int)wantedWidth;
        height = (int)wantedHeight;
        return png.Length == GetLength(width, height);
    }

    public static void ReadPixels(
        ReadOnlySpan<byte> png,
        int width,
        int height,
        Span<byte> destination)
    {
        var position = BlocksStart + BlockHeaderLength;
        var blockLeft = StoredBlockLength;
        var pixel = 0;
        for (var y = 0; y < height; y++)
        {
            _ = Take(png, ref position, ref blockLeft);
            for (var x = 0; x < width; x++)
            {
                destination[pixel] = Take(png, ref position, ref blockLeft);
                destination[pixel + 1] = Take(png, ref position, ref blockLeft);
                destination[pixel + 2] = Take(png, ref position, ref blockLeft);
                destination[pixel + 3] = byte.MaxValue;
                pixel += TextureBytesPerPixel;
            }
        }
    }

    private static byte Take(
        ReadOnlySpan<byte> png,
        ref int position,
        ref int blockLeft)
    {
        if (blockLeft == 0)
        {
            position += BlockHeaderLength;
            blockLeft = StoredBlockLength;
        }

        blockLeft--;
        return png[position++];
    }

    private static long GetRawLength(int width, int height)
    {
        return (long)height * (1 + ((long)width * BytesPerPixel));
    }

    private static void Put(
        Span<byte> destination,
        ref PngStoredStream stream,
        byte value)
    {
        if (stream.BlockLeft == 0)
        {
            var length = (int)Math.Min(stream.RawLeft, StoredBlockLength);
            stream.RawLeft -= length;
            destination[stream.Position++] = (byte)(stream.RawLeft == 0 ? 1 : 0);
            destination[stream.Position++] = (byte)length;
            destination[stream.Position++] = (byte)(length >> 8);
            destination[stream.Position++] = (byte)~length;
            destination[stream.Position++] = (byte)(~length >> 8);
            stream.BlockLeft = length;
        }

        destination[stream.Position++] = value;
        stream.BlockLeft--;
        stream.AdlerA = (stream.AdlerA + value) % AdlerModulus;
        stream.AdlerB = (stream.AdlerB + stream.AdlerA) % AdlerModulus;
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
