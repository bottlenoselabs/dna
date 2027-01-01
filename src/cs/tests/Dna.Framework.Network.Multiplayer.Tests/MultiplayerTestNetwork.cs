// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class MultiplayerTestNetwork
{
    private readonly List<MultiplayerTestPacket> _packets = [];
    private readonly MultiplayerTestNumbers _numbers = new();

    public double LostShare { get; set; }

    public TimeSpan ShortestTrip { get; set; }

    public TimeSpan LongestTrip { get; set; }

    public NetworkAddress CutOff { get; set; }

    public List<MultiplayerTestPacket> Sent { get; } = [];

    public void Send(
        NetworkAddress from,
        ref MultiplayerOutbox outbox,
        TimeSpan now)
    {
        for (var i = 0; i < outbox.Count; i++)
        {
            ref readonly var packet = ref outbox.Get(i);
            Send(from, packet.To, packet.Bytes[..packet.Length], now);
        }

        outbox.Clear();
    }

    public List<MultiplayerTestPacket> TakeArrived(NetworkAddress to, TimeSpan now)
    {
        var arrived = new List<MultiplayerTestPacket>();
        foreach (var packet in _packets)
        {
            if (packet.To == to && packet.ArrivesAt <= now)
            {
                var index = arrived.FindLastIndex(earlier => earlier.ArrivesAt <= packet.ArrivesAt) + 1;
                arrived.Insert(index, packet);
            }
        }

        _ = _packets.RemoveAll(packet => packet.To == to && packet.ArrivesAt <= now);
        return arrived;
    }

    public MultiplayerTestPacket GetFirstSent(Predicate<MultiplayerTestPacket> isMatch)
    {
        return Sent[Sent.FindIndex(isMatch)];
    }

    public MultiplayerTestPacket GetLastSent(Predicate<MultiplayerTestPacket> isMatch)
    {
        return Sent[Sent.FindLastIndex(isMatch)];
    }

    private void Send(
        NetworkAddress from,
        NetworkAddress to,
        ReadOnlySpan<byte> bytes,
        TimeSpan now)
    {
        var trip = ShortestTrip + ((LongestTrip - ShortestTrip) * _numbers.NextShare());
        var packet = new MultiplayerTestPacket(from, to, bytes.ToArray(), now + trip);
        Sent.Add(packet);
        var isLost = _numbers.NextShare() < LostShare || from == CutOff || to == CutOff;
        if (!isLost)
        {
            _packets.Add(packet);
        }
    }
}
