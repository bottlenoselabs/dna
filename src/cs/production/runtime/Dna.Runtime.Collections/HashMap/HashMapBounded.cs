// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class HashMapBounded
{
    public static HashMapBounded<TKey, TValue, THashKey> Create<TKey, TValue, THashKey>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged
        where TValue : unmanaged
        where THashKey : unmanaged, IHashKey<TKey>
    {
        var slots = HashMapFunctions.GetSlotCount(capacity, sizeof(HashMapEntry<TKey, TValue>));
        if (capacity < 0 || slots == 0)
        {
            Checks.Fail("A HashMapBounded was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var state = HashMapFunctions.Create<TKey, TValue>(
            allocator,
            slots,
            capacity,
            callSite);
        return state == null ? default : new HashMapBounded<TKey, TValue, THashKey>(allocator, state);
    }
}
