// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct EntityReplacing(int entityCount, int replacedCount) : IBenchmark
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
        var kind = default(EntityKind).With<Position>().With<Velocity>().With<Health>();
        for (var i = 0; i < replacedCount; i++)
        {
            _entities[i].Destroy();
            _ = _world.CreateEntity(kind).Set(new Position { X = i }).Set(new Velocity { X = 1 }).Set(new Health { Value = i });
        }

        return (ulong)_world.Count;
    }

    public readonly void Finish()
    {
        _entities.Destroy();
        _world.Destroy();
    }
}
