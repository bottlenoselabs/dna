// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct ObjectPoolIterator<T>
    where T : unmanaged
{
    private readonly ref HandleTable<T> _items;
    private Handle<T> _handle;
    private uint _id;

    internal ObjectPoolIterator(ref HandleTable<T> items)
    {
        _items = ref items;
        _handle = default;
        _id = 0;
    }

    public readonly ObjectPoolEntry<T> Current => new(_handle, ref _items.GetState(_id));

    public bool MoveNext()
    {
        while (_id < _items.HighestId)
        {
            _id++;
            if (_items.TryGetHandle(_id, out _handle))
            {
                return true;
            }
        }

        return false;
    }
}
