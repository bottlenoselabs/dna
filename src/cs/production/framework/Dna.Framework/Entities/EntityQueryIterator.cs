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
            _table = _world->FindTableOfQuery(_query, ref _position);
        }

        return _table >= 0;
    }
}
