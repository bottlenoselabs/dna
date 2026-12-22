// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal static class Room
{
    public const float Width = ColumnCount * TileSize;
    public const float Height = RowCount * TileSize;
    public const int TileSize = 16;
    public const int TileCount = 2;

    private const int ColumnCount = 20;
    private const int RowCount = 15;
    private const int BackdropTile = 1;
    private const int WallTile = 2;

    public static Aabb Inside
    {
        get
        {
            var half = new Vector2(Width, Height) / 2;
            return new Aabb
            {
                Minimum = new Vector2(TileSize - half.X, -half.Y),
                Maximum = half - new Vector2(TileSize)
            };
        }
    }

    public static void Create(World world, GpuTexture tileSet)
    {
        var options = new TileMapOptions
        {
            ColumnCount = ColumnCount,
            RowCount = RowCount,
            TileSet = tileSet,
            TileSetColumnCount = TileCount,
            TileSetRowCount = 1
        };
        var tiles = TileMap.Create(options).Value;

        for (var row = 0; row < RowCount; row++)
        {
            for (var column = 0; column < ColumnCount; column++)
            {
                var isWall = column is 0 or ColumnCount - 1 || row == RowCount - 1;
                tiles.SetTile(column, row, isWall ? WallTile : BackdropTile);
            }
        }

        var bottomLeft = new Vector2(Width, Height) / -2;
        _ = world.CreateEntity().Set(Transform.Create(bottomLeft) with { Depth = Depths.Room }).Set(tiles);
    }

    public static void Destroy(World world)
    {
        foreach (var table in world.Query<TileMap>())
        {
            var tileMaps = table.GetSpan<TileMap>();
            for (var i = 0; i < tileMaps.Length; i++)
            {
                tileMaps[i].Destroy();
            }
        }
    }
}
