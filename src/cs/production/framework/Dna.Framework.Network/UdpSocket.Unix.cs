// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct UdpSocket
{
    private const int DoNotWaitFlagOnLinux = 0x40;
    private const int DoNotWaitFlagOnMacOS = 0x80;
    private const nuint CloseOnExecRequestOnLinux = 0x5451;
    private const nuint CloseOnExecRequestOnMacOS = 0x20006601;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static int DoNotWaitFlag => TargetPlatform.IsMacOS ? DoNotWaitFlagOnMacOS : DoNotWaitFlagOnLinux;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool TryCreateOnUnix(ref SocketAddress address, out nint value)
    {
        var descriptor = Unix.CreateSocket(SocketAddress.FamilyIPv4, DatagramType, 0);
        value = descriptor;
        if (descriptor < 0)
        {
            return false;
        }

        _ = Unix.ControlDescriptor(descriptor, TargetPlatform.IsMacOS ? CloseOnExecRequestOnMacOS : CloseOnExecRequestOnLinux);
        var addressSize = (uint)SocketAddress.SizeBytes;
        bool isBound;
        fixed (SocketAddress* start = &address)
        {
            unsafe
            {
                isBound = Unix.BindSocket(descriptor, start, addressSize) == 0 && Unix.GetSocketAddress(descriptor, start, &addressSize) == 0;
            }
        }

        if (!isBound)
        {
            _ = Unix.CloseDescriptor(descriptor);
        }

        return isBound;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool SendOnUnix(
        nint value,
        SocketAddress to,
        ReadOnlySpan<byte> packet)
    {
        fixed (byte* bytes = packet)
        {
            unsafe
            {
                var sentBytes = Unix.SendTo(
                    (int)value,
                    bytes,
                    (nuint)packet.Length,
                    DoNotWaitFlag,
                    &to,
                    SocketAddress.SizeBytes);
                return sentBytes == packet.Length;
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool TryReceiveOnUnix(
        nint value,
        Span<byte> destination,
        out SocketAddress from,
        out int packetBytes)
    {
        var address = default(SocketAddress);
        var addressSize = (uint)SocketAddress.SizeBytes;
        fixed (byte* bytes = destination)
        {
            unsafe
            {
                packetBytes = (int)Unix.ReceiveFrom(
                    (int)value,
                    bytes,
                    (nuint)destination.Length,
                    DoNotWaitFlag,
                    &address,
                    &addressSize);
            }
        }

        from = address;
        return packetBytes >= 0;
    }
}
