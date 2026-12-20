// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static class Collision2D
{
    public static void AddSystems(World world)
    {
        if (!world.Has<CollisionBoxes>())
        {
            world.Set(default(CollisionBoxes));
        }

        world.Set(default(CollisionEntities));
        world.Set(default(CollisionHits));
        world.AddSystem(new CollisionDetectionBroadphase(world), SystemPhase.OnStore);
        world.AddSystem(new CollisionDetectionNarrowphase(world), SystemPhase.OnStore);
    }
}
