// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class Entities
{
    public static World Create(int count)
    {
        var world = World.Create("Benchmark"u8);
        var kind = default(EntityKind).With<Position>().With<Velocity>().With<Health>();
        for (var i = 0; i < count; i++)
        {
            _ = world.CreateEntity(kind).Set(new Position { X = i }).Set(new Velocity { X = 1 }).Set(new Health { Value = i });
        }

        return world;
    }

    public static ArrayBounded<Entity> List(World world)
    {
        var entities = ArrayBounded.Create<Entity>(Memory.Allocator, world.Count);
        foreach (var table in world.Query<Position>())
        {
            foreach (var entity in table.GetEntities())
            {
                _ = entities.Add(entity);
            }
        }

        return entities;
    }

    public static ArrayBounded<Entity> ListInRandomOrder(World world)
    {
        var entities = List(world);
        RandomOrder.Shuffle(entities.AsSpan());
        return entities;
    }

    public static void DestroyAll(World world)
    {
        var entities = List(world);
        foreach (ref readonly var entity in entities)
        {
            entity.Destroy();
        }

        entities.Destroy();
    }
}
