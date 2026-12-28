// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal readonly ref struct CookedSound
{
    private const int HeaderSize = 2 * sizeof(int);

    private CookedSound(int channelCount, ReadOnlySpan<short> samples)
    {
        ChannelCount = channelCount;
        Samples = samples;
    }

    public int ChannelCount { get; }

    public ReadOnlySpan<short> Samples { get; }

    public static bool TryRead(ReadOnlySpan<byte> bytes, out CookedSound sound)
    {
        sound = default;
        if (bytes.Length < HeaderSize)
        {
            return false;
        }

        var channelCount = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var sampleCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[sizeof(int)..]);
        var samples = bytes[HeaderSize..];
        if (channelCount is < 1 or > AudioMixer.ChannelCount || sampleCount < 1 || samples.Length != (long)sampleCount * channelCount * sizeof(short))
        {
            return false;
        }

        unsafe
        {
            sound = new CookedSound(channelCount, MemoryMarshal.Cast<byte, short>(samples));
        }

        return true;
    }
}
