// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct WorldTransformAdding : ISystem
{
    private readonly EntityQuery _withoutWorldTransform;

    public WorldTransformAdding(World world)
    {
        _withoutWorldTransform = world.Query<Transform2D>().Without<WorldTransform2D>();
    }

    public void Run(World world)
    {
        foreach (var table in _withoutWorldTransform)
        {
            foreach (var entity in table.GetEntities())
            {
                entity.Set(default(WorldTransform2D));
            }
        }
    }

    public void Destroy()
    {
    }
}
