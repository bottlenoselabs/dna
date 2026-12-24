// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct EntityChanging(int entityCount) : IBenchmark
{
    private World _world;
    private ArrayBounded<Entity> _added;
    private ArrayBounded<Entity> _removed;

    public void Prepare()
    {
        _world = Entities.Create(entityCount);
        MakeRoom();
        _added = Entities.ListInRandomOrder(_world);
        _removed = Entities.ListInRandomOrder(_world);
        RandomOrder.Shuffle(_removed.AsSpan());
    }

    public readonly ulong Run()
    {
        Change(_added, _removed);
        return (ulong)_world.TableCount;
    }

    public readonly void Finish()
    {
        _added.Destroy();
        _removed.Destroy();
        _world.Destroy();
    }

    private static void Change(ArrayBounded<Entity> added, ArrayBounded<Entity> removed)
    {
        foreach (ref readonly var entity in added)
        {
            _ = entity.Add<Asleep>();
        }

        foreach (ref readonly var entity in removed)
        {
            _ = entity.Remove<Asleep>();
        }
    }

    private readonly void MakeRoom()
    {
        var entities = Entities.List(_world);
        Change(entities, entities);
        entities.Destroy();
    }
}
