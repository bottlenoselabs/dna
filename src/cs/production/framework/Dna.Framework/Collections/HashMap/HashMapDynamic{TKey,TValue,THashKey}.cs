// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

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

    public int Capacity => State.Capacity * 3 / 4;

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


    public bool Set(
        in TKey key,
        in TValue value)
    {
        var addedKey = key;
        var addedValue = value;
        var hash = HashMapFunctions.Mix(THashKey.GetHash(addedKey));
        if (Find(addedKey, hash, out var slot))
        {
            GetEntry(slot).Value = addedValue;
            return true;
        }

        if (!Reserve(State.Count + 1))
        {
            return false;
        }

        _ = Find(addedKey, hash, out slot);
        Insert(slot, addedKey, addedValue, hash);
        return true;
    }

    public bool Add(
        in TKey key,
        in TValue value)
    {
        var addedKey = key;
        var addedValue = value;
        var hash = HashMapFunctions.Mix(THashKey.GetHash(addedKey));
        if (Find(addedKey, hash, out var slot) || !Reserve(State.Count + 1))
        {
            return false;
        }

        _ = Find(addedKey, hash, out slot);
        Insert(slot, addedKey, addedValue, hash);
        return true;
    }

    public bool TryGetValue(
        in TKey key,
        out TValue value)
    {
        if (Find(key, HashMapFunctions.Mix(THashKey.GetHash(key)), out var slot))
        {
            value = GetEntry(slot).Value;
            return true;
        }

        value = default;
        return false;
    }

    public ref TValue GetValueRefOrNullRef(in TKey key)
    {
        if (Find(key, HashMapFunctions.Mix(THashKey.GetHash(key)), out var slot))
        {
            return ref GetEntry(slot).Value;
        }

        return ref Unsafe.NullRef<TValue>();
    }

    public bool ContainsKey(in TKey key)
    {
        return Find(key, HashMapFunctions.Mix(THashKey.GetHash(key)), out _);
    }

    public bool Remove(in TKey key)
    {
        if (!Find(key, HashMapFunctions.Mix(THashKey.GetHash(key)), out var slot))
        {
            return false;
        }

        ref var state = ref State;
        var mask = state.Capacity - 1;
        var next = slot;
        while (true)
        {
            next = (next + 1) & mask;
            ref var entry = ref GetEntry(next);
            if (!entry.IsFull)
            {
                break;
            }

            var home = (int)(entry.Hash & (uint)mask);
            var isBetween = slot <= next ? slot < home && home <= next : slot < home || home <= next;
            if (!isBetween)
            {
                GetEntry(slot) = entry;
                slot = next;
            }
        }

        GetEntry(slot) = default;
        state.Count--;
        return true;
    }

    public bool Reserve(int capacity)
    {
        ref var state = ref State;
        if ((long)capacity * 4 <= (long)state.Capacity * 3)
        {
            return true;
        }

        var entrySize = sizeof(HashMapEntry<TKey, TValue>);
        var slots = HashMapFunctions.GetSlotCount(Math.Max(capacity, state.Capacity), entrySize);
        var data = slots == 0 ? default : _allocator.Allocate(slots * entrySize, MemoryAllocator.DefaultAlignment);
        if (data.IsEmpty)
        {
            Checks.Fail("A HashMapDynamic of {0} items couldn't grow to {1}, as its allocator had no more memory."u8, Capacity, capacity);
            return false;
        }

        var old = state.Data;
        var oldCapacity = state.Capacity;
        state.Data = data;
        state.Capacity = slots;
        state.Count = 0;
        for (var i = 0; i < oldCapacity; i++)
        {
            ref var entry = ref old.GetRef<HashMapEntry<TKey, TValue>>(i);
            if (entry.IsFull)
            {
                _ = Find(entry.Key, entry.Hash, out var slot);
                Insert(slot, entry.Key, entry.Value, entry.Hash);
            }
        }

        _allocator.Free(old);
        return true;
    }

    public void Clear()
    {
        State.Data.Bytes.Clear();
        State.Count = 0;
    }

    public HashMapIterator<TKey, TValue> GetEnumerator()
    {
        return new HashMapIterator<TKey, TValue>(State.Data.AsSpan<HashMapEntry<TKey, TValue>>()[..State.Capacity]);
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            var header = State.Header;
            _allocator.Free(State.Data);
            _allocator.Free(header);
        }
    }

    private bool Find(
        in TKey key,
        uint hash,
        out int slot)
    {
        var mask = State.Capacity - 1;
        slot = (int)(hash & (uint)mask);
        while (true)
        {
            ref var entry = ref GetEntry(slot);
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

    private void Insert(
        int slot,
        in TKey key,
        in TValue value,
        uint hash)
    {
        ref var entry = ref GetEntry(slot);
        entry.Key = key;
        entry.Value = value;
        entry.Hash = hash;
        entry.IsFull = true;
        State.Count++;
    }

    private ref HashMapEntry<TKey, TValue> GetEntry(int slot)
    {
        return ref State.Data.GetRef<HashMapEntry<TKey, TValue>>(slot);
    }
}
