// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[StructLayout(LayoutKind.Sequential, Pack = 2)]
internal struct WindowsAudioFormat
{
    public ushort Id;
    public ushort ChannelCount;
    public uint SamplesPerSecond;
    public uint BytesPerSecond;
    public ushort SampleBytes;
    public ushort BitsPerChannel;
    public ushort ExtraBytes;
}
