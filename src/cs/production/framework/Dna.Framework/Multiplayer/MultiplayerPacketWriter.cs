// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal ref struct MultiplayerPacketWriter
{
    private readonly Span<byte> _packet;
    private int _length;

    public MultiplayerPacketWriter(Span<byte> packet, MultiplayerPacketType type)
    {
        _packet = packet;
        Write(MultiplayerPacket.Format);
        Write(type);
    }

    public readonly ReadOnlySpan<byte> Written => _packet[.._length];

    public void Write<T>(T value)
        where T : unmanaged
    {
        unsafe
        {
            MemoryMarshal.Write(_packet[_length..], in value);
            _length += sizeof(T);
        }
    }

    public void Write(ReadOnlySpan<byte> bytes)
    {
        bytes.CopyTo(_packet[_length..]);
        _length += bytes.Length;
    }
}
