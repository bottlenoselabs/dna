// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Swarm;

internal readonly struct Flying : IParallelSystem
{
    private const float Pull = 0.6f;
    private const float Nearest = 0.05f;

    public void Run(in EntityBatch batch)
    {
        ref readonly var hives = ref batch.GetSingleton<Hives>();
        var bees = batch.Write<Bee>();
        foreach (var row in batch)
        {
            ref var bee = ref bees.Get(row);
            bee.Velocity += (GetPull(bee.Position, hives.First) + GetPull(bee.Position, hives.Second)) * hives.Seconds;
            bee.Position += bee.Velocity * hives.Seconds;
        }
    }

    private static Vector3 GetPull(Vector3 position, Vector3 hive)
    {
        var beeToHive = hive - position;
        return beeToHive * (Pull / (Vector3.Dot(beeToHive, beeToHive) + Nearest));
    }
}
