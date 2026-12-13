// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct NativeHashSet<T, THashKey>
    where T : unmanaged
    where THashKey : unmanaged, IHashKey<T>
{
    private readonly NativeHashMap<T, NativeHashSetValue, THashKey> _items;

    internal NativeHashSet(NativeHashMap<T, NativeHashSetValue, THashKey> items)
    {
        _items = items;
    }

    public int Count => _items.Count;

    public int Capacity => _items.Capacity;

    public bool IsEmpty => _items.IsEmpty;

    public bool IsAlive => _items.IsAlive;

    public bool Add(in T item)
    {
        return _items.Add(item, default);
    }

    public bool Contains(in T item)
    {
        return _items.ContainsKey(item);
    }

    public bool Remove(in T item)
    {
        return _items.Remove(item);
    }

    public bool Reserve(int capacity)
    {
        return _items.Reserve(capacity);
    }

    public void Clear()
    {
        _items.Clear();
    }

    public NativeHashSetIterator<T> GetEnumerator()
    {
        return new NativeHashSetIterator<T>(_items.GetEnumerator());
    }

    public void Destroy()
    {
        _items.Destroy();
    }
}
