// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal static class EffectFunctions
{
    public const int FrameCount = 8;

    private const float FramesPerSecond = 30;

    public static void CreateTrail(
        World world,
        GpuTexture picture,
        Vector2 position)
    {
        var transform = Transform.Create(position) with { Depth = Depths.Trail };
        Create(world, picture, transform);
    }

    public static void CreateFlash(
        World world,
        GpuTexture picture,
        Vector2 position)
    {
        var transform = Transform.Create(position) with { Depth = Depths.Flashes };
        Create(world, picture, transform);
    }

    private static void Create(
        World world,
        GpuTexture picture,
        in Transform transform)
    {
        var frameSize = new Vector2((float)picture.Width / FrameCount, picture.Height);
        var firstFrame = Sprite.Create(picture, Vector2.Zero, frameSize) with { Blend = GpuBlend.Alpha };
        _ = world.CreateEntity()
            .Set(transform)
            .Set(firstFrame)
            .Set(SpriteAnimation.Create(firstFrame, FrameCount, FramesPerSecond));
    }
}
