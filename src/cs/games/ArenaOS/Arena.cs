// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Arena
{
    private const float NearestStopDistance = 110;
    private const float UnitsBetweenStopDistances = 30;
    private const int StopDistanceCount = 4;
    private const int BackdropColumnAndRowCount = 256;
    private const int PillarColumnCount = 3;
    private const int ColumnsBetweenPillars = 12;
    private const float BackdropCameraShare = 0.6f;
    private const float PillarsCameraShare = 0.3f;
    private const float CollisionCellSize = 2 * Tiles.Size;
    private const float BorderSize = CollisionCellSize;

    public static void Create(
        World world,
        in Map map,
        in Images images,
        in AnimationClips clips,
        in CharacterClips characterClips,
        float stepSeconds)
    {
        var half = MapFunctions.GetSize(map) / 2;
        Maps.Add(world, map, -half, Tiles.Size);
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
        AddEnemies(world, map, images.Enemy);

        var wallTiles = CreateTileMap(images.TileSet, map.ColumnCount, map.RowCount);
        AddTiles(map, wallTiles);
        AddCollision(world, map);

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

        var tilesLeftOfArena = (BackdropColumnAndRowCount - map.ColumnCount) / 2;
        var tilesUnderArena = (BackdropColumnAndRowCount - map.RowCount) / 2;
        var bottomLeftOfBackdrop = -half - (new Vector2(tilesLeftOfArena, tilesUnderArena) * Tiles.Size);
        var walls = new Walls
        {
            Tiles = world.CreateEntity().Set(Transform.Create(-half) with { Depth = Depths.Walls }).Set(wallTiles)
        };
        world.Set(walls);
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

    public static void UpdateMap(World world)
    {
        ref readonly var map = ref world.Get<Map>();
        AddTiles(map, world.Get<Walls>().Tiles.Get<TileMap>());
        world.Get<Routes>().Destroy();
        world.Get<CollisionLevel>().Destroy();
        AddCollision(world, map);
        foreach (var table in world.Query<Chase>())
        {
            var chases = table.GetSpan<Chase>();
            for (var row = 0; row < chases.Length; row++)
            {
                chases[row].Surface = 0;
                chases[row].TargetSurface = 0;
                chases[row].Link = 0;
            }
        }

        CharacterFunctions.MoveOutOfWalls(world);
    }

    public static void Destroy(World world)
    {
        Maps.Destroy(world);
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

    private static void AddTiles(in Map map, in TileMap tiles)
    {
        for (var row = 0; row < map.RowCount; row++)
        {
            for (var column = 0; column < map.ColumnCount; column++)
            {
                tiles.SetTile(column, row, map.GetTile(column, row));
            }
        }
    }

    private static void AddCollision(World world, in Map map)
    {
        var half = MapFunctions.GetSize(map) / 2;
        var shapes = MapShapes.Create(map, -half, Tiles.Size);
        var blocks = ArrayDynamic.Create<Aabb>(Memory.Allocator);
        foreach (ref readonly var box in shapes.Boxes)
        {
            _ = blocks.Add(box);
        }

        AddBorder(blocks, half);
        world.Set(CollisionLevel.Create(blocks.AsSpan(), shapes.Slopes, CollisionCellSize).Value);
        world.Set(SurfaceFunctions.CreateRoutes(map));
        SurfaceFunctions.AddRoutes(
            world.Get<Routes>(),
            blocks.AsSpan(),
            shapes.Slopes,
            world.Get<CollisionLevel>());
        blocks.Destroy();
        shapes.Destroy();
    }

    private static void AddBorder(ArrayDynamic<Aabb> blocks, Vector2 half)
    {
        var acrossHalfSize = new Vector2(half.X + BorderSize, BorderSize / 2);
        var upHalfSize = new Vector2(BorderSize / 2, half.Y);
        var toMiddleOfBorder = half + new Vector2(BorderSize / 2);
        _ = blocks.Add(Aabb.Create(new Vector2(0, -toMiddleOfBorder.Y), acrossHalfSize));
        _ = blocks.Add(Aabb.Create(new Vector2(0, toMiddleOfBorder.Y), acrossHalfSize));
        _ = blocks.Add(Aabb.Create(new Vector2(-toMiddleOfBorder.X, 0), upHalfSize));
        _ = blocks.Add(Aabb.Create(new Vector2(toMiddleOfBorder.X, 0), upHalfSize));
    }

    private static void AddEnemies(
        World world,
        in Map map,
        GpuTexture image)
    {
        var enemyCount = 0;
        var chaserCount = 0;
        foreach (ref readonly var mapEntity in map.Entities)
        {
            var kind = map.GetKindName(mapEntity.Kind);
            if (kind.SequenceEqual(MapFunctions.Player))
            {
                continue;
            }

            var enemy = EnemyFunctions.Create(
                world,
                image,
                MapFunctions.GetPosition(map, mapEntity),
                (EnemyFunctions.StepsPerTurn / 2) + (enemyCount * EnemyFunctions.StepsPerTurn));
            enemyCount++;
            if (kind.SequenceEqual(MapFunctions.Chaser))
            {
                var stopDistance = NearestStopDistance + (chaserCount % StopDistanceCount * UnitsBetweenStopDistances);
                _ = enemy.Set(EnemyFunctions.CreateChase(stopDistance));
                chaserCount++;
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
