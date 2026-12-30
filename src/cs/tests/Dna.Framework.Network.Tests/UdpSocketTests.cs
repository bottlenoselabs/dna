// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class UdpSocketTests : IDisposable
{
    private const uint ThisComputer = 0x7F000001;
    private const double MostSecondsToArrive = 10;

    private UdpSocket _sender = UdpSocket.Create(ThisComputer, 0).Value;
    private UdpSocket _receiver = UdpSocket.Create(ThisComputer, 0).Value;

    private NetworkAddress ReceiverAddress => new(ThisComputer, _receiver.Port);

    public void Dispose()
    {
        _sender.Destroy();
        _receiver.Destroy();
        FailedChecks.Release();
    }

    [Fact]
    public void WhenAPacketIsSent_ThenItArrivesWithItsSendersAddress()
    {
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes];

        var sent = _sender.Send(ReceiverAddress, "hello"u8);

        Assert.False(sent.IsError);
        var packetBytes = Receive(destination, out var from);
        Assert.True(destination[..packetBytes].SequenceEqual("hello"u8));
        Assert.True(from == new NetworkAddress(ThisComputer, _sender.Port));
    }

    [Fact]
    public void WhenAPacketIsAnswered_ThenTheAnswerArrives()
    {
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes];
        _ = _sender.Send(ReceiverAddress, "question"u8);
        _ = Receive(destination, out var from);

        var sent = _receiver.Send(from, "answer"u8);

        Assert.False(sent.IsError);
        var packetBytes = Receive(_sender, destination, out _);
        Assert.True(destination[..packetBytes].SequenceEqual("answer"u8));
    }

    [Fact]
    public void WhenTheBiggestAndAnEmptyPacketAreSent_ThenBothArriveWhole()
    {
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes];
        packet.Fill(7);

        var sentBiggest = _sender.Send(ReceiverAddress, packet);
        var sentEmpty = _sender.Send(ReceiverAddress, default);

        Assert.False(sentBiggest.IsError);
        Assert.False(sentEmpty.IsError);
        var packetBytes = Receive(destination, out _);
        Assert.True(destination[..packetBytes].SequenceEqual(packet));
        Assert.Equal(0, Receive(destination, out _));
    }

    [Fact]
    public void WhenAPacketThatIsTooBigIsSent_ThenItIsAnError()
    {
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes + 1];

        var sent = _sender.Send(ReceiverAddress, packet);

        Assert.Equal(ErrorCode.OutOfRange, sent.Error.Code);
    }

    [Fact]
    public void GivenAPortThatNobodyHasOpen_WhenAPacketIsSentToIt_ThenTheSenderStillReceives()
    {
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes];
        var closed = UdpSocket.Create(ThisComputer, 0).Value;
        var closedAddress = new NetworkAddress(ThisComputer, closed.Port);
        closed.Destroy();

        _ = _sender.Send(closedAddress, "nobody"u8);
        _ = _receiver.Send(new NetworkAddress(ThisComputer, _sender.Port), "somebody"u8);

        var packetBytes = Receive(_sender, destination, out _);
        Assert.True(destination[..packetBytes].SequenceEqual("somebody"u8));
    }

    [Fact]
    public void WhenNothingWasSent_ThenNothingIsReceived()
    {
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes];

        var isReceived = _receiver.TryReceive(destination, out var from, out var packetBytes);

        Assert.False(isReceived);
        Assert.True(from.IsNone);
        Assert.Equal(0, packetBytes);
    }

    [Fact]
    public void WhenAPacketIsReceivedIntoTooFewBytes_ThenACheckFails()
    {
        FailedChecks.Capture();
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes - 1];

        var isReceived = _receiver.TryReceive(destination, out _, out _);

        Assert.False(isReceived);
        Assert.Contains("into 1199 bytes", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPortThatIsOpen_WhenItIsOpenedAgain_ThenItIsAnError()
    {
        var second = UdpSocket.Create(ThisComputer, _receiver.Port);

        Assert.Equal(ErrorCode.NativeFunctionFailed, second.Error.Code);
    }

    [Fact]
    public void WhenASocketIsDestroyed_ThenItsPortCanBeOpenedAgain()
    {
        var port = _receiver.Port;

        _receiver.Destroy();

        Assert.False(_receiver.IsAlive);
        var second = UdpSocket.Create(ThisComputer, port);
        Assert.False(second.IsError);
        _receiver = second.Value;
    }

    [Fact]
    public void GivenADefaultSocket_WhenItIsUsed_ThenItIsNotAliveAndSendsNothing()
    {
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes];
        var socket = default(UdpSocket);

        var sent = socket.Send(ReceiverAddress, "hello"u8);
        var isReceived = socket.TryReceive(destination, out _, out _);
        socket.Destroy();

        Assert.False(socket.IsAlive);
        Assert.Equal(ErrorCode.Destroyed, sent.Error.Code);
        Assert.False(isReceived);
    }

    [Fact]
    public void WhenTheOperatingSystemRefusesAPacket_ThenItIsAnError()
    {
        var everyone = new NetworkAddress(uint.MaxValue, _receiver.Port);

        var sent = _sender.Send(everyone, "hello"u8);

        Assert.Equal(ErrorCode.NativeFunctionFailed, sent.Error.Code);
    }

    [Fact]
    public void WhenAPacketIsSentToNoAddress_ThenItIsAnError()
    {
        var sent = _sender.Send(default, "hello"u8);

        Assert.Equal(ErrorCode.OutOfRange, sent.Error.Code);
    }

    private static int Receive(
        in UdpSocket socket,
        Span<byte> destination,
        out NetworkAddress from)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            if (socket.TryReceive(destination, out from, out var packetBytes))
            {
                return packetBytes;
            }
        }

        Assert.Fail("The packet didn't arrive.");
        from = default;
        return 0;
    }

    private int Receive(Span<byte> destination, out NetworkAddress from)
    {
        return Receive(_receiver, destination, out from);
    }
}
