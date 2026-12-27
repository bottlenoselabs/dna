// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static class Transforms
{
    public static void AddSystems(World world)
    {
        AddSystems(world, SystemPhase.PreStore);
    }

    internal static void Update(World world)
    {
        ForgetLast(world);
        new WorldTransformAdding(world).Run(world);
        new WorldTransformUpdating(world).Run(world);
    }

    internal static void AddSystems(World world, SystemPhase phase)
    {
        if (!world.Has<WorldTransformRun>())
        {
            world.Set(default(WorldTransformRun));
            world.AddSystem(new WorldTransformKeeping(world), SystemPhase.OnLoad);
        }

        world.AddSystem(new WorldTransformAdding(world), phase);
        world.AddSystem(new WorldTransformUpdating(world), phase);
    }

    private static void ForgetLast(World world)
    {
        foreach (var table in world.Query<WorldTransform>())
        {
            foreach (ref var worldTransform in table.GetSpan<WorldTransform>())
            {
                worldTransform.IsLastKept = false;
            }
        }
    }
}
