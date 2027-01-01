// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal readonly ref struct CookedSound
{
    public const int HeaderSize = 2 * sizeof(int);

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
        if (!TryReadHeader(bytes, bytes.Length, out var channelCount, out _))
        {
            return false;
        }

        unsafe
        {
            sound = new CookedSound(channelCount, MemoryMarshal.Cast<byte, short>(bytes[HeaderSize..]));
        }

        return true;
    }

    public static bool TryReadHeader(
        ReadOnlySpan<byte> bytes,
        long sizeBytes,
        out int channelCount,
        out int sampleCount)
    {
        channelCount = 0;
        sampleCount = 0;
        if (bytes.Length < HeaderSize)
        {
            return false;
        }

        channelCount = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        sampleCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[sizeof(int)..]);
        return channelCount is >= 1 and <= AudioMixer.ChannelCount
            && sampleCount >= 1
            && sizeBytes - HeaderSize == (long)sampleCount * channelCount * sizeof(short);
    }
}
