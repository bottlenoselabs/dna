// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct CollisionHitsGathering : ISystem
{
    public static float BudgetShare => 0.006f;

    public void Run(World world)
    {
        var hits = world.Get<CollisionHitsOfPoints>().Gather(out var count);
        world.Get<CollisionHits>().Set(hits, count);
    }

    public void Destroy()
    {
    }
}
