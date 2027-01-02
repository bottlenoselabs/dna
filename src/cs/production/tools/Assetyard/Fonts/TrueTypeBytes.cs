// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Assetyard;

internal sealed class TrueTypeBytes
{
    private static readonly byte[] Zeros = new byte[sizeof(uint)];

    private readonly byte[] _bytes;

    public TrueTypeBytes(byte[] bytes)
    {
        _bytes = bytes;
    }

    public int Length => _bytes.Length;

    public bool IsCutShort { get; private set; }

    public byte ReadByte(int offset)
    {
        return Slice(offset, sizeof(byte))[0];
    }

    public sbyte ReadSByte(int offset)
    {
        return (sbyte)ReadByte(offset);
    }

    public ushort ReadUInt16(int offset)
    {
        return BinaryPrimitives.ReadUInt16BigEndian(Slice(offset, sizeof(ushort)));
    }

    public short ReadInt16(int offset)
    {
        return BinaryPrimitives.ReadInt16BigEndian(Slice(offset, sizeof(short)));
    }

    public int ReadOffset(int offset)
    {
        var value = BinaryPrimitives.ReadUInt32BigEndian(Slice(offset, sizeof(uint)));
        if (value > _bytes.Length)
        {
            IsCutShort = true;
            return _bytes.Length;
        }

        return (int)value;
    }

    public string ReadTag(int offset)
    {
        return Encoding.Latin1.GetString(Slice(offset, sizeof(uint)));
    }

    private ReadOnlySpan<byte> Slice(int offset, int length)
    {
        if (offset < 0 || offset > _bytes.Length - length)
        {
            IsCutShort = true;
            return Zeros.AsSpan(0, length);
        }

        return _bytes.AsSpan(offset, length);
    }
}
