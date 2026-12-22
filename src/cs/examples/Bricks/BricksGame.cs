// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal struct BricksGame : IGame
{
    private const int StepsPerSecond = 60;

    private static readonly Vector4 BackgroundColor = new(0.004f, 0.005f, 0.01f, 1);

    public static int Run()
    {
        var rendererResult = Renderer.Create(GpuFormat.Bgra8Srgb);
        if (rendererResult.IsError)
        {
            Log.Error("The bricks couldn't be drawn: {0}"u8, rendererResult.Error);
            return 1;
        }

        var renderer = rendererResult.Value;
        var images = Images.Create();
        var world = World.Create("Bricks"u8);
        Room.Create(world, images.Get(Image.Tiles));
        var clock = new GameClock(StepsPerSecond);
        var bat = BatFunctions.Create(world, images.Get(Image.Bat));
        var ball = BallFunctions.Create(world, images);
        AddSystems(
            world,
            bat,
            ball,
            images,
            clock.StepSeconds);
        var bricks = BrickFunctions.Query(world);
        var playerInput = default(PlayerInput);
        var imageSize = Vector2.One;
        var camera = new Camera { Size = new Vector2(Room.Width, Room.Height) };

        while (TryBeginFrame(ref playerInput, out var frame))
        {
            world.Set(playerInput.GetControls(camera, imageSize));
            clock.Advance(frame.ElapsedTime);
            while (clock.TryStep())
            {
                world.Progress();
            }

            frame.AddToStateHash(clock.StepCount);
            frame.AddToStateHash(bat.Get<Transform>());
            frame.AddToStateHash(ball.Get<Transform>());
            frame.AddToStateHash(ball.Get<Ball>().UnitsPerSecond);
            frame.AddToStateHash(bricks.Count);

            var commands = frame.Commands;
            images.CopyOnce(commands);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                imageSize = new Vector2(renderTarget.Width, renderTarget.Height);
                var unitsPerPixel = Math.Max(Room.Width / imageSize.X, Room.Height / imageSize.Y);
                camera.Size = imageSize * unitsPerPixel;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = BackgroundColor,
                    DepthTarget = renderer.GetDepthTarget(renderTarget)
                };
                commands.BeginRenderPass(renderPass);
                renderer.Draw(commands, world, camera);
                commands.EndRenderPass();
            }

            frame.End();
        }

        GpuDevice.WaitIdle();
        Room.Destroy(world);
        world.Get<AnimationClips>().Destroy();
        world.Destroy();
        images.Destroy();
        renderer.Destroy();
        return 0;
    }

    private static bool TryBeginFrame(ref PlayerInput playerInput, out GameFrame frame)
    {
        if (!Game.BeginFrame(out frame))
        {
            return false;
        }

        while (Input.PollEvent(out var inputEvent))
        {
            if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
            {
                return false;
            }

            playerInput.Handle(inputEvent);
        }

        return true;
    }

    private static void AddSystems(
        World world,
        Entity bat,
        Entity ball,
        in Images images,
        float stepSeconds)
    {
        world.Set(new StepTime { Seconds = stepSeconds });
        world.Set(default(Controls));
        world.AddSystem(new Building(world, ball, images.Get(Image.Bricks)), SystemPhase.OnUpdate);
        world.AddSystem(new MoveBat(bat), SystemPhase.OnUpdate);
        world.AddSystem(new MoveBall(world, bat, ball, images), SystemPhase.OnUpdate);
        world.AddSystem(new Effects(world), SystemPhase.OnUpdate);
        Animation.AddSystems(world, AnimationClips.Create(), stepSeconds);
        Transforms.AddSystems(world);
    }
}
