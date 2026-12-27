// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct HashSetDynamic<T, THashKey>
    where T : unmanaged
    where THashKey : unmanaged, IHashKey<T>
{
    private readonly HashMapDynamic<T, HashSetValue, THashKey> _items;

    internal HashSetDynamic(HashMapDynamic<T, HashSetValue, THashKey> items)
    {
        _items = items;
    }

    public int Count => _items.Count;

    public int Capacity => _items.Capacity;

    public bool IsEmpty => _items.IsEmpty;

    public bool IsAlive => _items.IsAlive;

    [EndsRef]
    public bool Add(in T item)
    {
        return _items.Add(item, default);
    }

    public bool Contains(in T item)
    {
        return _items.ContainsKey(item);
    }

    [EndsRef]
    public bool Remove(in T item)
    {
        return _items.Remove(item);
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

    public HashSetIterator<T> GetEnumerator()
    {
        return new HashSetIterator<T>(_items.GetEnumerator());
    }

    [EndsRef]
    public void Destroy()
    {
        _items.Destroy();
    }
}
