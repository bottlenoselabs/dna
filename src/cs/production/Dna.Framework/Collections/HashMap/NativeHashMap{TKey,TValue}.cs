// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly unsafe struct NativeHashMap<TKey, TValue> : IEquatable<NativeHashMap<TKey, TValue>>
    where TKey : unmanaged, IEquatable<TKey>
    where TValue : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly NativeHashMapState* _state;

    internal NativeHashMap(MemoryAllocator allocator, NativeHashMapState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => _state == null ? 0 : State.Count;

    public int Capacity => _state == null ? 0 : State.Capacity * 3 / 4;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref NativeHashMapState State => ref *_state;

    private NativeHashMapEntry<TKey, TValue>* Entries => (NativeHashMapEntry<TKey, TValue>*)State.Data.Address;

    public static bool operator ==(NativeHashMap<TKey, TValue> left, NativeHashMap<TKey, TValue> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(NativeHashMap<TKey, TValue> left, NativeHashMap<TKey, TValue> right)
    {
        return !left.Equals(right);
    }

    public bool Set(
        in TKey key,
        in TValue value)
    {
        if (_state == null)
        {
            return false;
        }

        var addedKey = key;
        var addedValue = value;
        var hash = NativeHashMapFunctions.Hash(addedKey.GetHashCode());
        if (Find(addedKey, hash, out var slot))
        {
            Entries[slot].Value = addedValue;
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
        if (_state == null)
        {
            return false;
        }

        var addedKey = key;
        var addedValue = value;
        var hash = NativeHashMapFunctions.Hash(addedKey.GetHashCode());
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
        if (_state != null && Find(key, NativeHashMapFunctions.Hash(key.GetHashCode()), out var slot))
        {
            value = Entries[slot].Value;
            return true;
        }

        value = default;
        return false;
    }

    public ref TValue GetValueRefOrNullRef(in TKey key)
    {
        if (_state != null && Find(key, NativeHashMapFunctions.Hash(key.GetHashCode()), out var slot))
        {
            return ref Entries[slot].Value;
        }

        return ref Unsafe.NullRef<TValue>();
    }

    public bool ContainsKey(in TKey key)
    {
        return _state != null && Find(key, NativeHashMapFunctions.Hash(key.GetHashCode()), out _);
    }

    public bool Remove(in TKey key)
    {
        if (_state == null || !Find(key, NativeHashMapFunctions.Hash(key.GetHashCode()), out var slot))
        {
            return false;
        }

        ref var state = ref State;
        var entries = Entries;
        var mask = state.Capacity - 1;
        var next = slot;
        while (true)
        {
            next = (next + 1) & mask;
            ref var entry = ref entries[next];
            if (!entry.IsFull)
            {
                break;
            }

            var home = (int)(entry.Hash & (uint)mask);
            var isBetween = slot <= next ? slot < home && home <= next : slot < home || home <= next;
            if (!isBetween)
            {
                entries[slot] = entry;
                slot = next;
            }
        }

        entries[slot] = default;
        state.Count--;
        return true;
    }

    public bool Reserve(int capacity)
    {
        if (_state == null)
        {
            return false;
        }

        ref var state = ref State;
        if ((long)capacity * 4 <= (long)state.Capacity * 3)
        {
            return true;
        }

        var entrySize = sizeof(NativeHashMapEntry<TKey, TValue>);
        var slots = NativeHashMapFunctions.GetSlotCount(Math.Max(capacity, state.Capacity), entrySize);
        var data = slots == 0 ? default : _allocator.Allocate(slots * entrySize, MemoryAllocator.DefaultAlignment);
        if (data.IsEmpty)
        {
            Checks.Fail("A NativeHashMap of {0} items couldn't grow to {1}, as its allocator had no more memory."u8, Capacity, capacity);
            return false;
        }

        var old = state.Data;
        var oldEntries = (NativeHashMapEntry<TKey, TValue>*)old.Address;
        var oldCapacity = state.Capacity;
        state.Data = data;
        state.Capacity = slots;
        state.Count = 0;
        for (var i = 0; i < oldCapacity; i++)
        {
            ref var entry = ref oldEntries[i];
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
        if (_state != null)
        {
            State.Data.Bytes.Clear();
            State.Count = 0;
        }
    }

    public NativeHashMapIterator<TKey, TValue> GetEnumerator()
    {
        return _state == null ? default : new NativeHashMapIterator<TKey, TValue>(State.Data.Address, State.Capacity);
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

    public bool Equals(NativeHashMap<TKey, TValue> other)
    {
        return _state == other._state;
    }

    public override bool Equals(object? obj)
    {
        return obj is NativeHashMap<TKey, TValue> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return ((nint)_state).GetHashCode();
    }

    private bool Find(
        in TKey key,
        uint hash,
        out int slot)
    {
        var entries = Entries;
        var mask = State.Capacity - 1;
        slot = (int)(hash & (uint)mask);
        while (true)
        {
            ref var entry = ref entries[slot];
            if (!entry.IsFull)
            {
                return false;
            }

            if (entry.Hash == hash && entry.Key.Equals(key))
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
        ref var entry = ref Entries[slot];
        entry.Key = key;
        entry.Value = value;
        entry.Hash = hash;
        entry.IsFull = true;
        State.Count++;
    }
}
