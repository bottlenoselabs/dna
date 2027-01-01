// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class EffectFunctions
{
    public const int CellSize = 16;
    public const int FrameCount = 4;

    private const float FlashFramesPerSecond = 60;
    private const float SparkFramesPerSecond = 30;
    private const float GunMiddleToFlash = 17;
    private const float GlowStrength = 2;
    private const int ChipCount = 6;
    private const int SmokePuffCount = 2;

    public static void CreateFlash(
        World world,
        SpriteImage image,
        Entity gunArm)
    {
        var transform = Transform.Create(new Vector2(GunMiddleToFlash, 0)) with { Depth = 1 };
        _ = Create(world, image, transform, FlashFramesPerSecond).Add<ChildOf>(gunArm);
    }

    public static void CreateSpark(
        World world,
        SpriteImage image,
        Vector2 position)
    {
        var transform = Transform.Create(position) with { Depth = Depths.Sparks };
        _ = Create(world, image, transform, SparkFramesPerSecond);
    }

    public static void CreateSparkOnCharacter(
        World world,
        SpriteImage image,
        Vector2 position,
        Entity character)
    {
        _ = Matrix3x2.Invert(character.Get<Transform>().Matrix, out var worldToCharacter);
        var transform = Transform.Create(Vector2.Transform(position, worldToCharacter)) with { Depth = Depths.Sparks };
        _ = Create(world, image, transform, SparkFramesPerSecond).Add<ChildOf>(character);
    }

    public static void EmitChips(
        World world,
        SpriteImage image,
        Vector2 position,
        Vector2 direction)
    {
        var burst = new ParticleBurst
        {
            Sprite = Sprite.Create(image),
            Count = ChipCount,
            Depth = Depths.Chips,
            Position = position,
            Direction = direction,
            SpreadRadians = MathF.PI * 2 / 3,
            SlowestUnitsPerSecond = 80,
            FastestUnitsPerSecond = 260,
            UnitsPerSecondSquared = new Vector2(0, -900),
            MostRadiansPerSecond = 12,
            ShortestSeconds = 0.3f,
            LongestSeconds = 0.6f
        };
        Particles.Emit(world, burst);
    }

    public static void EmitSmoke(
        World world,
        SpriteImage image,
        Vector2 position,
        Vector2 direction)
    {
        var burst = new ParticleBurst
        {
            Sprite = Sprite.Create(image, Vector2.Zero, new Vector2(CellSize)),
            FrameCount = FrameCount,
            Count = SmokePuffCount,
            Depth = Depths.Smoke,
            Position = position,
            Direction = direction,
            SpreadRadians = MathF.PI / 3,
            SlowestUnitsPerSecond = 15,
            FastestUnitsPerSecond = 60,
            UnitsPerSecondSquared = new Vector2(0, 90),
            ShortestSeconds = 0.3f,
            LongestSeconds = 0.6f
        };
        Particles.Emit(world, burst);
    }

    private static Entity Create(
        World world,
        SpriteImage image,
        in Transform transform,
        float framesPerSecond)
    {
        var firstFrame = Sprite.Create(image, Vector2.Zero, new Vector2(CellSize)) with { Blend = GpuBlend.Add };
        var kind = default(EntityKind)
            .With<Transform>()
            .With<WorldTransform>()
            .With<Sprite>()
            .With<Glow>()
            .With<SpriteAnimation>();
        return world.CreateEntity(kind)
            .Set(transform)
            .Set(firstFrame)
            .Set(new Glow { Strength = GlowStrength })
            .Set(SpriteAnimation.Create(firstFrame, FrameCount, framesPerSecond));
    }
}
