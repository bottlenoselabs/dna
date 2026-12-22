// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal readonly struct Building : ISystem
{
    private readonly EntityQuery _bricks;
    private readonly Entity _ball;
    private readonly GpuTexture _picture;

    public Building(
        World world,
        Entity ball,
        GpuTexture picture)
    {
        _bricks = BrickFunctions.Query(world);
        _ball = ball;
        _picture = picture;
    }

    public void Run(World world)
    {
        if (_bricks.Count != 0)
        {
            return;
        }

        _ball.Get<Ball>().IsOnBat = true;
        BrickFunctions.CreateWall(world, _picture);
    }

    public void Destroy()
    {
    }
}
