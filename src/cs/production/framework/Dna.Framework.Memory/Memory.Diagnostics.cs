// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Memory
{
    public static int AllocatorCount
    {
        get
        {
            var count = 0;
            for (var id = 1u; id <= MemoryRegistryFunctions.GetHighestAllocatorId(); id++)
            {
                count += MemoryRegistryFunctions.TryGetAllocatorHandle(id, out _) ? 1 : 0;
            }

            return count;
        }
    }

    public static int GetStatistics(Span<MemoryAllocatorStatistics> destination)
    {
        var count = 0;
        for (var id = 1u; id <= MemoryRegistryFunctions.GetHighestAllocatorId() && count < destination.Length; id++)
        {
            if (MemoryRegistryFunctions.TryGetAllocatorHandle(id, out _))
            {
                GetStatistics(id, out destination[count++]);
            }
        }

        return count;
    }

    private static void GetStatistics(uint id, out MemoryAllocatorStatistics statistics)
    {
        ref var state = ref MemoryRegistryFunctions.GetAllocator(id);
        statistics = new MemoryAllocatorStatistics(
            id,
            in state.Name,
            in MemoryRegistryFunctions.GetBudget(state.Budget).Name,
            Volatile.Read(ref state.AllocatedBytes),
            Volatile.Read(ref state.PeakBytes),
            Volatile.Read(ref state.CapacityBytes),
            Volatile.Read(ref state.AllocationCount),
            Volatile.Read(ref state.FreeCount),
            Volatile.Read(ref state.LiveCount));
    }
}
