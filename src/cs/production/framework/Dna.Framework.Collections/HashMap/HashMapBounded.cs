// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class HashMapBounded
{
    public static HashMapBounded<TKey, TValue> Create<TKey, TValue>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged, IHashKey<TKey>
        where TValue : unmanaged
    {
        var slotCount = GetSlotCount<TKey, TValue>(capacity, callSite);
        if (slotCount == 0)
        {
            return default;
        }

        var array = ArrayFunctions.Allocate<HashMapEntry<TKey, TValue>>(allocator, slotCount, callSite);
        return array == null ? default : new HashMapBounded<TKey, TValue>(allocator, array, capacity);
    }

    internal static int GetSlotCount<TKey, TValue>(int capacity, MemoryCallSite callSite)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        var slotCount = capacity < 0 ? 0 : HashMapFunctions.GetSlotCount(capacity, sizeof(HashMapEntry<TKey, TValue>));
        if (slotCount == 0)
        {
            Checks.Fail("A HashMapBounded was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
        }

        return slotCount;
    }
}
