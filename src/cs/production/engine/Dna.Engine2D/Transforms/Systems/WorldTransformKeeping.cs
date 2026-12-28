// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct WorldTransformKeeping : ISystem
{
    public static float BudgetShare => 0.006f;

    private readonly EntityQuery _worldTransforms;

    public WorldTransformKeeping(World world)
    {
        _worldTransforms = world.Query<WorldTransform>();
    }

    public void Run(World world)
    {
        foreach (var table in _worldTransforms)
        {
            foreach (ref var worldTransform in table.GetSpan<WorldTransform>())
            {
                worldTransform.LastMatrix = worldTransform.Matrix;
                worldTransform.IsLastKept = !worldTransform.IsPlacedByTheGame && !worldTransform.IsHidden;
            }
        }
    }

    public void Destroy()
    {
    }
}
