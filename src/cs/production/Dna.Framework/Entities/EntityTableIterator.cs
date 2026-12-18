// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct EntityTableIterator
{
    private readonly WorldState* _world;
    private readonly EntityQuery _query;
    private int _table;

    internal EntityTableIterator(WorldState* world, EntityQuery query)
    {
        _world = world;
        _query = query;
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
            _table = _world->FindTable(_query, _table + 1);
        }

        return _table >= 0;
    }
}
