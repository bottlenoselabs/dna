// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static unsafe class NativeQueue
{
    public const int DefaultCapacity = 4;

    public static NativeQueue<T> Create<T>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (capacity < 1 || (long)capacity * sizeof(T) > int.MaxValue)
        {
            Checks.Fail("A NativeQueue was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var header = allocator.Allocate(sizeof(NativeQueueState), MemoryAllocator.DefaultAlignment, callSite);
        if (header.IsEmpty)
        {
            return default;
        }

        var data = allocator.Allocate(capacity * sizeof(T), MemoryAllocator.DefaultAlignment, callSite);
        if (data.IsEmpty)
        {
            allocator.Free(header, callSite);
            return default;
        }

        var state = (NativeQueueState*)header.Address;
        state->Header = header;
        state->Data = data;
        state->Head = 0;
        state->Count = 0;
        state->Capacity = capacity;
        return new NativeQueue<T>(allocator, state);
    }
}
