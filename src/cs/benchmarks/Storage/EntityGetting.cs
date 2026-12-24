// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct EntityGetting(int entityCount) : IBenchmark
{
    private World _world;
    private ArrayBounded<Entity> _entities;

    public void Prepare()
    {
        _world = Entities.Create(entityCount);
        _entities = Entities.ListInRandomOrder(_world);
    }

    public readonly ulong Run()
    {
        var sum = 0UL;
        foreach (ref readonly var entity in _entities)
        {
            sum += (ulong)entity.Get<Health>().Value;
        }

        return sum;
    }

    public readonly void Finish()
    {
        _entities.Destroy();
        _world.Destroy();
    }
}
