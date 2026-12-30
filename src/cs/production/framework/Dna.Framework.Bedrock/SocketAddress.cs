// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal struct SocketAddress
{
    public const int FamilyIPv4 = 2;
    public const int SizeBytes = 16;

    public ushort Family;
    public ushort PortBigEndian;
    public uint IpBigEndian;
    public ulong Unused;

    public readonly uint Ip => BinaryPrimitives.ReverseEndianness(IpBigEndian);

    public readonly ushort Port => BinaryPrimitives.ReverseEndianness(PortBigEndian);

    public static SocketAddress Create(uint ip, ushort port)
    {
        var sizeOnMacOS = TargetPlatform.IsMacOS ? SizeBytes : 0;
        var familyShift = TargetPlatform.IsMacOS ? 8 : 0;
        return new SocketAddress
        {
            Family = (ushort)((FamilyIPv4 << familyShift) | sizeOnMacOS),
            PortBigEndian = BinaryPrimitives.ReverseEndianness(port),
            IpBigEndian = BinaryPrimitives.ReverseEndianness(ip)
        };
    }
}
