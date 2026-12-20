// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static class Transforms2D
{
    public static void AddSystems(World world)
    {
        world.AddSystem(new WorldTransformAdding(world), SystemPhase.PreStore);
        world.AddSystem(new WorldTransformUpdating(world), SystemPhase.PreStore);
    }
}
