// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerDelayedPackets
{
    public const int Capacity = 1024;

    private ArrayBounded<MultiplayerDelayedPacket> _packets;
    private TimeSpan _delay;
    private int _first;
    private int _count;

    public readonly bool IsAlive => _packets.IsAlive;

    public readonly bool IsFull => _count == Capacity;

    public static MultiplayerDelayedPackets Create(TimeSpan delay)
    {
        var packets = ArrayBounded.Create<MultiplayerDelayedPacket>(Memory.Allocator, Capacity);
        for (var i = 0; i < Capacity; i++)
        {
            _ = packets.Add(default);
        }

        return new MultiplayerDelayedPackets
        {
            _packets = packets,
            _delay = delay
        };
    }

    public void Add(
        TimeSpan now,
        NetworkAddress from,
        ReadOnlySpan<byte> packet)
    {
        if (IsFull)
        {
            Checks.Fail("A packet was added to {0} delayed ones, which is the most."u8, Capacity);
            return;
        }

        ref var added = ref _packets[(_first + _count) % Capacity];
        added.Time = now + _delay;
        added.From = from;
        added.Length = packet.Length;
        packet.CopyTo(added.Bytes[..]);
        _count++;
    }

    public bool TryTake(
        TimeSpan now,
        Span<byte> destination,
        out NetworkAddress from,
        out int packetBytes)
    {
        from = default;
        packetBytes = 0;
        if (_count == 0)
        {
            return false;
        }

        ref readonly var packet = ref _packets[_first];
        if (now < packet.Time)
        {
            return false;
        }

        from = packet.From;
        packetBytes = packet.Length;
        packet.Bytes[..packet.Length].CopyTo(destination);
        _first = (_first + 1) % Capacity;
        _count--;
        return true;
    }

    public void Destroy()
    {
        _packets.Destroy();
        this = default;
    }
}
