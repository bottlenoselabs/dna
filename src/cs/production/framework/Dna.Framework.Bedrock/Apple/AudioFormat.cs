// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct AudioFormat
{
    public double SamplesPerSecond;
    public uint Id;
    public uint Flags;
    public uint PacketBytes;
    public uint SamplesPerPacket;
    public uint SampleBytes;
    public uint ChannelCount;
    public uint BitsPerChannel;
    public uint Reserved;
}
