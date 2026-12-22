// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class CharacterFunctions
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

    public static Entity CreatePlayer(
        World world,
        GpuTexture image,
        Vector2 position)
    {
        var character = new Character
        {
            RunUnitsPerSecond = RunUnitsPerSecond,
            JumpUnitsPerSecond = JumpUnitsPerSecond,
            FullHealth = FullHealth
        };
        return Create(
            world,
            image,
            position,
            character,
            GunFunctions.CreateRifle()).Add<Player>();
    }

    public static Entity Create(
        World world,
        GpuTexture image,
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
            StartPosition = position,
            Health = values.FullHealth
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
