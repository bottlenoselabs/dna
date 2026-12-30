// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct ObjectPoolIterator<T>
    where T : unmanaged
{
    private readonly ref IdTable<T> _items;
    private readonly uint _pool;
    private IdTableId<T> _item;
    private uint _slot;

    internal ObjectPoolIterator(ref IdTable<T> items, uint pool)
    {
        _items = ref items;
        _pool = pool;
        _item = default;
        _slot = 0;
    }

    public readonly ObjectPoolEntry<T> Current => new(new Id<T>(_pool, _item), ref _items.GetState(_slot));

    public bool MoveNext()
    {
        while (_slot < _items.HighestSlot)
        {
            _slot++;
            if (_items.TryGetId(_slot, out _item))
            {
                return true;
            }
        }

        return false;
    }
}
