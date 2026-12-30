// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class ObjectPoolBounded
{
    public static ObjectPoolBounded<T> Create<T>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (capacity < 1 || IdTable<T>.GetSize((uint)capacity) > int.MaxValue)
        {
            Checks.Fail("An ObjectPoolBounded was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var header = allocator.Allocate(sizeof(ObjectPoolState<T>), MemoryAllocator.DefaultAlignment, callSite);
        if (header.IsEmpty)
        {
            return default;
        }

        var data = allocator.Allocate((int)IdTable<T>.GetSize((uint)capacity), MemoryAllocator.DefaultAlignment, callSite);
        if (data.IsEmpty)
        {
            allocator.Free(header, callSite);
            return default;
        }

        ref var state = ref header.GetRef<ObjectPoolState<T>>(0);
        state.Header = header;
        state.Data = data;
        state.Generation = MemoryStackFunctions.GetNextBlockGeneration();
        state.Items.Initialize(data.Address, (uint)capacity);
        state.Count = 0;
        state.Capacity = capacity;
        return new ObjectPoolBounded<T>(allocator, (ObjectPoolState<T>*)header.Address);
    }
}
