// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct EntityLooping(int entityCount, int repeatCount) : IBenchmark
{
    private World _world;

    public void Prepare()
    {
        _world = Entities.Create(entityCount);
    }

    public readonly ulong Run()
    {
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            foreach (var table in _world.Query<Position, Velocity>())
            {
                Moving.Move(table.GetSpan<Position>(), table.GetSpan<Velocity>());
            }
        }

        foreach (var table in _world.Query<Position>())
        {
            return (ulong)table.GetSpan<Position>()[^1].X;
        }

        return 0;
    }

    public readonly void Finish()
    {
        _world.Destroy();
    }
}
