// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static unsafe class NativeHashMap
{
    public const int DefaultCapacity = 8;

    public static NativeHashMap<TKey, TValue> Create<TKey, TValue>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged, IHashKey<TKey>
        where TValue : unmanaged
    {
        return new NativeHashMap<TKey, TValue>(Create<TKey, TValue, TKey>(allocator, capacity, callSite));
    }

    public static NativeHashMap<TKey, TValue, THashKey> Create<TKey, TValue, THashKey>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged
        where TValue : unmanaged
        where THashKey : unmanaged, IHashKey<TKey>
    {
        var slots = NativeHashMapFunctions.GetSlotCount(capacity, sizeof(NativeHashMapEntry<TKey, TValue>));
        if (capacity < 0 || slots == 0)
        {
            Checks.Fail("A NativeHashMap was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var header = allocator.Allocate(sizeof(NativeHashMapState), MemoryAllocator.DefaultAlignment, callSite);
        if (header.IsEmpty)
        {
            return default;
        }

        var data = allocator.Allocate(slots * sizeof(NativeHashMapEntry<TKey, TValue>), MemoryAllocator.DefaultAlignment, callSite);
        if (data.IsEmpty)
        {
            allocator.Free(header, callSite);
            return default;
        }

        var state = (NativeHashMapState*)header.Address;
        state->Header = header;
        state->Data = data;
        state->Count = 0;
        state->Capacity = slots;
        return new NativeHashMap<TKey, TValue, THashKey>(allocator, state);
    }
}
