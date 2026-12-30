// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct EntityQueryIterator
{
    private readonly WorldState* _world;
    private readonly int _query;
    private int _position;
    private int _table;
    private uint _changeCount;

    internal EntityQueryIterator(WorldState* world, int query)
    {
        _world = world;
        _query = query;
        _position = -1;
        _table = -1;
    }

    public readonly EntityTable Current => new(_world, _table);

    public bool MoveNext()
    {
        if (_world == null)
        {
            return false;
        }

        unsafe
        {
            if (Checks.IsEnabled && _table >= 0 && _world->GetChangeCountOfTable(_table) != _changeCount)
            {
                Checks.Fail("A loop's table gained or lost entities while the loop went through it: change them after the loop."u8);
            }

            _table = _world->FindTableOfQuery(_query, ref _position);
            if (_table < 0)
            {
                return false;
            }

            _changeCount = _world->GetChangeCountOfTable(_table);
            return true;
        }
    }
}
