// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public unsafe ref struct NativeHashMapIterator<TKey, TValue>
    where TKey : unmanaged, IEquatable<TKey>
    where TValue : unmanaged
{
    private readonly NativeHashMapEntry<TKey, TValue>* _entries;
    private readonly int _capacity;
    private int _index;

    internal NativeHashMapIterator(void* entries, int capacity)
    {
        _entries = (NativeHashMapEntry<TKey, TValue>*)entries;
        _capacity = capacity;
        _index = -1;
    }

    public readonly NativeKeyValue<TKey, TValue> Current => new(ref _entries[_index].Key, ref _entries[_index].Value);

    public bool MoveNext()
    {
        while (++_index < _capacity)
        {
            if (_entries[_index].IsFull)
            {
                return true;
            }
        }

        return false;
    }
}
