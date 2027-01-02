// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryAllocatorLinearGpu
{
    private const long Megabyte = 1024 * 1024;
    private const int ArrayAlignment = 256;

    private readonly Handle<GpuCommandPoolState> _commandPoolHandle;

    internal MemoryAllocatorLinearGpu(Handle<GpuCommandPoolState> commandPoolHandle)
    {
        _commandPoolHandle = commandPoolHandle;
    }

    public static long DefaultBytes => (TargetPlatform.IsBrowser ? 2 : 4) * Megabyte;

    internal long RecordingId => new GpuCommands(_commandPoolHandle).State.RecordingId;

    public GpuArray<T> CreateArray<T>(int count)
        where T : unmanaged
    {
        if (count < 0)
        {
            Checks.Fail("An array in a frame's GPU memory can't have {0} items."u8, count);
            return default;
        }

        ref var state = ref new GpuCommands(_commandPoolHandle).State;
        var sizeBytes = (long)count * sizeof(T);
        var start = (long)MemoryAllocatorFunctions.AlignUp((nuint)state.FrameMemoryUsedBytes, ArrayAlignment);
        if (state.FrameMemoryBytes == 0 || start + sizeBytes > state.FrameMemoryBytes)
        {
            Gpu.LogFrameMemoryFull(state, sizeBytes);
            return default;
        }

        state.FrameMemoryUsedBytes = start + sizeBytes;
        return new GpuArray<T>(state.FrameMemory.GetSpan<T>(start, count), state.FrameMemory.GpuAddressAt(start));
    }

    public GpuArray<T> CreateArguments<T>(in T arguments)
        where T : unmanaged
    {
        var array = CreateArray<T>(1);
        if (array.IsAlive)
        {
            array.AsSpan()[0] = arguments;
        }

        return array;
    }
}
