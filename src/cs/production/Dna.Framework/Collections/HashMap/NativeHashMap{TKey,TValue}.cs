// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct NativeHashMap<TKey, TValue>
    where TKey : unmanaged, IHashKey<TKey>
    where TValue : unmanaged
{
    private readonly NativeHashMap<TKey, TValue, TKey> _items;

    internal NativeHashMap(NativeHashMap<TKey, TValue, TKey> items)
    {
        _items = items;
    }

    public int Count => _items.Count;

    public int Capacity => _items.Capacity;

    public bool IsEmpty => _items.IsEmpty;

    public bool IsAlive => _items.IsAlive;

    public bool Set(
        in TKey key,
        in TValue value)
    {
        return _items.Set(key, value);
    }

    public bool Add(
        in TKey key,
        in TValue value)
    {
        return _items.Add(key, value);
    }

    public bool TryGetValue(
        in TKey key,
        out TValue value)
    {
        return _items.TryGetValue(key, out value);
    }

    public ref TValue GetValueRefOrNullRef(in TKey key)
    {
        return ref _items.GetValueRefOrNullRef(key);
    }

    public bool ContainsKey(in TKey key)
    {
        return _items.ContainsKey(key);
    }

    public bool Remove(in TKey key)
    {
        return _items.Remove(key);
    }

    public bool Reserve(int capacity)
    {
        return _items.Reserve(capacity);
    }

    public void Clear()
    {
        _items.Clear();
    }

    public NativeHashMapIterator<TKey, TValue> GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    public void Destroy()
    {
        _items.Destroy();
    }
}
