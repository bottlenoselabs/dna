// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct HashMapBounded<TKey, TValue>
    where TKey : unmanaged, IHashKey<TKey>
    where TValue : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly MemoryStackArray* _array;
    private readonly uint _generation;
    private readonly int _capacity;

    internal HashMapBounded(
        MemoryAllocator allocator,
        MemoryStackArray* array,
        int capacity)
    {
        _allocator = allocator;
        _array = array;
        _capacity = capacity;
        unsafe
        {
            _generation = array->Generation;
        }
    }

    public int Count => HashMapFunctions.GetCount(UsableArray);

    public int Capacity => _capacity;

    public bool IsEmpty => Count == 0;

    public bool IsFull => Count == Capacity;

    public bool IsAlive => (IsOnStack || _allocator.IsAlive) && ArrayFunctions.IsAlive(_array, _generation);

    private bool IsOnStack => _allocator.Handle.IsNone;

    private MemoryStackArray* UsableArray
    {
        get
        {
            if (!Checks.IsEnabled || ArrayFunctions.IsAlive(_array, _generation))
            {
                return _array;
            }

            FailUse();
            return null;
        }
    }

    public bool Set(
        in TKey key,
        in TValue value)
    {
        var array = UsableArray;
        var hash = Hashing.Mix(TKey.GetHash(key));
        if (HashMapFunctions.Find<TKey, TValue>(
            array,
            key,
            hash,
            out var slot))
        {
            HashMapFunctions.GetEntry<TKey, TValue>(array, slot).Value = value;
            return true;
        }

        return InsertNew(
            array,
            slot,
            key,
            value,
            hash);
    }

    public bool Add(
        in TKey key,
        in TValue value)
    {
        var array = UsableArray;
        var hash = Hashing.Mix(TKey.GetHash(key));
        var isFound = HashMapFunctions.Find<TKey, TValue>(
            array,
            key,
            hash,
            out var slot);
        return !isFound && InsertNew(
            array,
            slot,
            key,
            value,
            hash);
    }

    public bool TryGetValue(
        in TKey key,
        out TValue value)
    {
        var array = UsableArray;
        if (HashMapFunctions.Find<TKey, TValue>(
            array,
            key,
            Hashing.Mix(TKey.GetHash(key)),
            out var slot))
        {
            value = HashMapFunctions.GetEntry<TKey, TValue>(array, slot).Value;
            return true;
        }

        value = default;
        return false;
    }

    public ref TValue GetValueRefOrNullRef(in TKey key)
    {
        var array = UsableArray;
        if (HashMapFunctions.Find<TKey, TValue>(
            array,
            key,
            Hashing.Mix(TKey.GetHash(key)),
            out var slot))
        {
            return ref HashMapFunctions.GetEntry<TKey, TValue>(array, slot).Value;
        }

        return ref Unsafe.NullRef<TValue>();
    }

    public bool ContainsKey(in TKey key)
    {
        return HashMapFunctions.Find<TKey, TValue>(
            UsableArray,
            key,
            Hashing.Mix(TKey.GetHash(key)),
            out _);
    }

    [EndsRef]
    public bool Remove(in TKey key)
    {
        var array = UsableArray;
        if (!HashMapFunctions.Find<TKey, TValue>(
            array,
            key,
            Hashing.Mix(TKey.GetHash(key)),
            out var slot))
        {
            return false;
        }

        HashMapFunctions.RemoveAt<TKey, TValue>(array, slot);
        return true;
    }

    [EndsRef]
    public void Clear()
    {
        HashMapFunctions.Clear<TKey, TValue>(UsableArray);
    }

    public HashMapIterator<TKey, TValue> GetEnumerator()
    {
        return new HashMapIterator<TKey, TValue>(HashMapFunctions.GetEntries<TKey, TValue>(UsableArray));
    }

    [EndsRef]
    public void Destroy()
    {
        if (_array == null || (!Checks.IsEnabled && !IsAlive))
        {
            return;
        }

        if (IsOnStack)
        {
            DestroyOnStack();
        }
        else if (_allocator.IsAlive && UsableArray != null)
        {
            ArrayFunctions.Free<HashMapEntry<TKey, TValue>>(_allocator, _array);
        }
    }

    private bool InsertNew(
        MemoryStackArray* array,
        int slot,
        in TKey key,
        in TValue value,
        uint hash)
    {
        if (HashMapFunctions.GetCount(array) == _capacity)
        {
            Checks.Fail("A HashMapBounded of {0} items is full, so an item wasn't added."u8, _capacity);
            return false;
        }

        HashMapFunctions.Insert(
            array,
            slot,
            key,
            value,
            hash);
        return true;
    }

    private void DestroyOnStack()
    {
        if (UsableArray != null && !HashMapFunctions.RemoveFromStack(_array))
        {
            Checks.Fail("A HashMapBounded was destroyed before what's above it on its MemoryStack."u8);
        }
    }

    private static void FailUse()
    {
        Checks.Fail("A HashMapBounded was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
