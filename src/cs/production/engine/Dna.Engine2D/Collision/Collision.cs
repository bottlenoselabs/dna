// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static partial class Collision
{
    public static void AddSystems(World world)
    {
        if (!world.Has<CollisionLevel>())
        {
            world.Set(default(CollisionLevel));
        }

        world.Set(default(CollisionEntities));
        world.Set(default(CollisionHits));
        world.Set(default(CollisionHitsOfPoints));
        var points = world.Query<WorldTransform, CollisionPoint>();
        Transforms.AddSystems(world, SystemPhase.OnValidate);
        world.AddSystem(new CollisionDetectionBroadphase(world, points), SystemPhase.OnValidate);
        world.AddSystem(default(CollisionDetectionNarrowphase), points, SystemPhase.OnValidate);
        world.AddSystem(default(CollisionHitsGathering), SystemPhase.OnValidate);
    }
}
