// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryPoolFunctions
{
    public static bool Initialize(
        ref MemoryAllocatorState state,
        int blockSize,
        int blockCount,
        int alignment)
    {
        unsafe
        {
            var stride = MemoryAllocatorFunctions.AlignUp((nuint)Math.Max(blockSize, sizeof(nint)), (nuint)alignment);
            var capacity = stride * (nuint)blockCount;
            var start = MemoryAllocatorFunctions.AllocateFrom(state.Source, capacity, (nuint)alignment, 0);
            if (start == null)
            {
                return false;
            }

            state.Start = start;
            state.Capacity = capacity;
            state.CapacityBytes = (long)capacity;
            state.BlockSize = (int)stride;
            state.Alignment = alignment;
            for (var i = blockCount - 1; i >= 0; i--)
            {
                var block = start + ((nuint)i * stride);
                *(byte**)block = state.FreeList;
                state.FreeList = block;
            }

            return true;
        }
    }

    public static byte* Allocate(ref MemoryAllocatorState state)
    {
        unsafe
        {
            state.Lock.Enter();
            var block = state.FreeList;
            if (block != null)
            {
                state.FreeList = *(byte**)block;
            }

            state.Lock.Exit();
            if (block != null)
            {
                MemoryAllocatorFunctions.AddAllocated(ref state, state.BlockSize);
            }

            return block;
        }
    }

    public static void Free(ref MemoryAllocatorState state, byte* block)
    {
        unsafe
        {
            if (Checks.IsEnabled)
            {
                NativeMemory.Fill(block, (nuint)state.BlockSize, MemoryAllocatorFunctions.FreedPattern);
            }

            state.Lock.Enter();
            *(byte**)block = state.FreeList;
            state.FreeList = block;
            state.Lock.Exit();
            MemoryAllocatorFunctions.AddFreed(ref state, state.BlockSize);
        }
    }

    public static bool Contains(ref MemoryAllocatorState state, byte* block)
    {
        return block >= state.Start && block < state.Start + state.Capacity && (nuint)(block - state.Start) % (nuint)state.BlockSize == 0;
    }
}
