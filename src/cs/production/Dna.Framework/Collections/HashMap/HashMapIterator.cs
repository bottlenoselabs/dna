// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public ref struct HashMapIterator<TKey, TValue>
    where TKey : unmanaged
    where TValue : unmanaged
{
    private readonly Span<HashMapEntry<TKey, TValue>> _entries;
    private int _index;

    internal HashMapIterator(Span<HashMapEntry<TKey, TValue>> entries)
    {
        _entries = entries;
        _index = -1;
    }

    public readonly HashMapKeyValue<TKey, TValue> Current => new(ref _entries[_index].Key, ref _entries[_index].Value);

    public bool MoveNext()
    {
        while (++_index < _entries.Length)
        {
            if (_entries[_index].IsFull)
            {
                return true;
            }
        }

        return false;
    }
}
