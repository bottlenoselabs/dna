// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityTables
{
    private readonly WorldState* _world;
    private readonly EntityQuery _query;

    internal EntityTables(WorldState* world, EntityQuery query)
    {
        _world = world;
        _query = query;
    }

    public EntityTableIterator GetEnumerator()
    {
        return new EntityTableIterator(_world, _query);
    }
}
