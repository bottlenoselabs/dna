// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static partial class Collision2D
{
    public static void AddSystems(World world)
    {
        if (!world.Has<CollisionLevel>())
        {
            world.Set(default(CollisionLevel));
        }

        world.Set(default(CollisionEntities));
        world.Set(default(CollisionHits));
        world.Set(default(CollisionOverlay));
        Transforms2D.AddSystems(world, SystemPhase.OnValidate);
        world.AddSystem(new CollisionDetectionBroadphase(world), SystemPhase.OnValidate);
        world.AddSystem(new CollisionDetectionNarrowphase(world), SystemPhase.OnValidate);
    }
}
