// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Arena
{
    private const int BackdropColumnAndRowCount = 256;
    private const int PillarColumnCount = 3;
    private const int ColumnsBetweenPillars = 12;
    private const float BackdropCameraShare = 0.6f;
    private const float PillarsCameraShare = 0.3f;
    private const float CollisionCellSize = 2 * Tiles.Size;
    private const float BorderSize = CollisionCellSize;
    private const int BorderCount = 4;

    public static bool TryCreate(
        ArenaName name,
        in Images images,
        in Sounds sounds,
        in AnimationClips clips,
        in CharacterClips characterClips,
        float stepSeconds,
        out World world)
    {
        world = default;
        if (!ArenaAssetFunctions.TryLoad(name, out var assets, out var map))
        {
            return false;
        }

        world = Create(
            assets,
            map,
            images,
            sounds,
            clips,
            characterClips,
            stepSeconds);
        return true;
    }

    public static void Restart(
        ref World world,
        in Images images,
        in Sounds sounds,
        in CharacterClips characterClips,
        float stepSeconds)
    {
        var assets = world.Get<ArenaAssets>();
        if (world.Get<Map>().HasUnsavedEdits || !ArenaAssetFunctions.TryReadMap(assets.Name, out var map))
        {
            world.Set(new Match { IsStarting = true });
            return;
        }

        var restarted = Create(
            assets,
            map,
            images,
            sounds,
            world.Get<AnimationClips>(),
            characterClips,
            stepSeconds);
        KeepScreenAndPlayers(restarted, world);
        GpuDevice.WaitIdle();
        DestroyWorld(world);
        world = restarted;
    }

    private static World Create(
        in ArenaAssets assets,
        in Map map,
        in Images images,
        in Sounds sounds,
        in AnimationClips clips,
        in CharacterClips characterClips,
        float stepSeconds)
    {
        var world = World.Create("Arena"u8);
        world.Set(assets);
        var tileSet = assets.TileSet;
        var half = MapFunctions.GetSize(map) / 2;
        Maps.Add(world, map);
        world.Set(characterClips);
        world.Set(new StepTime { Seconds = stepSeconds });
        world.Set(new BulletStorm { Count = BulletFunctions.MostInAStorm });
        var spriteImages = images.AddTo(world);
        world.Set(new Crowd { Image = spriteImages.Enemy });
        world.Set(new Camera { Size = CameraView.SmallestSize });
        var players = new Players { Image = spriteImages.Player };
        players.IsPlaying[0] = true;
        world.Set(players);
        world.Set(default(LocalPlayer));
        world.Set(default(CameraTarget));
        world.Set(default(Match));
        world.Set(default(SoundQueue));
        world.AddSystem(new NpcBehavior(world), SystemPhase.OnUpdate);
        world.AddSystem(new Chasing(world), SystemPhase.OnUpdate);
        world.AddSystem(new MoveCharacters(world, sounds.Jump), SystemPhase.OnUpdate);
        world.AddSystem(new Bullets(world), SystemPhase.OnUpdate);
        world.AddSystem(new Shooting(world, spriteImages, sounds.Shot), SystemPhase.OnUpdate);
        world.AddSystem(new Storming(world, spriteImages.Bullet), SystemPhase.OnUpdate);
        world.AddSystem(new Crowding(world), SystemPhase.OnUpdate);
        world.AddSystem(default(Joining), SystemPhase.OnUpdate);
        world.AddSystem(new NpcSpawn(world), SystemPhase.OnUpdate);
        world.AddSystem(new AnimateCharacters(world), SystemPhase.OnUpdate);
        world.AddSystem(new Effects(world), SystemPhase.OnUpdate);
        Collision.AddSystems(world);
        world.AddSystem(new BulletHits(spriteImages, sounds), SystemPhase.PostUpdate);
        world.AddSystem(new Matches(world), SystemPhase.PostUpdate);
        Animation.AddSystems(
            world,
            clips,
            stepSeconds);
        Particles.AddSystems(world, stepSeconds);
        Transforms.AddSystems(world);
        EnemyFunctions.MatchMap(world);

        var wallTiles = CreateTileMap(tileSet, map.ColumnCount, map.RowCount);
        AddTiles(map, wallTiles);
        AddCollision(world, map);

        var backdrop = CreateTileMap(tileSet, BackdropColumnAndRowCount, BackdropColumnAndRowCount);
        var pillars = CreateTileMap(tileSet, BackdropColumnAndRowCount, BackdropColumnAndRowCount);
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
        PlayerFunctions.JoinAndLeave(world);
        world.Get<CameraTarget>().Entity = PlayerFunctions.FindLocal(world);
        return world;
    }

    public static void Change(
        ref World world,
        ArenaName name,
        in Images images,
        in Sounds sounds,
        in CharacterClips characterClips,
        float stepSeconds)
    {
        if (HasUnsavedEdits(world))
        {
            return;
        }

        var isCreated = TryCreate(
            name,
            images,
            sounds,
            world.Get<AnimationClips>(),
            characterClips,
            stepSeconds,
            out var changed);
        if (!isCreated)
        {
            return;
        }

        KeepScreenAndPlayers(changed, world);
        GpuDevice.WaitIdle();
        Destroy(world);
        world = changed;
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
        if (MapFunctions.HasWhatTheArenaNeeds(map))
        {
            CharacterFunctions.MovePlayersToStart(world);
            EnemyFunctions.MatchMap(world);
        }

        Animation.Pose(world);
    }

    public static void Destroy(World world)
    {
        var assets = world.Get<ArenaAssets>();
        DestroyWorld(world);
        ArenaAssetFunctions.Destroy(assets);
    }

    private static bool HasUnsavedEdits(World world)
    {
        var hasUnsavedEdits = world.Get<Map>().HasUnsavedEdits;
        if (hasUnsavedEdits)
        {
            Log.Warning("The arena didn't change, because its map has edits that aren't saved. Save or undo them first."u8);
        }

        return hasUnsavedEdits;
    }

    private static void DestroyWorld(World world)
    {
        Maps.Destroy(world);
        world.Get<Routes>().Destroy();
        world.Get<CollisionLevel>().Destroy();
        foreach (var table in world.Query<TileMap>())
        {
            var tileMaps = table.GetSpan<TileMap>();
            for (var i = 0; i < tileMaps.Length; i++)
            {
                tileMaps[i].Destroy();
            }
        }

        world.Destroy();
    }

    private static void KeepScreenAndPlayers(World world, World lastWorld)
    {
        world.Get<Camera>().Size = lastWorld.Get<Camera>().Size;
        world.Get<Players>().IsPlaying = lastWorld.Get<Players>().IsPlaying;
        world.Get<LocalPlayer>() = lastWorld.Get<LocalPlayer>();
        PlayerFunctions.JoinAndLeave(world);
        world.Progress();
        world.Get<CameraTarget>().Entity = PlayerFunctions.FindLocal(world);
        CameraView.Follow(world, 1);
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
        var blocks = Memory.LocalStack.CreateArrayBounded<Aabb>(shapes.Boxes.Length + BorderCount);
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

    private static void AddBorder(ArrayBounded<Aabb> blocks, Vector2 half)
    {
        var acrossHalfSize = new Vector2(half.X + BorderSize, BorderSize / 2);
        var upHalfSize = new Vector2(BorderSize / 2, half.Y);
        var toMiddleOfBorder = half + new Vector2(BorderSize / 2);
        _ = blocks.Add(Aabb.Create(new Vector2(0, -toMiddleOfBorder.Y), acrossHalfSize));
        _ = blocks.Add(Aabb.Create(new Vector2(0, toMiddleOfBorder.Y), acrossHalfSize));
        _ = blocks.Add(Aabb.Create(new Vector2(-toMiddleOfBorder.X, 0), upHalfSize));
        _ = blocks.Add(Aabb.Create(new Vector2(toMiddleOfBorder.X, 0), upHalfSize));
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
