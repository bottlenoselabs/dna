// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class HashMapDynamic
{
    public const int DefaultCapacity = 8;

    public static HashMapDynamic<TKey, TValue> Create<TKey, TValue>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged, IHashKey<TKey>
        where TValue : unmanaged
    {
        return new HashMapDynamic<TKey, TValue>(Create<TKey, TValue, TKey>(allocator, capacity, callSite));
    }

    public static HashMapDynamic<TKey, TValue, THashKey> Create<TKey, TValue, THashKey>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged
        where TValue : unmanaged
        where THashKey : unmanaged, IHashKey<TKey>
    {
        var slots = HashMapFunctions.GetSlotCount(capacity, sizeof(HashMapEntry<TKey, TValue>));
        if (capacity < 0 || slots == 0)
        {
            Checks.Fail("A HashMapDynamic was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var header = allocator.Allocate(sizeof(HashMapState), MemoryAllocator.DefaultAlignment, callSite);
        if (header.IsEmpty)
        {
            return default;
        }

        var data = allocator.Allocate(slots * sizeof(HashMapEntry<TKey, TValue>), MemoryAllocator.DefaultAlignment, callSite);
        if (data.IsEmpty)
        {
            allocator.Free(header, callSite);
            return default;
        }

        ref var state = ref header.GetRef<HashMapState>(0);
        state.Header = header;
        state.Data = data;
        state.Count = 0;
        state.Capacity = slots;
        return new HashMapDynamic<TKey, TValue, THashKey>(allocator, (HashMapState*)header.Address);
    }
}
