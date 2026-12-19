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

        var state = HashMapFunctions.Create<TKey, TValue>(
            allocator,
            slots,
            HashMapFunctions.GetCapacity(slots),
            callSite);
        return state == null ? default : new HashMapDynamic<TKey, TValue, THashKey>(allocator, state);
    }
}
