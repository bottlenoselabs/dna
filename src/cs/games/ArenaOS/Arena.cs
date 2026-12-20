// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Arena
{
    public const float Width = ColumnCount * Tiles.Size;
    public const float Height = RowCount * Tiles.Size;

    private const int ColumnCount = 80;
    private const int RowCount = 45;
    private const int WallTileCount = 2;
    private const int BackdropColumnAndRowCount = 256;
    private const float WallThickness = WallTileCount * Tiles.Size;

    public static readonly Vector2 StartPosition = new(-320, 0);

    public static void Create(World world, in Pictures pictures)
    {
        var half = new Vector2(Width, Height) / 2;
        var inside = half - new Vector2(WallThickness);
        var walls = new Walls
        {
            Minimum = -inside,
            Maximum = inside
        };
        world.Set(walls);
        world.Set(default(StepTime));
        world.Set(default(BulletStorm));
        world.AddSystem(new Running(world), SystemPhase.OnUpdate);
        world.AddSystem(new Shooting(world, pictures.Bullet), SystemPhase.OnUpdate);
        world.AddSystem(new Storming(world, pictures.Bullet), SystemPhase.OnUpdate);
        world.AddSystem(new Flying(world), SystemPhase.OnUpdate);
        Transforms2D.AddSystems(world);

        var wallTiles = CreateTileMap(pictures.TileSet, ColumnCount, RowCount);
        for (var row = 0; row < RowCount; row++)
        {
            for (var column = 0; column < ColumnCount; column++)
            {
                var isInASideWall = column < WallTileCount || column >= ColumnCount - WallTileCount;
                var isInTheFloorOrTheCeiling = row < WallTileCount || row >= RowCount - WallTileCount;
                wallTiles.SetTile(column, row, isInASideWall || isInTheFloorOrTheCeiling ? Tiles.Wall : 0);
            }
        }

        var backdrop = CreateTileMap(pictures.TileSet, BackdropColumnAndRowCount, BackdropColumnAndRowCount);
        for (var row = 0; row < BackdropColumnAndRowCount; row++)
        {
            for (var column = 0; column < BackdropColumnAndRowCount; column++)
            {
                backdrop.SetTile(column, row, Tiles.Backdrop);
            }
        }

        var tilesLeftOfArena = (BackdropColumnAndRowCount - ColumnCount) / 2;
        var tilesUnderArena = (BackdropColumnAndRowCount - RowCount) / 2;
        var bottomLeftOfBackdrop = -half - (new Vector2(tilesLeftOfArena, tilesUnderArena) * Tiles.Size);
        _ = world.CreateEntity().Set(Transform2D.Create(-half) with { Depth = Depths.Walls }).Set(wallTiles);
        _ = world.CreateEntity().Set(Transform2D.Create(bottomLeftOfBackdrop) with { Depth = Depths.Backdrop }).Set(backdrop);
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

    private static TileMap CreateTileMap(
        GpuTexture tileSet,
        int columnCount,
        int rowCount)
    {
        var options = new TileMapOptions
        {
            ColumnCount = columnCount,
            RowCount = rowCount,
            TileSet = tileSet,
            TileSetColumnCount = Tiles.Count,
            TileSetRowCount = 1
        };
        return TileMap.Create(options).Value;
    }
}
