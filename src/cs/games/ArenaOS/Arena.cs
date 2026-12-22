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
    private const int BlockCount = 14;
    private const int SlopeCount = 4;
    private const int EnemyCount = 6;
    private const int ChasingEnemyCount = 4;
    private const float NearestStopDistance = 110;
    private const float UnitsBetweenStopDistances = 30;
    private const int BackdropColumnAndRowCount = 256;
    private const int PillarColumnCount = 3;
    private const int ColumnsBetweenPillars = 12;
    private const float BackdropCameraShare = 0.6f;
    private const float PillarsCameraShare = 0.3f;
    private const float CollisionCellSize = 2 * Tiles.Size;

    public static readonly Vector2 StartPosition = new(-320, 0);

    public static void Create(
        World world,
        in Images images,
        in AnimationClips clips,
        in CharacterClips characterClips,
        float stepSeconds)
    {
        var half = new Vector2(Width, Height) / 2;
        world.Set(characterClips);
        world.Set(default(StepTime));
        world.Set(new BulletStorm { Count = BulletFunctions.MostInAStorm });
        world.Set(default(Crowd));
        world.Set(new Camera { Size = CameraView.SmallestSize });
        world.Set(default(CameraTarget));
        world.AddSystem(new NpcBehavior(world), SystemPhase.OnUpdate);
        world.AddSystem(new Chasing(world), SystemPhase.OnUpdate);
        world.AddSystem(new MoveCharacters(world), SystemPhase.OnUpdate);
        world.AddSystem(new Bullets(world), SystemPhase.OnUpdate);
        world.AddSystem(new Shooting(world, images.Bullet, images.Flash, images.Smoke), SystemPhase.OnUpdate);
        world.AddSystem(new Storming(world, images.Bullet), SystemPhase.OnUpdate);
        world.AddSystem(new Crowding(world, images.Enemy), SystemPhase.OnUpdate);
        world.AddSystem(new NpcSpawn(world), SystemPhase.OnUpdate);
        world.AddSystem(new AnimateCharacters(world), SystemPhase.OnUpdate);
        world.AddSystem(new Effects(world), SystemPhase.OnUpdate);
        Collision.AddSystems(world);
        world.AddSystem(new BulletHits(images.Spark, images.Chip), SystemPhase.PostUpdate);
        Animation.AddSystems(
            world,
            clips,
            stepSeconds);
        Particles.AddSystems(world, stepSeconds);
        Transforms.AddSystems(world);
        world.AddSystem(default(CameraFollowing), SystemPhase.OnStore);
        AddEnemies(world, images.Enemy);

        var wallTiles = CreateTileMap(images.TileSet, ColumnCount, RowCount);
        AddBlocks(world, wallTiles);

        var backdrop = CreateTileMap(images.TileSet, BackdropColumnAndRowCount, BackdropColumnAndRowCount);
        var pillars = CreateTileMap(images.TileSet, BackdropColumnAndRowCount, BackdropColumnAndRowCount);
        for (var row = 0; row < BackdropColumnAndRowCount; row++)
        {
            for (var column = 0; column < BackdropColumnAndRowCount; column++)
            {
                backdrop.SetTile(column, row, Tiles.Backdrop);
                if (column % ColumnsBetweenPillars < PillarColumnCount)
                {
                    pillars.SetTile(column, row, Tiles.Pillar);
                }
            }
        }

        var tilesLeftOfArena = (BackdropColumnAndRowCount - ColumnCount) / 2;
        var tilesUnderArena = (BackdropColumnAndRowCount - RowCount) / 2;
        var bottomLeftOfBackdrop = -half - (new Vector2(tilesLeftOfArena, tilesUnderArena) * Tiles.Size);
        _ = world.CreateEntity().Set(Transform.Create(-half) with { Depth = Depths.Walls }).Set(wallTiles);
        var behindTheArena = Transform.Create(bottomLeftOfBackdrop);
        _ = world.CreateEntity()
            .Set(behindTheArena with { Depth = Depths.Backdrop })
            .Set(new Parallax { CameraShare = BackdropCameraShare })
            .Set(backdrop);
        _ = world.CreateEntity()
            .Set(behindTheArena with { Depth = Depths.Pillars })
            .Set(new Parallax { CameraShare = PillarsCameraShare })
            .Set(pillars);
    }

    public static void Destroy(World world)
    {
        world.Get<Routes>().Destroy();
        world.Get<CollisionLevel>().Destroy();
        world.Get<AnimationClips>().Destroy();
        foreach (var table in world.Query<TileMap>())
        {
            var tileMaps = table.GetSpan<TileMap>();
            for (var i = 0; i < tileMaps.Length; i++)
            {
                tileMaps[i].Destroy();
            }
        }
    }

    private static void AddBlocks(World world, in TileMap tiles)
    {
        var rowCountBetweenFloorAndCeiling = RowCount - (2 * WallTileCount);
        Span<Aabb> blocks = stackalloc Aabb[BlockCount];
        blocks[0] = AddBlock(tiles, column: 0, row: 0, columnCount: ColumnCount, rowCount: WallTileCount);
        blocks[1] = AddBlock(tiles, column: 0, row: RowCount - WallTileCount, columnCount: ColumnCount, rowCount: WallTileCount);
        blocks[2] = AddBlock(tiles, column: 0, row: WallTileCount, columnCount: WallTileCount, rowCount: rowCountBetweenFloorAndCeiling);
        blocks[3] = AddBlock(tiles, column: ColumnCount - WallTileCount, row: WallTileCount, columnCount: WallTileCount, rowCount: rowCountBetweenFloorAndCeiling);
        blocks[4] = AddBlock(tiles, column: 26, row: 2, columnCount: 2, rowCount: 4);
        blocks[5] = AddBlock(tiles, column: 52, row: 2, columnCount: 2, rowCount: 4);
        blocks[6] = AddBlock(tiles, column: 8, row: 8, columnCount: 14, rowCount: 1);
        blocks[7] = AddBlock(tiles, column: 58, row: 8, columnCount: 14, rowCount: 1);
        blocks[8] = AddBlock(tiles, column: 30, row: 14, columnCount: 20, rowCount: 1);
        blocks[9] = AddBlock(tiles, column: 12, row: 20, columnCount: 14, rowCount: 1);
        blocks[10] = AddBlock(tiles, column: 54, row: 20, columnCount: 14, rowCount: 1);
        blocks[11] = AddBlock(tiles, column: 32, row: 27, columnCount: 16, rowCount: 1);
        blocks[12] = AddBlock(tiles, column: 12, row: 2, columnCount: 6, rowCount: 2);
        blocks[13] = AddBlock(tiles, column: 62, row: 2, columnCount: 6, rowCount: 2);
        Span<Slope> slopes = stackalloc Slope[SlopeCount];
        slopes[0] = AddSlope(tiles, column: 8, row: 2, columnCount: 4, rowCount: 2, isRisingRight: true);
        slopes[1] = AddSlope(tiles, column: 18, row: 2, columnCount: 2, rowCount: 2, isRisingRight: false);
        slopes[2] = AddSlope(tiles, column: 60, row: 2, columnCount: 2, rowCount: 2, isRisingRight: true);
        slopes[3] = AddSlope(tiles, column: 68, row: 2, columnCount: 4, rowCount: 2, isRisingRight: false);
        world.Set(CollisionLevel.Create(blocks, slopes, CollisionCellSize).Value);
        world.Set(SurfaceFunctions.CreateRoutes());
        SurfaceFunctions.AddRoutes(
            world.Get<Routes>(),
            blocks,
            slopes,
            world.Get<CollisionLevel>());
    }

    private static void AddEnemies(World world, GpuTexture image)
    {
        Span<Vector2> columnsAndRows = stackalloc Vector2[EnemyCount];
        columnsAndRows[0] = new Vector2(40, 2);
        columnsAndRows[1] = new Vector2(15, 9);
        columnsAndRows[2] = new Vector2(65, 9);
        columnsAndRows[3] = new Vector2(40, 15);
        columnsAndRows[4] = new Vector2(61, 21);
        columnsAndRows[5] = new Vector2(40, 28);
        var half = new Vector2(Width, Height) / 2;
        var tileToStanding = new Vector2(0, CharacterFunctions.HalfSize.Y) - half;
        for (var i = 0; i < EnemyCount; i++)
        {
            var enemy = EnemyFunctions.Create(
                world,
                image,
                (columnsAndRows[i] * Tiles.Size) + tileToStanding,
                (EnemyFunctions.StepsPerTurn / 2) + (i * EnemyFunctions.StepsPerTurn));
            if (i < ChasingEnemyCount)
            {
                _ = enemy.Set(EnemyFunctions.CreateChase(NearestStopDistance + (i * UnitsBetweenStopDistances)));
            }
        }
    }

    private static Aabb AddBlock(
        in TileMap tiles,
        int column,
        int row,
        int columnCount,
        int rowCount)
    {
        for (var rowOfBlock = row; rowOfBlock < row + rowCount; rowOfBlock++)
        {
            for (var columnOfBlock = column; columnOfBlock < column + columnCount; columnOfBlock++)
            {
                tiles.SetTile(columnOfBlock, rowOfBlock, Tiles.Wall);
            }
        }

        var half = new Vector2(Width, Height) / 2;
        var bottomLeft = (new Vector2(column, row) * Tiles.Size) - half;
        return new Aabb
        {
            Minimum = bottomLeft,
            Maximum = bottomLeft + (new Vector2(columnCount, rowCount) * Tiles.Size)
        };
    }

    private static Slope AddSlope(
        in TileMap tiles,
        int column,
        int row,
        int columnCount,
        int rowCount,
        bool isRisingRight)
    {
        var isGentle = columnCount == 2 * rowCount;
        for (var columnInSlope = 0; columnInSlope < columnCount; columnInSlope++)
        {
            var columnFromTheLowEnd = isRisingRight ? columnInSlope : columnCount - 1 - columnInSlope;
            var surfaceRow = isGentle ? columnFromTheLowEnd / 2 : columnFromTheLowEnd;
            for (var rowInSlope = 0; rowInSlope < surfaceRow; rowInSlope++)
            {
                tiles.SetTile(column + columnInSlope, row + rowInSlope, Tiles.Wall);
            }

            tiles.SetTile(column + columnInSlope, row + surfaceRow, GetSlopeTile(isGentle, isRisingRight, columnFromTheLowEnd));
        }

        var half = new Vector2(Width, Height) / 2;
        var bottomLeft = (new Vector2(column, row) * Tiles.Size) - half;
        var box = new Aabb
        {
            Minimum = bottomLeft,
            Maximum = bottomLeft + (new Vector2(columnCount, rowCount) * Tiles.Size)
        };
        return new Slope
        {
            Box = box,
            IsRisingRight = isRisingRight
        };
    }

    private static int GetSlopeTile(
        bool isGentle,
        bool isRisingRight,
        int columnFromTheLowEnd)
    {
        if (!isGentle)
        {
            return isRisingRight ? Tiles.SteepRisingRight : Tiles.SteepRisingLeft;
        }

        var isHigh = columnFromTheLowEnd % 2 == 1;
        if (isRisingRight)
        {
            return isHigh ? Tiles.GentleRisingRightHigh : Tiles.GentleRisingRightLow;
        }

        return isHigh ? Tiles.GentleRisingLeftHigh : Tiles.GentleRisingLeftLow;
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
