// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct HashMapDynamic<TKey, TValue, THashKey>
    where TKey : unmanaged
    where TValue : unmanaged
    where THashKey : unmanaged, IHashKey<TKey>
{
    private readonly MemoryAllocator _allocator;
    private readonly HashMapState* _state;

    internal HashMapDynamic(MemoryAllocator allocator, HashMapState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref HashMapState State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A HashMapDynamic or HashSetDynamic was used before it was made, or after making it failed."u8);
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }


    [EndsRef]
    public bool Set(
        in TKey key,
        in TValue value)
    {
        ref var state = ref State;
        var addedKey = key;
        var addedValue = value;
        var hash = Hashing.Mix(THashKey.GetHash(addedKey));
        if (HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            addedKey,
            hash,
            out var slot))
        {
            HashMapFunctions.GetEntry<TKey, TValue>(ref state, slot).Value = addedValue;
            return true;
        }

        if (!Reserve(state.Count + 1))
        {
            return false;
        }

        InsertNew(
            ref state,
            addedKey,
            addedValue,
            hash);
        return true;
    }

    [EndsRef]
    public bool Add(
        in TKey key,
        in TValue value)
    {
        ref var state = ref State;
        var addedKey = key;
        var addedValue = value;
        var hash = Hashing.Mix(THashKey.GetHash(addedKey));
        var isFound = HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            addedKey,
            hash,
            out _);
        if (isFound || !Reserve(state.Count + 1))
        {
            return false;
        }

        InsertNew(
            ref state,
            addedKey,
            addedValue,
            hash);
        return true;
    }

    public bool TryGetValue(
        in TKey key,
        out TValue value)
    {
        ref var state = ref State;
        if (HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            key,
            Hashing.Mix(THashKey.GetHash(key)),
            out var slot))
        {
            value = HashMapFunctions.GetEntry<TKey, TValue>(ref state, slot).Value;
            return true;
        }

        value = default;
        return false;
    }

    public ref TValue GetValueRefOrNullRef(in TKey key)
    {
        ref var state = ref State;
        if (HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            key,
            Hashing.Mix(THashKey.GetHash(key)),
            out var slot))
        {
            return ref HashMapFunctions.GetEntry<TKey, TValue>(ref state, slot).Value;
        }

        return ref Unsafe.NullRef<TValue>();
    }

    public bool ContainsKey(in TKey key)
    {
        return HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref State,
            key,
            Hashing.Mix(THashKey.GetHash(key)),
            out _);
    }

    [EndsRef]
    public bool Remove(in TKey key)
    {
        ref var state = ref State;
        if (!HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            key,
            Hashing.Mix(THashKey.GetHash(key)),
            out var slot))
        {
            return false;
        }

        HashMapFunctions.RemoveAt<TKey, TValue>(ref state, slot);
        return true;
    }

    [EndsRef]
    public bool Reserve(int capacity)
    {
        ref var state = ref State;
        if (capacity <= state.Capacity)
        {
            return true;
        }

        var entrySize = sizeof(HashMapEntry<TKey, TValue>);
        var slots = HashMapFunctions.GetSlotCount(Math.Max(capacity, state.SlotCount), entrySize);
        var data = slots == 0 ? default : _allocator.Allocate(slots * entrySize, MemoryAllocator.DefaultAlignment);
        if (data.IsEmpty)
        {
            Checks.Fail("A HashMapDynamic of {0} items couldn't grow to {1}, as its allocator had no more memory."u8, state.Capacity, capacity);
            return false;
        }

        var old = state.Data;
        var oldSlotCount = state.SlotCount;
        state.Data = data;
        state.Capacity = HashMapFunctions.GetCapacity(slots);
        state.SlotCount = slots;
        state.Count = 0;
        for (var i = 0; i < oldSlotCount; i++)
        {
            ref var entry = ref old.GetRef<HashMapEntry<TKey, TValue>>(i);
            if (entry.IsFull)
            {
                InsertNew(
                    ref state,
                    entry.Key,
                    entry.Value,
                    entry.Hash);
            }
        }

        _allocator.Free(old);
        return true;
    }

    [EndsRef]
    public void Clear()
    {
        HashMapFunctions.Clear(ref State);
    }

    public HashMapIterator<TKey, TValue> GetEnumerator()
    {
        return new HashMapIterator<TKey, TValue>(HashMapFunctions.GetEntries<TKey, TValue>(ref State));
    }

    [EndsRef]
    public void Destroy()
    {
        if (IsAlive)
        {
            HashMapFunctions.Destroy(_allocator, ref State);
        }
    }

    private static void InsertNew(
        ref HashMapState state,
        in TKey key,
        in TValue value,
        uint hash)
    {
        _ = HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            key,
            hash,
            out var slot);
        HashMapFunctions.Insert(
            ref state,
            slot,
            key,
            value,
            hash);
    }
}
