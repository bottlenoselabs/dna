// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Arena
{
    public const float Width = 1280;
    public const float Height = 720;

    private const float WallThickness = 32;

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

        var middleOfWall = half - new Vector2(WallThickness / 2);
        var acrossSize = new Vector2(Width, WallThickness);
        var upSize = new Vector2(WallThickness, Height);
        CreateWall(world, pictures.Wall, new Vector2(0, -middleOfWall.Y), acrossSize);
        CreateWall(world, pictures.Wall, new Vector2(0, middleOfWall.Y), acrossSize);
        CreateWall(world, pictures.Wall, new Vector2(-middleOfWall.X, 0), upSize);
        CreateWall(world, pictures.Wall, new Vector2(middleOfWall.X, 0), upSize);
    }

    private static void CreateWall(
        World world,
        GpuTexture picture,
        Vector2 position,
        Vector2 size)
    {
        var transform = Transform2D.Create(position) with { Depth = Depths.Walls };
        var sprite = Sprite.Create(picture) with { Size = size };
        _ = world.CreateEntity().Set(transform).Set(sprite);
    }
}
