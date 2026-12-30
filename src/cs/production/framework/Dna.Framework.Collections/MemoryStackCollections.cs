// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class MemoryStackCollections
{
    public static ArrayBounded<T> CreateArrayBounded<T>(
        this MemoryStack stack,
        int capacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (!ArrayBounded.CheckCapacity<T>(capacity, callSite))
        {
            return default;
        }

        var array = stack.AddArray(sizeof(T), capacity, callSite);
        return array == null ? default : new ArrayBounded<T>(default, array, capacity);
    }

    public static StringBounded CreateStringBounded(
        this MemoryStack stack,
        int capacity,
        MemoryCallSite callSite = default)
    {
        if (!StringBounded.CheckCapacity(capacity, callSite))
        {
            return default;
        }

        var bytes = stack.CreateArrayBounded<byte>(capacity, callSite);
        return bytes.IsAlive ? new StringBounded(bytes) : default;
    }

    public static StringBuilder CreateStringBuilder(this MemoryStack stack, MemoryCallSite callSite = default)
    {
        var bytes = stack.AddArray(sizeof(byte), 0, callSite);
        return bytes == null ? default : new StringBuilder(bytes);
    }

    public static HashMapBounded<TKey, TValue> CreateHashMapBounded<TKey, TValue>(
        this MemoryStack stack,
        int capacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged, IHashKey<TKey>
        where TValue : unmanaged
    {
        var slotCount = HashMapBounded.GetSlotCount<TKey, TValue>(capacity, callSite);
        if (slotCount == 0)
        {
            return default;
        }

        var array = stack.AddArray(sizeof(HashMapEntry<TKey, TValue>), slotCount, callSite);
        if (array == null)
        {
            return default;
        }

        HashMapFunctions.Clear<TKey, TValue>(array);
        return new HashMapBounded<TKey, TValue>(default, array, capacity);
    }

    public static ArrayFrozen<T> CreateArrayFrozen<T>(
        this MemoryStack stack,
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (!ArrayFrozen.CheckCount<T>(count, callSite))
        {
            return default;
        }

        var array = stack.AddArray(sizeof(T), count, callSite);
        if (array == null)
        {
            return default;
        }

        var items = new ArrayFrozen<T>(default, array, count);
        items.AsSpan().Clear();
        return items;
    }
}
