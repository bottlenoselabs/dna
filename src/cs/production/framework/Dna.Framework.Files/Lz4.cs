// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class Lz4
{
    public const int HistoryBytes = 64 * 1024;
    public const int TableLength = 1 << HashBits;

    private const int HashBits = 13;
    private const uint HashMultiplier = 2654435761;
    private const int MostOffset = ushort.MaxValue;
    private const int LeastMatchLength = 4;
    private const int LastLiteralCount = 5;
    private const int LastMatchDistance = 12;
    private const int MostLengthInToken = 15;
    private const int BytesBeforeSkipping = 64;

    public static int GetMostCompressedBytes(int length)
    {
        return length + (length / byte.MaxValue) + 16;
    }

    public static int Compress(
        ReadOnlySpan<byte> bytes,
        int historyLength,
        int position,
        Span<int> table,
        Span<byte> destination)
    {
        var length = 0;
        var literalStart = historyLength;
        var index = historyLength;
        while (index <= bytes.Length - LastMatchDistance)
        {
            var sequence = BinaryPrimitives.ReadUInt32LittleEndian(bytes[index..]);
            ref var entry = ref table[(int)((sequence * HashMultiplier) >> (32 - HashBits))];
            var candidate = entry - 1 - position;
            entry = position + index + 1;
            var isMatch = candidate >= 0 && index - candidate <= MostOffset && BinaryPrimitives.ReadUInt32LittleEndian(bytes[candidate..]) == sequence;
            if (!isMatch)
            {
                index += 1 + ((index - literalStart) / BytesBeforeSkipping);
                continue;
            }

            var most = bytes.Length - LastLiteralCount - index;
            var matchLength = bytes.Slice(index, most).CommonPrefixLength(bytes[candidate..]);
            WriteSequence(
                bytes[literalStart..index],
                index - candidate,
                matchLength,
                destination,
                ref length);
            index += matchLength;
            literalStart = index;
        }

        WriteLiterals(
            bytes[literalStart..],
            0,
            destination,
            ref length);
        return length;
    }

    public static bool Decompress(
        ReadOnlySpan<byte> compressed,
        Span<byte> bytes,
        int historyLength)
    {
        var length = historyLength;
        while (!compressed.IsEmpty)
        {
            var token = compressed[0];
            compressed = compressed[1..];
            if (!TryReadLength(ref compressed, token >> 4, out var literalCount) || literalCount > compressed.Length || literalCount > bytes.Length - length)
            {
                return false;
            }

            compressed[..literalCount].CopyTo(bytes[length..]);
            compressed = compressed[literalCount..];
            length += literalCount;
            if (compressed.IsEmpty)
            {
                return length == bytes.Length;
            }

            if (!TryCopyMatch(ref compressed, token & MostLengthInToken, bytes, ref length))
            {
                return false;
            }
        }

        return false;
    }

    private static void WriteSequence(
        ReadOnlySpan<byte> literals,
        int offset,
        int matchLength,
        Span<byte> destination,
        ref int length)
    {
        var extraLength = matchLength - LeastMatchLength;
        WriteLiterals(
            literals,
            Math.Min(extraLength, MostLengthInToken),
            destination,
            ref length);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[length..], (ushort)offset);
        length += sizeof(ushort);
        WriteLength(extraLength, destination, ref length);
    }

    private static void WriteLiterals(
        ReadOnlySpan<byte> literals,
        int matchLengthInToken,
        Span<byte> destination,
        ref int length)
    {
        var literalLengthInToken = Math.Min(literals.Length, MostLengthInToken);
        destination[length++] = (byte)((literalLengthInToken << 4) | matchLengthInToken);
        WriteLength(literals.Length, destination, ref length);
        literals.CopyTo(destination[length..]);
        length += literals.Length;
    }

    private static void WriteLength(
        int value,
        Span<byte> destination,
        ref int length)
    {
        if (value < MostLengthInToken)
        {
            return;
        }

        var rest = value - MostLengthInToken;
        while (rest >= byte.MaxValue)
        {
            destination[length++] = byte.MaxValue;
            rest -= byte.MaxValue;
        }

        destination[length++] = (byte)rest;
    }

    private static bool TryReadLength(
        ref ReadOnlySpan<byte> compressed,
        int lengthInToken,
        out int length)
    {
        length = lengthInToken;
        if (lengthInToken < MostLengthInToken)
        {
            return true;
        }

        for (var i = 0; i < compressed.Length && length <= int.MaxValue - byte.MaxValue; i++)
        {
            length += compressed[i];
            if (compressed[i] < byte.MaxValue)
            {
                compressed = compressed[(i + 1)..];
                return true;
            }
        }

        return false;
    }

    private static bool TryCopyMatch(
        ref ReadOnlySpan<byte> compressed,
        int lengthInToken,
        Span<byte> bytes,
        ref int length)
    {
        if (compressed.Length < sizeof(ushort))
        {
            return false;
        }

        var offset = BinaryPrimitives.ReadUInt16LittleEndian(compressed);
        compressed = compressed[sizeof(ushort)..];
        if (!TryReadLength(ref compressed, lengthInToken, out var extraLength))
        {
            return false;
        }

        if (offset == 0 || offset > length || extraLength > bytes.Length - length - LeastMatchLength)
        {
            return false;
        }

        var end = length + extraLength + LeastMatchLength;
        while (length < end)
        {
            var count = Math.Min(offset, end - length);
            bytes.Slice(length - offset, count).CopyTo(bytes[length..]);
            length += count;
        }

        return true;
    }
}
