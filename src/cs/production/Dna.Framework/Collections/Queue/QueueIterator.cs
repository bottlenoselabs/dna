// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct QueueIterator<T>
    where T : unmanaged
{
    private readonly T* _items;
    private readonly int _capacity;
    private readonly int _head;
    private readonly int _count;
    private int _index;

    internal QueueIterator(
        T* items,
        int capacity,
        int head,
        int count)
    {
        _items = items;
        _capacity = capacity;
        _head = head;
        _count = count;
        _index = -1;
    }

    public readonly ref T Current
    {
        get
        {
            unsafe
            {
                var slot = _head + _index;
                return ref _items[slot >= _capacity ? slot - _capacity : slot];
            }
        }
    }

    public bool MoveNext()
    {
        return ++_index < _count;
    }
}
