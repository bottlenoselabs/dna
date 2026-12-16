// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct HashMapIterator<TKey, TValue>
    where TKey : unmanaged
    where TValue : unmanaged
{
    private readonly HashMapEntry<TKey, TValue>* _entries;
    private readonly int _capacity;
    private int _index;

    internal HashMapIterator(void* entries, int capacity)
    {
        unsafe
        {
            _entries = (HashMapEntry<TKey, TValue>*)entries;
            _capacity = capacity;
            _index = -1;
        }
    }

    public readonly HashMapKeyValue<TKey, TValue> Current
    {
        get
        {
            unsafe
            {
                return new HashMapKeyValue<TKey, TValue>(ref _entries[_index].Key, ref _entries[_index].Value);
            }
        }
    }

    public bool MoveNext()
    {
        unsafe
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
}
