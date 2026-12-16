// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct ArrayIterator<T>
    where T : unmanaged
{
    private readonly T* _items;
    private readonly int _count;
    private int _index;

    internal ArrayIterator(T* items, int count)
    {
        unsafe
        {
            _items = items;
            _count = count;
            _index = -1;
        }
    }

    public readonly ref T Current
    {
        get
        {
            unsafe
            {
                return ref _items[_index];
            }
        }
    }

    public bool MoveNext()
    {
        return ++_index < _count;
    }
}
