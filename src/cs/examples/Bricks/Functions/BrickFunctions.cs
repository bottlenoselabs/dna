// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal static class BrickFunctions
{
    public const int Width = 24;
    public const int Height = 10;
    public const int RowCount = 6;

    private const int ColumnCount = 12;
    private const float CeilingToWall = 24;

    public static EntityQuery Query(World world)
    {
        return world.Query<Transform>().With<Brick>();
    }

    public static void CreateWall(World world, GpuTexture picture)
    {
        var size = new Vector2(Width, Height);
        var topLeft = new Vector2(ColumnCount * Width / -2f, Room.Inside.Maximum.Y - CeilingToWall);
        for (var row = 0; row < RowCount; row++)
        {
            var sprite = Sprite.Create(picture, new Vector2(row * Width, 0), size);
            for (var column = 0; column < ColumnCount; column++)
            {
                var topLeftToMiddle = new Vector2(column + 0.5f, -row - 0.5f) * size;
                _ = world.CreateEntity()
                    .Set(Transform.Create(topLeft + topLeftToMiddle) with { Depth = Depths.Bricks })
                    .Set(sprite)
                    .Add<Brick>();
            }
        }
    }
}
