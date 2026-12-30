// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using JetBrains.Annotations;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public partial struct UdpSocket
{
    public const int MostPacketBytes = 1200;

    private const uint AnyIp = 0;
    private const int DatagramType = 2;

    private nint _value;

    private UdpSocket(nint value, ushort port)
    {
        _value = value;
        IsAlive = true;
        Port = port;
    }

    public bool IsAlive { get; private set; }

    public ushort Port { get; private set; }

    public static Result<UdpSocket> Create(ushort port)
    {
        return Create(AnyIp, port);
    }

    internal static Result<UdpSocket> Create(uint ip, ushort port)
    {
        var address = SocketAddress.Create(ip, port);
        nint value;
        bool isCreated;
        if (TargetPlatform.IsWindows)
        {
            isCreated = TryCreateOnWindows(ref address, out value);
        }
        else if (TargetPlatform.IsUnix)
        {
            isCreated = TryCreateOnUnix(ref address, out value);
        }
        else
        {
            return new Error(ErrorCode.NotSupported, "This platform has no UDP sockets."u8);
        }

        if (!isCreated)
        {
            return Error.Create(ErrorCode.NativeFunctionFailed, "UDP port {0} couldn't be opened. Another program may be using it."u8, port);
        }

        return new UdpSocket(value, address.Port);
    }

    public readonly Result Send(NetworkAddress to, ReadOnlySpan<byte> packet)
    {
        if (!IsAlive)
        {
            return new Error(ErrorCode.Destroyed, "A packet was sent from a UDP socket that isn't open."u8);
        }

        if (packet.Length > MostPacketBytes)
        {
            return Error.Create(ErrorCode.OutOfRange, "A packet of {0} bytes is bigger than the {1} that can be sent at once."u8, packet.Length, MostPacketBytes);
        }

        if (to.IsNone)
        {
            return new Error(ErrorCode.OutOfRange, "A packet was sent to an address that is none."u8);
        }

        var address = SocketAddress.Create(to.Ip, to.Port);
        var isSent = false;
        if (TargetPlatform.IsWindows)
        {
            isSent = SendOnWindows(_value, address, packet);
        }
        else if (TargetPlatform.IsUnix)
        {
            isSent = SendOnUnix(_value, address, packet);
        }

        return isSent ? Result.Success : Error.Create(ErrorCode.NativeFunctionFailed, "A packet couldn't be sent to {0}."u8, to);
    }

    public readonly bool TryReceive(
        Span<byte> destination,
        out NetworkAddress from,
        out int packetBytes)
    {
        from = default;
        packetBytes = 0;
        if (!IsAlive)
        {
            return false;
        }

        if (destination.Length < MostPacketBytes)
        {
            Checks.Fail("A packet was received into {0} bytes, but it can have {1}."u8, destination.Length, MostPacketBytes);
            return false;
        }

        Span<byte> received = stackalloc byte[MostPacketBytes + 1];
        while (TryReceiveNext(received, out var address, out var receivedBytes))
        {
            var sender = new NetworkAddress(address.Ip, address.Port);
            if (receivedBytes <= MostPacketBytes && !sender.IsNone)
            {
                received[..receivedBytes].CopyTo(destination);
                from = sender;
                packetBytes = receivedBytes;
                return true;
            }
        }

        return false;
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        if (TargetPlatform.IsWindows)
        {
            CloseOnWindows(_value);
        }
        else if (TargetPlatform.IsUnix)
        {
            _ = Unix.CloseDescriptor((int)_value);
        }

        this = default;
    }

    private readonly bool TryReceiveNext(
        Span<byte> destination,
        out SocketAddress from,
        out int packetBytes)
    {
        if (TargetPlatform.IsWindows)
        {
            return TryReceiveOnWindows(
                _value,
                destination,
                out from,
                out packetBytes);
        }

        if (TargetPlatform.IsUnix)
        {
            return TryReceiveOnUnix(
                _value,
                destination,
                out from,
                out packetBytes);
        }

        from = default;
        packetBytes = 0;
        return false;
    }
}
