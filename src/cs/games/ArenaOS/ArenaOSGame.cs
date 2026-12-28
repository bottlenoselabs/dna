// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct ArenaOSGame : IGame
{
    private const int StepsPerSecond = 60;

    private static readonly Vector4 BackgroundColor = new(0.007f, 0.009f, 0.016f, 1);

    private static ReadOnlySpan<byte> EditorName => "bottlenoselabs.Dna.Editor"u8;

    public static int Run()
    {
        var editor = default(Plugin);
        if (Plugin.IsIncluded(EditorName) && !TryLoadEditor(out editor))
        {
            return 1;
        }

        var uiResult = Ui.Initialize(GpuFormat.Bgra8Srgb);
        var rendererResult = Renderer.Create(GpuFormat.Bgra8Srgb);
        if (uiResult.IsError || rendererResult.IsError)
        {
            Log.Error("The arena couldn't be drawn: {0}"u8, uiResult.IsError ? uiResult.Error : rendererResult.Error);
            editor.Destroy();
            return 1;
        }

        var renderer = rendererResult.Value;
        if (!TryCreateGlowRenderer(out var glowRenderer))
        {
            renderer.Destroy();
            editor.Destroy();
            return 1;
        }

        var clips = AnimationClips.Create(CharacterClipFunctions.ClipCount);
        var characterClips = CharacterClipFunctions.Read(clips);
        if (characterClips.IsError)
        {
            Log.Error("The characters couldn't be animated: {0}"u8, characterClips.Error);
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            editor.Destroy();
            return 1;
        }

        if (!Images.TryRead(out var images))
        {
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            editor.Destroy();
            return 1;
        }

        var clock = new GameClock(StepsPerSecond);
        var isCreated = Arena.TryCreate(
            LastArena.Read(),
            images,
            clips,
            characterClips.Value,
            clock.StepSeconds,
            out var world);
        if (!isCreated)
        {
            isCreated = Arena.TryCreate(
                ArenaName.Hills,
                images,
                clips,
                characterClips.Value,
                clock.StepSeconds,
                out world);
        }

        if (!isCreated)
        {
            images.Destroy();
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            editor.Destroy();
            return 1;
        }

        var menus = Menus.Create();
        var hudScale = HudScale.Read();
        GameUi.ReadSettings();
        var playerInput = default(PlayerInput);
        var editorCamera = default(EditorCamera);
        var gameArea = new GpuViewport { Size = Vector2.One };

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                var isForUi = editor.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent);
                if (editor.HasInput)
                {
                    isForUi |= editorCamera.HandleEvent(inputEvent, isForUi);
                    Maps.HandleEvent(world, inputEvent, isForUi);
                    continue;
                }

                isForUi |= menus.IsShown;
                if (!isForUi && inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    menus.Pause();
                    playerInput.LetGo();
                    continue;
                }

                playerInput.Handle(inputEvent, isForUi);
            }

            if (editor.HasInput)
            {
                playerInput.LetGo();
            }

            var currentArena = world.Get<ArenaAssets>().Name;
            if (menus.TryTakeRestart())
            {
                Arena.Restart(
                    ref world,
                    images,
                    characterClips.Value,
                    clock.StepSeconds);
            }

            if (playerInput.TryTakeArena(out var arena) && arena != currentArena)
            {
                Arena.Change(
                    ref world,
                    arena,
                    images,
                    characterClips.Value,
                    clock.StepSeconds);
                LastArena.Write(world.Get<ArenaAssets>().Name);
            }

            var player = world.Get<CameraTarget>().Entity;
            editorCamera.Update(
                editor.HasInput,
                world.Get<Camera>(),
                gameArea,
                MapFunctions.GetArea(world.Get<Map>()),
                frame.ElapsedTime);
            Animation.ReloadClips(world);
            var isMapChanged = Maps.Reload(world);
            if (editor.IsAlive)
            {
                var keptClear = CharacterFunctions.CreateKeptClear(world);
                isMapChanged |= Maps.Edit(
                    world,
                    editorCamera.GetCamera(world.Get<Camera>()),
                    gameArea,
                    keptClear.AsSpan());
                keptClear.Destroy();
            }

            if (isMapChanged)
            {
                Arena.UpdateMap(world, images.Enemy);
            }

            if (!menus.IsShown || clock.StepCount == 0)
            {
                clock.Advance(frame.ElapsedTime);
            }

            world.Get<StepTime>().Seconds = clock.StepSeconds;
            while (clock.TryStep())
            {
                player.Get<Controls>() = playerInput.TakeControlsForStep(world.Get<Camera>(), gameArea);
                world.Progress();
            }

            var stepFraction = clock.IsPaused ? 1 : clock.StepFraction;
            CameraView.Follow(world, stepFraction);

            StateHashFunctions.Add(
                frame,
                clock,
                world);

            var commands = frame.Commands;
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                gameArea = Hud.Show(
                    editor,
                    renderTarget,
                    frame.ElapsedTime,
                    world,
                    player,
                    ref clock);
                if (menus.IsHudShown)
                {
                    Hud.ShowHealth(
                        renderTarget,
                        gameArea,
                        player.Get<Character>(),
                        hudScale,
                        menus.IsHudPreviewed);
                }

                if (!menus.IsShown && !editor.HasInput)
                {
                    Hud.ShowPauseKey(renderTarget, gameArea);
                }

                menus.Show(
                    world.Get<ArenaAssets>().Name,
                    ref playerInput,
                    ref hudScale);

                ConsoleCommands.Run(
                    editor,
                    world,
                    images);
                world.Get<Camera>().Size = CameraView.GetSize(gameArea.Size);
                var camera = editorCamera.GetCamera(world.Get<Camera>());
                var isGameHidden = world.Get<CollisionOverlay>().IsGameHidden;
                var worldPass = glowRenderer.GetWorldPass(
                    ref renderer,
                    gameArea,
                    BackgroundColor);
                commands.BeginRenderPass(worldPass);
                if (!isGameHidden)
                {
                    renderer.Draw(
                        commands,
                        world,
                        camera,
                        stepFraction);
                }

                commands.EndRenderPass();
                glowRenderer.Blur(commands, ref renderer);
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = BackgroundColor
                };
                commands.BeginRenderPass(renderPass);
                commands.SetViewport(gameArea);
                glowRenderer.Draw(commands);

                if (editor.IsAlive)
                {
                    Collision.AddOverlay(world, camera);
                    Maps.AddOverlay(world);
                    DebugDraw.Draw(
                        commands,
                        camera.GetWorldToClip(),
                        gameArea.Size);
                }

                commands.SetViewport(GpuViewport.Create(renderTarget));
                Ui.Draw(commands);
                commands.EndRenderPass();
            }

            frame.End();
            if (menus.IsQuitChosen)
            {
                break;
            }
        }

        Destroy(
            ref world,
            ref images,
            ref renderer,
            ref glowRenderer,
            ref editor);
        return 0;
    }

    private static bool TryLoadEditor(out Plugin editor)
    {
        editor = default;
        var debugDrawResult = DebugDraw.Initialize(GpuFormat.Bgra8Srgb);
        if (debugDrawResult.IsError)
        {
            Log.Error("The editor's lines couldn't be drawn: {0}"u8, debugDrawResult.Error);
            return false;
        }

        var editorResult = Plugin.Load(EditorName);
        if (editorResult.IsError)
        {
            Log.Error("The in-game editor couldn't start: {0}"u8, editorResult.Error);
            return false;
        }

        editor = editorResult.Value;
        return true;
    }

    private static bool TryCreateGlowRenderer(out GlowRenderer glowRenderer)
    {
        glowRenderer = default;
        var glowResult = GlowRenderer.Create(GpuFormat.Bgra8Srgb);
        if (glowResult.IsError)
        {
            Log.Error("The arena couldn't glow: {0}"u8, glowResult.Error);
            return false;
        }

        glowRenderer = glowResult.Value;
        return true;
    }

    private static void Destroy(
        ref World world,
        ref Images images,
        ref Renderer renderer,
        ref GlowRenderer glowRenderer,
        ref Plugin editor)
    {
        GpuDevice.WaitIdle();
        world.Get<AnimationClips>().Destroy();
        Arena.Destroy(world);
        images.Destroy();
        glowRenderer.Destroy();
        renderer.Destroy();
        editor.Destroy();
    }
}
