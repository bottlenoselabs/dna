// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct EntityMaking(
    int entityCount,
    bool isKind,
    bool isWarm) : IBenchmark
{
    private World _world;

    public void Prepare()
    {
        _world = World.Create("Making"u8);
        if (isWarm)
        {
            _ = Run();
            Entities.DestroyAll(_world);
        }
    }

    public readonly ulong Run()
    {
        var kind = default(EntityKind).With<Position>().With<Velocity>().With<Health>();
        for (var i = 0; i < entityCount; i++)
        {
            var entity = isKind ? _world.CreateEntity(kind) : _world.CreateEntity();
            _ = entity.Set(new Position { X = i }).Set(new Velocity { X = 1 }).Set(new Health { Value = i });
        }

        return (ulong)_world.Count;
    }

    public readonly void Finish()
    {
        _world.Destroy();
    }
}
