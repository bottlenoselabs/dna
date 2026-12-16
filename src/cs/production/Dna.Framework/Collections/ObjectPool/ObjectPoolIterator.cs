// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public ref struct ObjectPoolIterator<T>
    where T : unmanaged
{
    private readonly ref IdTable<T> _items;
    private Id<T> _id;
    private uint _slot;

    internal ObjectPoolIterator(ref IdTable<T> items)
    {
        _items = ref items;
        _id = default;
        _slot = 0;
    }

    public readonly ObjectPoolEntry<T> Current => new(_id, ref _items.GetState(_slot));

    public bool MoveNext()
    {
        while (_slot < _items.HighestSlot)
        {
            _slot++;
            if (_items.TryGetId(_slot, out _id))
            {
                return true;
            }
        }

        return false;
    }
}
