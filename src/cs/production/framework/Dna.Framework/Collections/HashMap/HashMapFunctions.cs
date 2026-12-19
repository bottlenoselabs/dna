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
        return slots * entrySize > int.MaxValue ? 0 : (int)slots;
    }

    public static int GetCapacity(int slotCount)
    {
        return slotCount * 3 / 4;
    }

    public static HashMapState* Create<TKey, TValue>(
        MemoryAllocator allocator,
        int slotCount,
        int capacity,
        MemoryCallSite callSite)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        var header = allocator.Allocate(sizeof(HashMapState), MemoryAllocator.DefaultAlignment, callSite);
        if (header.IsEmpty)
        {
            return null;
        }

        var data = allocator.Allocate(slotCount * sizeof(HashMapEntry<TKey, TValue>), MemoryAllocator.DefaultAlignment, callSite);
        if (data.IsEmpty)
        {
            allocator.Free(header, callSite);
            return null;
        }

        ref var state = ref header.GetRef<HashMapState>(0);
        state.Header = header;
        state.Data = data;
        state.Count = 0;
        state.Capacity = capacity;
        state.SlotCount = slotCount;
        return (HashMapState*)header.Address;
    }

    public static void Destroy(MemoryAllocator allocator, ref HashMapState state)
    {
        var header = state.Header;
        allocator.Free(state.Data);
        allocator.Free(header);
    }

    public static ref HashMapEntry<TKey, TValue> GetEntry<TKey, TValue>(ref HashMapState state, int slot)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        return ref state.Data.GetRef<HashMapEntry<TKey, TValue>>(slot);
    }

    public static Span<HashMapEntry<TKey, TValue>> GetEntries<TKey, TValue>(ref HashMapState state)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        return state.Data.AsSpan<HashMapEntry<TKey, TValue>>()[..state.SlotCount];
    }

    public static bool Find<TKey, TValue, THashKey>(
        ref HashMapState state,
        in TKey key,
        uint hash,
        out int slot)
        where TKey : unmanaged
        where TValue : unmanaged
        where THashKey : unmanaged, IHashKey<TKey>
    {
        var mask = state.SlotCount - 1;
        slot = (int)(hash & (uint)mask);
        while (true)
        {
            ref var entry = ref GetEntry<TKey, TValue>(ref state, slot);
            if (!entry.IsFull)
            {
                return false;
            }

            if (entry.Hash == hash && THashKey.AreEqual(entry.Key, key))
            {
                return true;
            }

            slot = (slot + 1) & mask;
        }
    }

    public static void Insert<TKey, TValue>(
        ref HashMapState state,
        int slot,
        in TKey key,
        in TValue value,
        uint hash)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        ref var entry = ref GetEntry<TKey, TValue>(ref state, slot);
        entry.Key = key;
        entry.Value = value;
        entry.Hash = hash;
        entry.IsFull = true;
        state.Count++;
    }

    public static void RemoveAt<TKey, TValue>(ref HashMapState state, int slot)
        where TKey : unmanaged
        where TValue : unmanaged
    {
        var mask = state.SlotCount - 1;
        var next = slot;
        while (true)
        {
            next = (next + 1) & mask;
            ref var entry = ref GetEntry<TKey, TValue>(ref state, next);
            if (!entry.IsFull)
            {
                break;
            }

            var home = (int)(entry.Hash & (uint)mask);
            var isBetween = slot <= next ? slot < home && home <= next : slot < home || home <= next;
            if (!isBetween)
            {
                GetEntry<TKey, TValue>(ref state, slot) = entry;
                slot = next;
            }
        }

        GetEntry<TKey, TValue>(ref state, slot) = default;
        state.Count--;
    }

    public static void Clear(ref HashMapState state)
    {
        state.Data.Bytes.Clear();
        state.Count = 0;
    }

    public static uint Mix(ulong hash)
    {
        hash ^= hash >> 33;
        hash *= 0xFF51AFD7ED558CCD;
        hash ^= hash >> 33;
        hash *= 0xC4CEB9FE1A85EC53;
        hash ^= hash >> 33;
        return (uint)hash;
    }
}
