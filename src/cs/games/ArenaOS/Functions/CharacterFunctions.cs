// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

public static class CharacterFunctions
{
    public const int Width = 28;
    public const int Height = 48;
    public const int CountInACrowd = 64;

    public const float GravityUnitsPerSecondSquared = 2200;
    public const float JumpUnitsPerSecond = 780;
    public const int FullHealth = 5;

    private const float RunUnitsPerSecond = 340;

    public static readonly Vector2 HalfSize = new Vector2(Width, Height) / 2;

    public static EntityQuery Query(World world)
    {
        return world.Query<Character, Transform, Velocity>();
    }

    internal static Entity CreatePlayer(
        World world,
        SpriteImage image,
        Vector2 position,
        int index,
        int health)
    {
        var character = new Character
        {
            RunUnitsPerSecond = RunUnitsPerSecond,
            JumpUnitsPerSecond = JumpUnitsPerSecond,
            FullHealth = FullHealth,
            Health = health
        };
        return Create(
            world,
            image,
            position,
            character,
            GunFunctions.CreateRifle()).Set(new Player { Index = index });
    }

    internal static Entity Create(
        World world,
        SpriteImage image,
        Vector2 position,
        in Character values,
        in Gun gun)
    {
        var transform = Transform.Create(position) with { Depth = Depths.Characters };
        var entity = world.CreateEntity();
        var character = values with
        {
            GunArm = Parts.Create(world, entity, image),
            AimDirection = Vector2.UnitX,
            Across = Vector2.UnitX,
            StartPosition = position
        };
        var box = new CollisionBox { Box = Aabb.Create(Vector2.Zero, HalfSize) };
        var playing = AnimationPlaying.Create(world.Get<CharacterClips>().Idle);
        return entity
            .Set(transform)
            .Set(playing)
            .Set(character)
            .Set(gun)
            .Set(box)
            .Set(default(Controls))
            .Set(default(Velocity));
    }

    public static ArrayBounded<Aabb> CreateKeptClear(World world)
    {
        var query = Query(world);
        var keptClear = Memory.LocalStack.CreateArrayBounded<Aabb>(query.Count * 2);
        foreach (var table in query)
        {
            ReadOnlySpan<Character> characters = table.GetSpan<Character>();
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            for (var row = 0; row < characters.Length; row++)
            {
                var across = Vector2.Abs(characters[row].Across);
                var halfSize = (across * HalfSize.X) + (new Vector2(across.Y, across.X) * HalfSize.Y);
                _ = keptClear.Add(Aabb.Create(transforms[row].Matrix.Translation, halfSize));
                _ = keptClear.Add(Aabb.Create(characters[row].StartPosition, HalfSize));
            }
        }

        return keptClear;
    }

    public static void MoveOutOfWalls(World world)
    {
        ref readonly var level = ref world.Get<CollisionLevel>();
        var top = MapFunctions.GetSize(world.Get<Map>()).Y / 2;
        foreach (var table in Query(world))
        {
            var characters = table.GetSpan<Character>();
            var transforms = table.GetSpan<Transform>();
            for (var row = 0; row < characters.Length; row++)
            {
                ref var character = ref characters[row];
                var position = transforms[row].Matrix.Translation;
                if (!level.OverlapsBox(position, HalfSize, character.Across))
                {
                    continue;
                }

                while (position.Y < top && level.OverlapsBox(position, HalfSize, Vector2.UnitX))
                {
                    position.Y += Tiles.Size;
                }

                character.Across = Vector2.UnitX;
                character.GroundNormal = Vector2.Zero;
                transforms[row].Matrix = GetMatrix(position.Y < top ? position : character.StartPosition, character);
            }
        }
    }

    public static void MovePlayersToStart(World world)
    {
        var playerTables = Query(world).With<Player>();
        foreach (var table in playerTables)
        {
            ReadOnlySpan<Player> players = table.GetSpan<Player>();
            var characters = table.GetSpan<Character>();
            var transforms = table.GetSpan<Transform>();
            var velocities = table.GetSpan<Velocity>();
            for (var row = 0; row < characters.Length; row++)
            {
                ref var character = ref characters[row];
                var start = PlayerFunctions.GetStart(world, players[row].Index);
                if (character.StartPosition == start)
                {
                    continue;
                }

                character.StartPosition = start;
                character.Across = Vector2.UnitX;
                character.GroundNormal = Vector2.Zero;
                transforms[row].Matrix = GetMatrix(start, character);
                velocities[row].UnitsPerSecond = Vector2.Zero;
            }
        }
    }

    public static Matrix3x2 GetMatrix(Vector2 position, in Character character)
    {
        var facing = character.AimDirection.X < 0 ? -1 : 1;
        var across = character.Across;
        return new Matrix3x2(
            facing * across.X,
            facing * across.Y,
            -across.Y,
            across.X,
            position.X,
            position.Y);
    }
}
