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

    public static void CreateFlash(
        World world,
        GpuTexture picture,
        Entity gunArm)
    {
        var transform = Transform.Create(new Vector2(GunMiddleToFlash, 0)) with { Depth = 1 };
        _ = Create(world, picture, transform, FlashFramesPerSecond).Add<ChildOf>(gunArm);
    }

    public static void CreateSpark(
        World world,
        GpuTexture picture,
        Vector2 position)
    {
        var transform = Transform.Create(position) with { Depth = Depths.Sparks };
        _ = Create(world, picture, transform, SparkFramesPerSecond);
    }

    public static void CreateSparkOnCharacter(
        World world,
        GpuTexture picture,
        Vector2 position,
        Entity character)
    {
        _ = Matrix3x2.Invert(character.Get<Transform>().Matrix, out var worldToCharacter);
        var transform = Transform.Create(Vector2.Transform(position, worldToCharacter)) with { Depth = Depths.Sparks };
        _ = Create(world, picture, transform, SparkFramesPerSecond).Add<ChildOf>(character);
    }

    private static Entity Create(
        World world,
        GpuTexture picture,
        in Transform transform,
        float framesPerSecond)
    {
        var firstFrame = Sprite.Create(picture, Vector2.Zero, new Vector2(CellSize));
        return world.CreateEntity()
            .Set(transform)
            .Set(firstFrame)
            .Set(SpriteAnimation.Create(firstFrame, FrameCount, framesPerSecond));
    }
}
