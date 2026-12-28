// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct HashMapDynamic<TKey, TValue>
    where TKey : unmanaged, IHashKey<TKey>
    where TValue : unmanaged
{
    private readonly HashMapDynamic<TKey, TValue, TKey> _items;

    internal HashMapDynamic(HashMapDynamic<TKey, TValue, TKey> items)
    {
        _items = items;
    }

    public int Count => _items.Count;

    public int Capacity => _items.Capacity;

    public bool IsEmpty => _items.IsEmpty;

    public bool IsAlive => _items.IsAlive;

    [EndsRef]
    public bool Set(
        in TKey key,
        in TValue value)
    {
        return _items.Set(key, value);
    }

    [EndsRef]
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

    [EndsRef]
    public bool Remove(in TKey key)
    {
        return _items.Remove(key);
    }

    [EndsRef]
    public bool Reserve(int capacity)
    {
        return _items.Reserve(capacity);
    }

    [EndsRef]
    public void Clear()
    {
        _items.Clear();
    }

    public HashMapIterator<TKey, TValue> GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    [EndsRef]
    public void Destroy()
    {
        _items.Destroy();
    }
}
