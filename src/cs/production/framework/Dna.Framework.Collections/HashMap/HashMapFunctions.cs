// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class HashMapFunctions
{
    public const int MinimumSlotCount = 8;

    public static int GetSlotCount(
        int capacity,
        int entrySize)
    {
        var needed = Math.Max(((long)capacity * 4 + 2) / 3, MinimumSlotCount);
        var slots = (long)BitOperations.RoundUpToPowerOf2((ulong)needed);
        return slots * entrySize > int.MaxValue - MemoryStackArray.SizeBytes ? 0 : (int)slots;
    }

    public static ref HashMapEntry<TKey, TValue> GetEntry<TKey, TValue>(MemoryStackArray* array, int slot)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        unsafe
        {
            return ref ((HashMapEntry<TKey, TValue>*)(array + 1))[slot];
        }
    }

    public static Span<HashMapEntry<TKey, TValue>> GetEntries<TKey, TValue>(MemoryStackArray* array)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        unsafe
        {
            return new Span<HashMapEntry<TKey, TValue>>(array + 1, array->Capacity);
        }
    }

    public static bool Find<TKey, TValue>(
        MemoryStackArray* array,
        in TKey key,
        uint hash,
        out int slot)
        where TKey : unmanaged, IHashKey<TKey>
        where TValue : unmanaged
    {
        var mask = GetSlotCount(array) - 1;
        slot = (int)(hash & (uint)mask);
        while (true)
        {
            ref var entry = ref GetEntry<TKey, TValue>(array, slot);
            if (!entry.IsFull)
            {
                return false;
            }

            if (entry.Hash == hash && TKey.AreEqual(entry.Key, key))
            {
                return true;
            }

            slot = (slot + 1) & mask;
        }
    }

    public static void Insert<TKey, TValue>(
        MemoryStackArray* array,
        int slot,
        in TKey key,
        in TValue value,
        uint hash)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        ref var entry = ref GetEntry<TKey, TValue>(array, slot);
        entry.Key = key;
        entry.Value = value;
        entry.Hash = hash;
        entry.IsFull = true;
        SetCount(array, GetCount(array) + 1);
    }

    public static void RemoveAt<TKey, TValue>(MemoryStackArray* array, int slot)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        var mask = GetSlotCount(array) - 1;
        var next = slot;
        while (true)
        {
            next = (next + 1) & mask;
            ref var entry = ref GetEntry<TKey, TValue>(array, next);
            if (!entry.IsFull)
            {
                break;
            }

            var home = (int)(entry.Hash & (uint)mask);
            var isBetween = slot <= next ? slot < home && home <= next : slot < home || home <= next;
            if (!isBetween)
            {
                GetEntry<TKey, TValue>(array, slot) = entry;
                slot = next;
            }
        }

        GetEntry<TKey, TValue>(array, slot) = default;
        SetCount(array, GetCount(array) - 1);
    }

    public static void Clear<TKey, TValue>(MemoryStackArray* array)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        GetEntries<TKey, TValue>(array).Clear();
        SetCount(array, 0);
    }

    public static bool RemoveFromStack(MemoryStackArray* array)
    {
        if (!MemoryStackFunctions.IsOnTop(array))
        {
            return false;
        }

        SetCount(array, GetSlotCount(array));
        return MemoryStackFunctions.RemoveArray(array);
    }

    public static int GetCount(MemoryStackArray* array)
    {
        unsafe
        {
            return array->Count;
        }
    }

    private static int GetSlotCount(MemoryStackArray* array)
    {
        unsafe
        {
            return array->Capacity;
        }
    }

    private static void SetCount(MemoryStackArray* array, int count)
    {
        unsafe
        {
            array->Count = count;
        }
    }
}
