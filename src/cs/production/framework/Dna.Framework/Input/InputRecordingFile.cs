// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class InputRecordingFile
{
    public const int MostBlockBytes = 64 * 1024;
    public const int BlockHeaderBytes = sizeof(byte) + (2 * sizeof(int));
    public const int HeaderBytes = 8 + sizeof(uint);

    private const int MostEntriesBytes = 512 * 1024 * 1024;
    private const uint Version = 1;
    private const byte Uncompressed = 0;
    private const byte CompressedWithLz4 = 1;

    private static ReadOnlySpan<byte> Name => "DNAINPUT"u8;

    public static bool IsBinary(ReadOnlySpan<byte> file)
    {
        return file.StartsWith(Name);
    }

    public static void WriteHeader(Span<byte> destination)
    {
        Name.CopyTo(destination);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[Name.Length..], Version);
    }

    public static ReadOnlySpan<byte> WriteBlock(
        ReadOnlySpan<byte> bytes,
        Span<byte> block,
        int compressedLength)
    {
        var isCompressed = compressedLength < bytes.Length;
        var length = isCompressed ? compressedLength : bytes.Length;
        if (!isCompressed)
        {
            bytes.CopyTo(block[BlockHeaderBytes..]);
        }

        block[0] = isCompressed ? CompressedWithLz4 : Uncompressed;
        BinaryPrimitives.WriteInt32LittleEndian(block[1..], bytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(block[(1 + sizeof(int))..], length);
        return block[..(BlockHeaderBytes + length)];
    }

    public static Result ToText(
        ReadOnlySpan<byte> file,
        StringSpan path,
        out MemoryBlock text)
    {
        text = default;
        if (file.Length < HeaderBytes || BinaryPrimitives.ReadUInt32LittleEndian(file[Name.Length..]) != Version)
        {
            return Error.Create(ErrorCode.WrongVersion, "The input recording '{0}' is from another version of DNA: convert it to text with that version."u8, path);
        }

        var blocks = file[HeaderBytes..];
        if (!TryMeasure(blocks, out var length, out var isCut))
        {
            return CreateDamagedError(path);
        }

        if (isCut)
        {
            Log.Warning("The input recording '{0}' ends in the middle, as after a crash, so its last second may be missing."u8, path);
        }

        if (length > MostEntriesBytes)
        {
            return Error.Create(ErrorCode.OutOfRange, "The input recording '{0}' is too long to read: it has {1} bytes, and {2} is the most."u8, path, length, MostEntriesBytes);
        }

        var entries = Memory.Allocator.Allocate(length);
        var written = ArrayDynamic.Create<byte>(Memory.Allocator);
        var isRead = TryDecompress(blocks, entries.Bytes) && TryAddText(entries.Bytes, written);
        Memory.Allocator.Free(entries);
        if (isRead)
        {
            text = Memory.Allocator.Allocate(written.Count);
            written.AsSpan().CopyTo(text.Bytes);
        }

        written.Destroy();
        return isRead ? Result.Success : CreateDamagedError(path);
    }

    private static bool TryAddText(ReadOnlySpan<byte> entries, ArrayDynamic<byte> text)
    {
        Span<byte> line = stackalloc byte[InputRecordingText.MostLineBytes];
        var writer = default(InputRecordingText);
        var reader = new BytesReader(entries);
        while (!reader.Rest.IsEmpty)
        {
            if (!writer.TryWriteNext(ref reader, line, out var length))
            {
                return false;
            }

            _ = text.AddRange(line[..length]);
        }

        return true;
    }

    private static Error CreateDamagedError(StringSpan path)
    {
        return Error.Create(ErrorCode.FileDamaged, "The input recording '{0}' is damaged."u8, path);
    }

    private static bool TryMeasure(
        ReadOnlySpan<byte> blocks,
        out int length,
        out bool isCut)
    {
        length = 0;
        isCut = false;
        while (!blocks.IsEmpty)
        {
            var header = new BytesReader(blocks);
            _ = header.Read<byte>();
            var blockLength = header.Read<int>();
            var storedLength = header.Read<int>();
            if (header.IsPastEnd || (storedLength is >= 0 and <= MostBlockBytes && storedLength > header.Rest.Length))
            {
                isCut = true;
                return true;
            }

            if (storedLength is < 0 or > MostBlockBytes || blockLength is < 0 or > MostBlockBytes || length > int.MaxValue - blockLength)
            {
                return false;
            }

            length += blockLength;
            blocks = header.Rest[storedLength..];
        }

        return true;
    }

    private static bool TryDecompress(ReadOnlySpan<byte> blocks, Span<byte> entries)
    {
        var length = 0;
        while (TryTakeBlock(ref blocks, out var compression, out var blockLength, out var bytes))
        {
            if (compression == Uncompressed && bytes.Length == blockLength)
            {
                bytes.CopyTo(entries[length..]);
            }
            else if (compression != CompressedWithLz4 || !Lz4.Decompress(bytes, entries[..(length + blockLength)], length))
            {
                return false;
            }

            length += blockLength;
        }

        return true;
    }

    private static bool TryTakeBlock(
        ref ReadOnlySpan<byte> blocks,
        out byte compression,
        out int blockLength,
        out ReadOnlySpan<byte> bytes)
    {
        var reader = new BytesReader(blocks);
        compression = reader.Read<byte>();
        blockLength = reader.Read<int>();
        bytes = reader.Read(reader.Read<int>());
        if (reader.IsPastEnd)
        {
            return false;
        }

        blocks = reader.Rest;
        return true;
    }
}
