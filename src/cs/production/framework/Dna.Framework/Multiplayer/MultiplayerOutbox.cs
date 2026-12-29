// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerOutbox
{
    private const int Capacity = 128;

    private ArrayBounded<MultiplayerPacket> _packets;

    public int Count { get; private set; }

    public static MultiplayerOutbox Create()
    {
        var packets = ArrayBounded.Create<MultiplayerPacket>(Memory.Allocator, Capacity);
        for (var i = 0; i < Capacity; i++)
        {
            _ = packets.Add(default);
        }

        return new MultiplayerOutbox { _packets = packets };
    }

    public void Add(NetworkAddress to, ReadOnlySpan<byte> packet)
    {
        if (Count == Capacity)
        {
            return;
        }

        ref var added = ref _packets[Count];
        added.To = to;
        added.Length = packet.Length;
        packet.CopyTo(added.Bytes[..]);
        Count++;
    }

    [UnscopedRef]
    public readonly ref readonly MultiplayerPacket Get(int index)
    {
        return ref _packets[index];
    }

    public void Clear()
    {
        Count = 0;
    }

    public void AddLeave(
        NetworkAddress to,
        ulong connection,
        MultiplayerEndReason reason)
    {
        const int leaveCount = 3;
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Leave);
        writer.Write(connection);
        writer.Write((byte)reason);
        for (var i = 0; i < leaveCount; i++)
        {
            Add(to, writer.Written);
        }
    }

    public void Destroy()
    {
        _packets.Destroy();
        this = default;
    }
}
