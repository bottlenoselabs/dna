// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class TestSound
{
    public static byte[] Cook(int channelCount, ReadOnlySpan<short> samples)
    {
        var cooked = new byte[CookedSound.HeaderSize + (samples.Length * sizeof(short))];
        WriteHeader(cooked, channelCount, samples.Length / channelCount);
        for (var i = 0; i < samples.Length; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(cooked.AsSpan(CookedSound.HeaderSize + (i * sizeof(short))), samples[i]);
        }

        return cooked;
    }

    public static byte[] CreateHeader(int channelCount, int sampleCount)
    {
        var header = new byte[CookedSound.HeaderSize];
        WriteHeader(header, channelCount, sampleCount);
        return header;
    }

    public static short[] Repeat(short sample, int count)
    {
        var samples = new short[count];
        samples.AsSpan().Fill(sample);
        return samples;
    }

    private static void WriteHeader(
        Span<byte> destination,
        int channelCount,
        int sampleCount)
    {
        BinaryPrimitives.WriteInt32LittleEndian(destination, channelCount);
        BinaryPrimitives.WriteInt32LittleEndian(destination[sizeof(int)..], sampleCount);
    }
}
