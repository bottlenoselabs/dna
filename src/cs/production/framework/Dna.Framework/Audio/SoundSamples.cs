// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal struct SoundSamples
{
    public ArrayFrozen<short> Samples;
    public MemoryBlock Block;
    public SoundSamples* NextRetired;
    public int ChannelCount;
    public int UseCount;

    public static SoundSamples* Create(ReadOnlySpan<short> samples, int channelCount)
    {
        var block = Memory.Allocator.Allocate<SoundSamples>(1);
        if (block.IsEmpty)
        {
            return null;
        }

        var copy = ArrayFrozen.Create<short>(Memory.Allocator, samples.Length);
        if (!copy.IsAlive || copy.IsEmpty)
        {
            Memory.Allocator.Free(block);
            return null;
        }

        samples.CopyTo(copy.AsSpan());
        block.GetRef<SoundSamples>(0) = new SoundSamples
        {
            Samples = copy,
            Block = block,
            ChannelCount = channelCount
        };
        unsafe
        {
            return (SoundSamples*)block.Address;
        }
    }

    public static void Release(SoundSamples* samples)
    {
        unsafe
        {
            _ = Interlocked.Decrement(ref samples->UseCount);
        }
    }

    public static void Destroy(SoundSamples* samples)
    {
        unsafe
        {
            var block = samples->Block;
            samples->Samples.Destroy();
            Memory.Allocator.Free(block);
        }
    }
}
