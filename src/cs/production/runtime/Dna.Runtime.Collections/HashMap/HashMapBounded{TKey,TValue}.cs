// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
[AllowCopy]
public readonly struct HashMapBounded<TKey, TValue>
    where TKey : unmanaged, IHashKey<TKey>
    where TValue : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly HashMapState* _state;
    private readonly uint _generation;

    internal HashMapBounded(MemoryAllocator allocator, HashMapState* state)
    {
        _allocator = allocator;
        _state = state;
        unsafe
        {
            _generation = state->Generation;
        }
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsFull => Count == Capacity;

    public bool IsAlive
    {
        get
        {
            unsafe
            {
                return _allocator.IsAlive && _state->Generation == _generation;
            }
        }
    }

    private ref HashMapState State
    {
        get
        {
            unsafe
            {
                var state = _state;
                if (Checks.IsEnabled && (state == null || state->Generation != _generation))
                {
                    FailUse();
                    return ref Unsafe.NullRef<HashMapState>();
                }

                return ref *state;
            }
        }
    }

    public bool Set(
        in TKey key,
        in TValue value)
    {
        ref var state = ref State;
        var hash = Hashing.Mix(TKey.GetHash(key));
        if (HashMapFunctions.Find<TKey, TValue>(
            ref state,
            key,
            hash,
            out var slot))
        {
            HashMapFunctions.GetEntry<TKey, TValue>(ref state, slot).Value = value;
            return true;
        }

        return InsertNew(
            ref state,
            slot,
            key,
            value,
            hash);
    }

    public bool Add(
        in TKey key,
        in TValue value)
    {
        ref var state = ref State;
        var hash = Hashing.Mix(TKey.GetHash(key));
        var isFound = HashMapFunctions.Find<TKey, TValue>(
            ref state,
            key,
            hash,
            out var slot);
        return !isFound && InsertNew(
            ref state,
            slot,
            key,
            value,
            hash);
    }

    public bool TryGetValue(
        in TKey key,
        out TValue value)
    {
        ref var state = ref State;
        if (HashMapFunctions.Find<TKey, TValue>(
            ref state,
            key,
            Hashing.Mix(TKey.GetHash(key)),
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
        if (HashMapFunctions.Find<TKey, TValue>(
            ref state,
            key,
            Hashing.Mix(TKey.GetHash(key)),
            out var slot))
        {
            return ref HashMapFunctions.GetEntry<TKey, TValue>(ref state, slot).Value;
        }

        return ref Unsafe.NullRef<TValue>();
    }

    public bool ContainsKey(in TKey key)
    {
        return HashMapFunctions.Find<TKey, TValue>(
            ref State,
            key,
            Hashing.Mix(TKey.GetHash(key)),
            out _);
    }

    [EndsRef]
    public bool Remove(in TKey key)
    {
        ref var state = ref State;
        if (!HashMapFunctions.Find<TKey, TValue>(
            ref state,
            key,
            Hashing.Mix(TKey.GetHash(key)),
            out var slot))
        {
            return false;
        }

        HashMapFunctions.RemoveAt<TKey, TValue>(ref state, slot);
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
        else if (Checks.IsEnabled && _allocator.IsAlive)
        {
            FailUse();
        }
    }

    private static bool InsertNew(
        ref HashMapState state,
        int slot,
        in TKey key,
        in TValue value,
        uint hash)
    {
        if (state.Count == state.Capacity)
        {
            Checks.Fail("A HashMapBounded of {0} items is full, so an item wasn't added."u8, state.Capacity);
            return false;
        }

        HashMapFunctions.Insert(
            ref state,
            slot,
            key,
            value,
            hash);
        return true;
    }

    private static void FailUse()
    {
        Checks.Fail("A HashMapBounded was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
