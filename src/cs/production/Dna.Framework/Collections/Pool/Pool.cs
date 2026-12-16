// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Pool
{
    public static Pool<T> Create<T>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        unsafe
        {
            if (capacity < 1 || HandleTable<T>.GetSize((uint)capacity) > int.MaxValue)
            {
                Checks.Fail("A Pool was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
                return default;
            }

            var header = allocator.Allocate(sizeof(PoolState<T>), MemoryAllocator.DefaultAlignment, callSite);
            if (header.IsEmpty)
            {
                return default;
            }

            var data = allocator.Allocate((int)HandleTable<T>.GetSize((uint)capacity), MemoryAllocator.DefaultAlignment, callSite);
            if (data.IsEmpty)
            {
                allocator.Free(header, callSite);
                return default;
            }

            var state = (PoolState<T>*)header.Address;
            state->Header = header;
            state->Data = data;
            state->Items.Initialize(data.Address, (uint)capacity);
            state->Count = 0;
            state->Capacity = capacity;
            return new Pool<T>(allocator, state);
        }
    }
}
