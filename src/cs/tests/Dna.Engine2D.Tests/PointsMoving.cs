// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

internal readonly struct PointsMoving : ISystem
{
    public static readonly Vector2 Displacement = new(200, 0);

    private readonly EntityQuery _points;

    public PointsMoving(World world)
    {
        _points = world.Query<Transform2D, CollisionPoint2D>();
    }

    public void Run(World world)
    {
        foreach (var table in _points)
        {
            var transforms = table.GetSpan<Transform2D>();
            for (var row = 0; row < transforms.Length; row++)
            {
                transforms[row].Matrix.Translation += Displacement;
            }
        }
    }

    public void Destroy()
    {
    }
}
