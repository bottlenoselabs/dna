// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

internal readonly struct HitEntitiesMoving : ISystem
{
    public static readonly Vector2 Displacement = new(0, 300);

    public void Run(World world)
    {
        foreach (ref readonly var hit in world.Get<CollisionHits>().AsSpan())
        {
            hit.Entity.Get<Transform2D>().Matrix.Translation += Displacement;
        }
    }

    public void Destroy()
    {
    }
}
