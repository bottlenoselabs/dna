// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct UdpSocket
{
    private const ushort WinsockVersion = 0x0202;
    private const int WinsockInformationBytes = 512;
    private const nint InvalidSocket = -1;
    private const uint OverlappedFlag = 0x01;
    private const uint DoNotInheritFlag = 0x80;
    private const int DoNotWaitRequest = unchecked((int)0x8004667E);
    private const int SocketLevel = 0xFFFF;
    private const int ExclusivePortOption = ~4;
    private const int PacketIsBigger = 10040;
    private const int LastPacketExpired = 10052;
    private const int LastPacketWasRefused = 10054;

    [SupportedOSPlatform("windows")]
    private static bool TryCreateOnWindows(ref SocketAddress address, out nint value)
    {
        value = InvalidSocket;
        Span<byte> information = stackalloc byte[WinsockInformationBytes];
        fixed (byte* start = information)
        {
            unsafe
            {
                if (Winsock.Start(WinsockVersion, start) != 0)
                {
                    return false;
                }
            }
        }

        value = Winsock.CreateSocket(
            SocketAddress.FamilyIPv4,
            DatagramType,
            0,
            0,
            0,
            OverlappedFlag | DoNotInheritFlag);
        if (value == InvalidSocket)
        {
            _ = Winsock.Stop();
            return false;
        }

        var addressSize = SocketAddress.SizeBytes;
        var isOn = 1u;
        bool isBound;
        fixed (SocketAddress* start = &address)
        {
            unsafe
            {
                isBound = Winsock.ControlSocket(value, DoNotWaitRequest, &isOn) == 0
                    && Winsock.SetSocketOption(value, SocketLevel, ExclusivePortOption, (byte*)&isOn, sizeof(uint)) == 0
                    && Winsock.BindSocket(value, start, addressSize) == 0
                    && Winsock.GetSocketAddress(value, start, &addressSize) == 0;
            }
        }

        if (!isBound)
        {
            CloseOnWindows(value);
        }

        return isBound;
    }

    [SupportedOSPlatform("windows")]
    private static bool SendOnWindows(
        nint value,
        SocketAddress to,
        ReadOnlySpan<byte> packet)
    {
        fixed (byte* bytes = packet)
        {
            unsafe
            {
                var sentBytes = Winsock.SendTo(
                    value,
                    bytes,
                    packet.Length,
                    0,
                    &to,
                    SocketAddress.SizeBytes);
                return sentBytes == packet.Length;
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool TryReceiveOnWindows(
        nint value,
        Span<byte> destination,
        out SocketAddress from,
        out int packetBytes)
    {
        var address = default(SocketAddress);
        fixed (byte* bytes = destination)
        {
            do
            {
                var addressSize = SocketAddress.SizeBytes;
                unsafe
                {
                    packetBytes = Winsock.ReceiveFrom(
                        value,
                        bytes,
                        destination.Length,
                        0,
                        &address,
                        &addressSize);
                }
            }
            while (packetBytes < 0 && Winsock.GetLastError() is PacketIsBigger or LastPacketExpired or LastPacketWasRefused);
        }

        from = address;
        return packetBytes >= 0;
    }

    [SupportedOSPlatform("windows")]
    private static void CloseOnWindows(nint value)
    {
        _ = Winsock.CloseSocket(value);
        _ = Winsock.Stop();
    }
}
