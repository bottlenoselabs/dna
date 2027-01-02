// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal static class GlbReader
{
    private const int HeaderSize = 12;
    private const int ChunkHeaderSize = 8;
    private const int Version = 2;
    private const string CutShort = "is cut short or damaged";

    public static bool TryRead(
        ReadOnlySpan<byte> glb,
        out ReadOnlySpan<byte> json,
        out ReadOnlySpan<byte> data,
        out string problem)
    {
        json = default;
        data = default;
        if (!glb.StartsWith("glTF"u8))
        {
            problem = "isn't a .glb file";
            return false;
        }

        if (glb.Length < HeaderSize)
        {
            problem = CutShort;
            return false;
        }

        var version = BinaryPrimitives.ReadUInt32LittleEndian(glb[4..]);
        if (version != Version)
        {
            problem = $"has version {version} of glTF: export it with version {Version}";
            return false;
        }

        var length = BinaryPrimitives.ReadUInt32LittleEndian(glb[8..]);
        if (length < HeaderSize || length > glb.Length)
        {
            problem = CutShort;
            return false;
        }

        var rest = glb[HeaderSize..(int)length];
        if (!TryReadChunk(ref rest, "JSON"u8, out json) || (!rest.IsEmpty && !TryReadChunk(ref rest, "BIN\0"u8, out data)))
        {
            problem = CutShort;
            return false;
        }

        problem = string.Empty;
        return true;
    }

    private static bool TryReadChunk(
        scoped ref ReadOnlySpan<byte> rest,
        scoped ReadOnlySpan<byte> type,
        out ReadOnlySpan<byte> data)
    {
        data = default;
        if (rest.Length < ChunkHeaderSize || !rest[sizeof(uint)..].StartsWith(type))
        {
            return false;
        }

        var length = BinaryPrimitives.ReadUInt32LittleEndian(rest);
        if (length > rest.Length - ChunkHeaderSize)
        {
            return false;
        }

        data = rest.Slice(ChunkHeaderSize, (int)length);
        rest = rest[(ChunkHeaderSize + data.Length)..];
        return true;
    }
}
