// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    private static void BeginFrameAllocations(ref ProfilerState state)
    {
        ref var allocations = ref MemoryThreadFunctions.FindAllocations();
        if (Unsafe.IsNullRef(ref allocations))
        {
            state.ThreadAllocations = 0;
            return;
        }

        unsafe
        {
            state.ThreadAllocations = (nint)Unsafe.AsPointer(ref allocations);
        }
        state.FrameStartAllocations = allocations;
    }

    private static void EndFrameAllocations(ref ProfilerState state, ref ProfilerNode frame)
    {
        if (state.ThreadAllocations == 0)
        {
            return;
        }

        ref var allocations = ref state.GetThreadAllocations();
        frame.AllocationCount += allocations.Count - state.FrameStartAllocations.Count;
        frame.AllocatedBytes += allocations.Bytes - state.FrameStartAllocations.Bytes;
    }
}
