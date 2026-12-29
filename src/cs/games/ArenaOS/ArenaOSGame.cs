// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct ArenaOSGame : IGame
{
    private const int StepsPerSecond = 60;

    private static readonly Vector4 BackgroundColor = new(0.007f, 0.009f, 0.016f, 1);

    public static int Run()
    {
        if (!TryLoadPlugins(out var plugins))
        {
            return 1;
        }

        var uiResult = Ui.Initialize(GpuFormat.Bgra8Srgb);
        var rendererResult = Renderer.Create(GpuFormat.Bgra8Srgb);
        if (uiResult.IsError || rendererResult.IsError)
        {
            Log.Error("The arena couldn't be drawn: {0}"u8, uiResult.IsError ? uiResult.Error : rendererResult.Error);
            plugins.Destroy();
            return 1;
        }

        var renderer = rendererResult.Value;
        if (!TryCreateGlowRenderer(out var glowRenderer))
        {
            renderer.Destroy();
            plugins.Destroy();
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
            plugins.Destroy();
            return 1;
        }

        if (!Images.TryRead(out var images))
        {
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            plugins.Destroy();
            return 1;
        }

        if (!Sounds.TryRead(out var sounds))
        {
            images.Destroy();
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            plugins.Destroy();
            return 1;
        }

        var clock = new GameClock(StepsPerSecond);
        var isCreated = Arena.TryCreate(
            LastArena.Read(),
            images,
            sounds,
            clips,
            characterClips.Value,
            clock.StepSeconds,
            out var world);
        if (!isCreated)
        {
            isCreated = Arena.TryCreate(
                ArenaName.Hills,
                images,
                sounds,
                clips,
                characterClips.Value,
                clock.StepSeconds,
                out world);
        }

        if (!isCreated)
        {
            sounds.Destroy();
            images.Destroy();
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            plugins.Destroy();
            return 1;
        }

        var menus = Menus.Create();
        var hudScale = HudScale.Read();
        GameUi.ReadSettings();
        var playerInput = default(PlayerInput);
        var gameArea = new GpuViewport { Size = Vector2.One };

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                var isForUi = plugins.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent);
                if (plugins.HasInput)
                {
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

            if (plugins.HasInput || menus.IsResultShown)
            {
                playerInput.LetGo();
            }

            var currentArena = world.Get<ArenaAssets>().Name;
            if (menus.TryTakeRestart())
            {
                Arena.Restart(
                    ref world,
                    images,
                    sounds,
                    characterClips.Value,
                    clock.StepSeconds);
            }

            if (playerInput.TryTakeArena(out var arena) && arena != currentArena)
            {
                Arena.Change(
                    ref world,
                    arena,
                    images,
                    sounds,
                    characterClips.Value,
                    clock.StepSeconds);
                LastArena.Write(world.Get<ArenaAssets>().Name);
            }

            Animation.ReloadClips(world);
            var isMapChanged = Maps.Reload(world) | Maps.TakeIsEdited(world);
            if (isMapChanged)
            {
                Arena.UpdateMap(world);
            }

            if (!menus.IsPaused || clock.StepCount == 0)
            {
                clock.Advance(frame.ElapsedTime);
            }

            world.Get<StepTime>().Seconds = clock.StepSeconds;
            world.Get<Match>().IsEditing = plugins.HasInput;
            while (clock.TryStep())
            {
                var controls = playerInput.TakeControlsForStep(world.Get<Camera>(), gameArea);
                var controlled = PlayerFunctions.FindLocal(world);
                if (controlled.IsAlive)
                {
                    controlled.Get<Controls>() = controls;
                }

                world.Progress();
            }

            Audio.Play(world);

            menus.UpdateResult(world.Get<Match>());
            var stepFraction = clock.IsPaused ? 1 : clock.StepFraction;
            var player = PlayerFunctions.FindLocal(world);
            CameraView.ChooseTarget(world, player);
            CameraView.Follow(world, stepFraction);

            frame.AddToStateHash(clock.StepCount);
            frame.AddToStateHash(world);

            var commands = frame.Commands;
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Hud.BeginUi(renderTarget, frame.ElapsedTime);
                gameArea = plugins.Show(ref clock);
                if (menus.IsHudShown && player.IsAlive)
                {
                    Hud.ShowHealth(
                        renderTarget,
                        gameArea,
                        player.Get<Character>(),
                        hudScale,
                        menus.IsHudPreviewed);
                }

                if (!menus.IsShown)
                {
                    Hud.ShowEnemies(renderTarget, gameArea, world.Get<Match>().EnemyCount);
                }

                if (!menus.IsShown && !plugins.HasInput)
                {
                    Hud.ShowPauseKey(renderTarget, gameArea);
                }

                menus.Show(
                    world,
                    sounds.Shot,
                    ref playerInput,
                    ref hudScale);

                if (!plugins.HasInput)
                {
                    world.Get<Camera>().Size = CameraView.GetSize(gameArea.Size);
                }

                var camera = world.Get<Camera>();
                var worldPass = glowRenderer.GetWorldPass(
                    ref renderer,
                    gameArea,
                    BackgroundColor);
                commands.BeginRenderPass(worldPass);
                renderer.Draw(
                    commands,
                    world,
                    camera,
                    stepFraction);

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

                if (plugins.IsAlive)
                {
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
            ref sounds,
            ref renderer,
            ref glowRenderer,
            ref plugins);
        return 0;
    }

    private static bool TryLoadPlugins(out PluginList plugins)
    {
        var loaded = PluginList.Load();
        if (!loaded.TryGetValue(out plugins))
        {
            Log.Error("A plugin couldn't start: {0}"u8, loaded.Error);
            return false;
        }

        if (!plugins.IsAlive)
        {
            return true;
        }

        var debugDrawResult = DebugDraw.Initialize(GpuFormat.Bgra8Srgb);
        if (debugDrawResult.IsError)
        {
            Log.Error("The plugins' lines couldn't be drawn: {0}"u8, debugDrawResult.Error);
            plugins.Destroy();
            return false;
        }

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
        ref Sounds sounds,
        ref Renderer renderer,
        ref GlowRenderer glowRenderer,
        ref PluginList plugins)
    {
        GpuDevice.WaitIdle();
        world.Get<AnimationClips>().Destroy();
        Arena.Destroy(world);
        sounds.Destroy();
        images.Destroy();
        glowRenderer.Destroy();
        renderer.Destroy();
        plugins.Destroy();
    }
}
