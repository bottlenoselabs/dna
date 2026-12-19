// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct HashMapFixed<TKey, TValue, THashKey>
    where TKey : unmanaged
    where TValue : unmanaged
    where THashKey : unmanaged, IHashKey<TKey>
{
    private readonly MemoryAllocator _allocator;
    private readonly HashMapState* _state;

    internal HashMapFixed(MemoryAllocator allocator, HashMapState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsFull => Count == Capacity;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref HashMapState State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A HashMapFixed or HashSetFixed was used before it was made, or after making it failed."u8);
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
        ref var state = ref State;
        var hash = HashMapFunctions.Mix(THashKey.GetHash(key));
        if (HashMapFunctions.Find<TKey, TValue, THashKey>(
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
        var hash = HashMapFunctions.Mix(THashKey.GetHash(key));
        var isFound = HashMapFunctions.Find<TKey, TValue, THashKey>(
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
        if (HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            key,
            HashMapFunctions.Mix(THashKey.GetHash(key)),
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
            HashMapFunctions.Mix(THashKey.GetHash(key)),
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
            HashMapFunctions.Mix(THashKey.GetHash(key)),
            out _);
    }

    public bool Remove(in TKey key)
    {
        ref var state = ref State;
        if (!HashMapFunctions.Find<TKey, TValue, THashKey>(
            ref state,
            key,
            HashMapFunctions.Mix(THashKey.GetHash(key)),
            out var slot))
        {
            return false;
        }

        HashMapFunctions.RemoveAt<TKey, TValue>(ref state, slot);
        return true;
    }

    public void Clear()
    {
        HashMapFunctions.Clear(ref State);
    }

    public HashMapIterator<TKey, TValue> GetEnumerator()
    {
        return new HashMapIterator<TKey, TValue>(HashMapFunctions.GetEntries<TKey, TValue>(ref State));
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            HashMapFunctions.Destroy(_allocator, ref State);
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
            Checks.Fail("A HashMapFixed or HashSetFixed of {0} items is full, so an item wasn't added."u8, state.Capacity);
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
}
