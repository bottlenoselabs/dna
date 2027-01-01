// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerSocketTests : IDisposable
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(100);

    private readonly UdpSocket _sender;
    private MultiplayerSocket _socket;

    public MultiplayerSocketTests()
    {
        LogMessages.Capture();
        _sender = UdpSocket.Create(0).Value;
        Assert.False(Multiplayer.ChooseMatch(new MultiplayerMatchOptions { NetworkDelay = Delay }).IsError);
        Assert.False(MultiplayerSocket.Create(0, out _socket).IsError);
    }

    public void Dispose()
    {
        _socket.Destroy();
        _sender.Destroy();
        _ = Multiplayer.ChooseMatch(default);
        LogMessages.Release();
    }

    [Fact]
    public void GivenMoreDelayedPacketsThanFit_WhenTheyAreReceived_ThenTheFirstOnesAreKept()
    {
        const int packetsAtOnce = 100;
        var packetCount = 0;
        while (packetCount < MultiplayerDelayedPackets.Capacity + packetsAtOnce)
        {
            for (var i = 0; i < packetsAtOnce; i++)
            {
                Send(packetCount);
                packetCount++;
            }

            Assert.False(TryReceive(out _));
        }

        _socket.Now = Delay;

        Assert.True(TryReceive(out var first));
        Assert.Equal(0, first);
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("which is the most", StringComparison.Ordinal));
    }

    private void Send(int number)
    {
        Assert.True(NetworkAddress.TryParse("127.0.0.1"u8, _socket.Port, out var address));
        var packet = new byte[sizeof(uint) + sizeof(int)];
        BinaryPrimitives.WriteUInt32LittleEndian(packet, MultiplayerPacket.Format);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(sizeof(uint)), number);
        Assert.False(_sender.Send(address, packet).IsError);
    }

    private bool TryReceive(out int number)
    {
        var packet = new byte[UdpSocket.MostPacketBytes];
        var isReceived = _socket.TryReceive(packet, out _, out _);
        number = BinaryPrimitives.ReadInt32LittleEndian(packet.AsSpan(sizeof(uint)));
        return isReceived;
    }
}
