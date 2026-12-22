// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct ArenaOSGame : IGame
{
    private const int StepsPerSecond = 60;

    private static readonly Vector4 BackgroundColor = new(0.007f, 0.009f, 0.016f, 1);

    public static int Run()
    {
        var editorResult = Plugin.Load<EditorPlugin>();
        if (editorResult.IsError)
        {
            Log.Error("The in-game editor couldn't start: {0}"u8, editorResult.Error);
            return 1;
        }

        var editor = editorResult.Value;
        var uiResult = Ui.Initialize(GpuFormat.Bgra8Srgb);
        var debugDrawResult = DebugDraw.Initialize(GpuFormat.Bgra8Srgb);
        var rendererResult = Renderer.Create(GpuFormat.Bgra8Srgb);
        if (uiResult.IsError || debugDrawResult.IsError || rendererResult.IsError)
        {
            var error = uiResult.IsError ? uiResult.Error : debugDrawResult.IsError ? debugDrawResult.Error : rendererResult.Error;
            Log.Error("The arena couldn't be drawn: {0}"u8, error);
            editor.Destroy();
            return 1;
        }

        var renderer = rendererResult.Value;
        var clips = AnimationClips.Create();
        var characterClips = CharacterClipFunctions.Read(clips);
        if (characterClips.IsError)
        {
            Log.Error("The characters couldn't be animated: {0}"u8, characterClips.Error);
            clips.Destroy();
            renderer.Destroy();
            editor.Destroy();
            return 1;
        }

        var pictures = Pictures.Create();
        var world = World.Create("Arena"u8);
        var clock = new GameClock(StepsPerSecond);
        Arena.Create(
            world,
            pictures,
            clips,
            characterClips.Value,
            clock.StepSeconds);
        var player = CharacterFunctions.Create(world, pictures.Character, Arena.StartPosition);
        var bullets = BulletFunctions.Query(world);
        var characters = CharacterFunctions.Query(world);
        var playerInput = default(PlayerInput);
        var gameArea = new GpuViewport { Size = Vector2.One };
        var camera = new Camera { Size = new Vector2(Arena.Height) };

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                var isForUi = editor.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent);
                if (!isForUi && inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    Destroy(
                        ref world,
                        ref pictures,
                        ref renderer,
                        ref editor);
                    return 0;
                }

                playerInput.Handle(inputEvent, isForUi);
            }

            Animation.ReloadClips(world);
            player.Get<Controls>() = playerInput.GetControls(camera, gameArea);
            clock.Advance(frame.ElapsedTime);
            world.Get<StepTime>().Seconds = clock.StepSeconds;
            while (clock.TryStep())
            {
                world.Progress();
            }

            AddToStateHash(
                frame,
                clock,
                bullets,
                characters);

            var commands = frame.Commands;
            pictures.CopyOnce(commands);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                gameArea = Hud.Show(
                    editor,
                    renderTarget,
                    frame.ElapsedTime,
                    world,
                    player,
                    ref clock);
                var unitsPerPixel = Math.Max(Arena.Width / gameArea.Size.X, Arena.Height / gameArea.Size.Y);
                camera.Size = gameArea.Size * unitsPerPixel;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = BackgroundColor,
                    DepthTarget = renderer.GetDepthTarget(renderTarget)
                };
                commands.BeginRenderPass(renderPass);
                commands.SetViewport(gameArea);
                if (!world.Get<CollisionOverlay>().IsGameHidden)
                {
                    renderer.Draw(commands, world, camera);
                }

                Collision.AddOverlay(world, camera);
                DebugDraw.Draw(
                    commands,
                    camera.GetWorldToClip(),
                    gameArea.Size);
                commands.SetViewport(GpuViewport.Create(renderTarget));
                Ui.Draw(commands);
                commands.EndRenderPass();
            }

            frame.End();
        }

        Destroy(
            ref world,
            ref pictures,
            ref renderer,
            ref editor);
        return 0;
    }

    private static void AddToStateHash(
        GameFrame frame,
        in GameClock clock,
        EntityQuery bullets,
        EntityQuery characters)
    {
        frame.AddToStateHash(clock.StepCount);
        foreach (var table in characters)
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            ReadOnlySpan<Character> charactersOfTable = table.GetSpan<Character>();
            frame.AddToStateHash(transforms);
            frame.AddToStateHash(velocities);
            for (var row = 0; row < charactersOfTable.Length; row++)
            {
                frame.AddToStateHash(charactersOfTable[row].Health);
            }
        }

        foreach (var table in bullets)
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            frame.AddToStateHash(transforms);
        }
    }

    private static void Destroy(
        ref World world,
        ref Pictures pictures,
        ref Renderer renderer,
        ref Plugin editor)
    {
        GpuDevice.WaitIdle();
        Arena.Destroy(world);
        world.Destroy();
        pictures.Destroy();
        renderer.Destroy();
        editor.Destroy();
    }
}
