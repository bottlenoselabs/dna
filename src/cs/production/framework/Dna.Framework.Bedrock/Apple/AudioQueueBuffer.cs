// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct AudioQueueBuffer
{
    public uint CapacityBytes;
    public byte* Data;
    public uint DataBytes;
    public nint UserData;
    public uint PacketCapacity;
    public nint Packets;
    public uint PacketCount;
}
