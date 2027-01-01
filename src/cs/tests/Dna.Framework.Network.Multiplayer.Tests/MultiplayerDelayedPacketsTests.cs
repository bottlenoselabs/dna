// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerDelayedPacketsTests : IDisposable
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(100);

    private MultiplayerDelayedPackets _packets = MultiplayerDelayedPackets.Create(Delay);

    public void Dispose()
    {
        _packets.Destroy();
    }

    [Fact]
    public void GivenAPacket_WhenItsDelayHasNotPassed_ThenItIsNotTaken()
    {
        var received = TimeSpan.FromSeconds(1);
        _packets.Add(received, GetAddress(4000), [1, 2, 3]);

        var isTaken = TryTake(received + Delay - TimeSpan.FromTicks(1), out _, out _);

        Assert.False(isTaken);
    }

    [Fact]
    public void GivenAPacket_WhenItsDelayHasPassed_ThenItIsTakenOnce()
    {
        _packets.Add(TimeSpan.Zero, GetAddress(4000), [1, 2, 3]);

        var isTaken = TryTake(Delay, out var from, out var packet);

        Assert.True(isTaken);
        Assert.Equal(GetAddress(4000), from);
        Assert.Equal<byte>([1, 2, 3], packet);
        Assert.False(TryTake(Delay, out _, out _));
    }

    [Fact]
    public void GivenMorePacketsThanFitAtOnce_WhenEachIsTakenInTime_ThenTheyComeInTheirOrder()
    {
        var number = new byte[sizeof(int)];
        for (var i = 0; i < MultiplayerDelayedPackets.Capacity + 10; i++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(number, i);
            _packets.Add(TimeSpan.Zero, GetAddress(4000), number);
            Assert.True(TryTake(Delay, out _, out var packet));
            Assert.Equal(i, BinaryPrimitives.ReadInt32LittleEndian(packet));
        }

        Assert.False(TryTake(Delay, out _, out _));
    }

    [Fact]
    public void WhenAsManyPacketsAsFitAreAdded_ThenItIsFullUntilOneIsTaken()
    {
        for (var i = 0; i < MultiplayerDelayedPackets.Capacity; i++)
        {
            Assert.False(_packets.IsFull);
            _packets.Add(TimeSpan.Zero, GetAddress(4000), [1]);
        }

        Assert.True(_packets.IsFull);
        Assert.True(TryTake(Delay, out _, out _));
        Assert.False(_packets.IsFull);
    }

    private static NetworkAddress GetAddress(ushort port)
    {
        Assert.True(NetworkAddress.TryParse("127.0.0.1"u8, port, out var address));
        return address;
    }

    private bool TryTake(
        TimeSpan now,
        out NetworkAddress from,
        out byte[] packet)
    {
        var destination = new byte[UdpSocket.MostPacketBytes];
        var isTaken = _packets.TryTake(now, destination, out from, out var packetBytes);
        packet = destination[..packetBytes];
        return isTaken;
    }
}
