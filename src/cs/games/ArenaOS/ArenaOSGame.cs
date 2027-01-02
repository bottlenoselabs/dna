// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct ArenaOSGame : IApp
{
    private const int StepsPerSecond = 60;

    private static readonly Color BackgroundColor = Color.FromHex("#141822"u8);

    public static int Run()
    {
        var uiResult = Ui.Initialize(GpuPixelFormat.Bgra8Srgb);
        var rendererResult = Renderer.Create(GlowRenderer.WorldFormat);
        if (uiResult.IsError || rendererResult.IsError)
        {
            Log.Error("The game couldn't be drawn: {0}"u8, uiResult.IsError ? uiResult.Error : rendererResult.Error);
            return 1;
        }

        var renderer = rendererResult.Value;
        if (!TryCreateGlowRenderer(out var glowRenderer))
        {
            renderer.Destroy();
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
            return 1;
        }

        if (!Images.TryRead(out var images))
        {
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            return 1;
        }

        if (!Sounds.TryRead(out var sounds))
        {
            images.Destroy();
            clips.Destroy();
            glowRenderer.Destroy();
            renderer.Destroy();
            return 1;
        }

        var clock = new StepClock(StepsPerSecond);
        var isCreated = MapWorld.TryCreate(
            LastMap.Read(),
            images,
            sounds,
            clips,
            characterClips.Value,
            clock.StepSeconds,
            out var world);
        if (!isCreated)
        {
            isCreated = MapWorld.TryCreate(
                MapName.Hills,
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
            return 1;
        }

        if (!MultiplayerFunctions.TryCreateSession(StepsPerSecond, out var session))
        {
            Destroy(
                session,
                ref world,
                ref images,
                ref sounds,
                ref renderer,
                ref glowRenderer);
            return 1;
        }

        App.IsRunningWhileHidden = session.IsAlive;
        var menus = Menus.Create();
        var hudScale = HudScale.Read();
        GameUi.ReadSettings();
        BlockKinds.Set();
        var playerInput = default(PlayerInput);
        PlayerInput.GetDefaultActions(out playerInput.Actions);
        GameUi.ReadControls(ref playerInput.Actions);
        var gameArea = new GpuViewport { Size = Vector2.One };

        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                var isForUi = Ui.HandleEvent(inputEvent) || menus.IsShown;
                if (!isForUi && playerInput.IsPausing(inputEvent))
                {
                    menus.Pause();
                    playerInput.LetGo();
                    continue;
                }

                playerInput.Handle(inputEvent, isForUi);
            }

            if (menus.IsResultShown)
            {
                playerInput.LetGo();
            }

            session.Receive(frame.ElapsedTime, ref clock);
            if (session.TryTakeWorld(out var worldBytes))
            {
                var isRead = TryReadWorld(
                    ref world,
                    worldBytes,
                    session.Player,
                    images,
                    sounds,
                    characterClips.Value,
                    clock.StepSeconds);
                if (!isRead)
                {
                    session.Leave(MultiplayerEndReason.WorldUnreadable);
                }
            }

            if (menus.TryTakeQuit() && session.IsAlive)
            {
                session.Destroy();
                App.IsRunningWhileHidden = false;
                MultiplayerFunctions.PlayAlone(world);
            }

            if (menus.TryTakeMatchChoice(out var matchChoice))
            {
                var isInMatch = matchChoice == GameUiMenusChoice.Host
                    ? MultiplayerFunctions.TryHost(StepsPerSecond, out session)
                    : MultiplayerFunctions.TryJoin(menus.HostToJoin, StepsPerSecond, out session);
                menus.FailedChoice = isInMatch ? GameUiMenusChoice.None : matchChoice;
                App.IsRunningWhileHidden = session.IsAlive;
            }

            var isClient = session.Role == MultiplayerRole.Client;
            var currentMap = world.Get<MapAssets>().Name;
            if (menus.TryTakeRestart() && !isClient)
            {
                MapWorld.Restart(
                    ref world,
                    images,
                    sounds,
                    characterClips.Value,
                    clock.StepSeconds);
            }

            if (playerInput.TryTakeMapChoice(out var mapName) && mapName != currentMap && !isClient)
            {
                MapWorld.Change(
                    ref world,
                    mapName,
                    images,
                    sounds,
                    characterClips.Value,
                    clock.StepSeconds);
                LastMap.Write(world.Get<MapAssets>().Name);
            }

            Animation.ReloadClips(world);
            if (Maps.Reload(world))
            {
                MapWorld.UpdateMap(world);
                session.ChangeWorld();
            }

            var wasPaused = clock.IsPaused;
            App.UpdateClock(ref clock);
            if (wasPaused && !clock.IsPaused)
            {
                playerInput.ForgetPresses();
            }

            if (!menus.IsPaused || session.IsAlive || clock.StepCount == 0)
            {
                clock.Advance(frame.ElapsedTime);
            }

            world.Get<StepTime>().Seconds = clock.StepSeconds;

            if (session.IsWorldWanted(world))
            {
                MultiplayerFunctions.SendWorld(session, world);
            }

            while (session.TryStep(world, ref clock))
            {
                var controls = session.IsInputWanted ? playerInput.TakeControlsForStep(world, gameArea, menus.IsShown) : default;
                if (session.IsAlive)
                {
                    MultiplayerFunctions.PlayStep(session, world, controls);
                }
                else
                {
                    PlayerFunctions.ControlLocal(world, controls);
                }

                world.Progress();
                if (session.IsStateHashWanted)
                {
                    session.SetStateHash(world);
                }
            }

            session.Send();

            Audio.Play(world);
            Music.Play(menus.IsInMatch);

            menus.Update(world.Get<Match>(), session);
            var stepFraction = clock.IsPaused ? 1 : clock.StepFraction;
            var player = PlayerFunctions.FindLocal(world);
            CameraView.ChooseTarget(world, player);
            CameraView.Follow(world, stepFraction);
            CameraView.UpdateShownEntity(world, clock);

            frame.AddToStateHash(clock.StepCount);
            frame.AddToStateHash(world);

            var drawArena = default(DrawArena);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Hud.BeginUi(renderTarget, frame.ElapsedTime);
                gameArea = Ui.FreeArea;
                world.Get<Camera>().Size = CameraView.GetSize(gameArea.Size);
                var camera = CameraView.GetShown(world, stepFraction);
                SelectedEntity.Show(
                    world,
                    camera,
                    gameArea,
                    stepFraction);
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
                    Hud.ShowPauseKey(renderTarget, gameArea);
                }

                menus.Show(
                    world,
                    session,
                    sounds.Shot,
                    ref playerInput,
                    ref hudScale);
                DevUi.Show(gameArea);

                drawArena = new DrawArena
                {
                    Area = gameArea,
                    BackgroundColor = BackgroundColor,
                    WorldDrawer = renderer.CreateFrameDrawer(
                        world,
                        camera,
                        stepFraction,
                        frame.MemoryCpu,
                        frame.MemoryGpu),
                    GlowDrawer = glowRenderer.CreateFrameDrawer(
                        ref renderer,
                        gameArea,
                        BackgroundColor),
                    UiDrawer = Ui.CreateFrameDrawer(frame.MemoryGpu)
                };
            }

            Display.IsMouseKeptInWindow = !menus.IsShown;
            frame.Draw(drawArena);
            if (menus.IsQuitChosen)
            {
                break;
            }
        }

        Destroy(
            session,
            ref world,
            ref images,
            ref sounds,
            ref renderer,
            ref glowRenderer);
        return 0;
    }

    private static bool TryReadWorld(
        ref World world,
        ReadOnlySpan<byte> bytes,
        int localPlayer,
        in Images images,
        in Sounds sounds,
        in CharacterClips characterClips,
        float stepSeconds)
    {
        if (!MultiplayerFunctions.TryReadHeader(bytes, out var mapName, out var mapHash))
        {
            return false;
        }

        if (mapName != world.Get<MapAssets>().Name)
        {
            MapWorld.Change(
                ref world,
                mapName,
                images,
                sounds,
                characterClips,
                stepSeconds);
        }

        return MultiplayerFunctions.TryReadWorld(
            world,
            bytes,
            mapHash,
            localPlayer);
    }

    private static bool TryCreateGlowRenderer(out GlowRenderer glowRenderer)
    {
        glowRenderer = default;
        var glowResult = GlowRenderer.Create(GpuPixelFormat.Bgra8Srgb);
        if (glowResult.IsError)
        {
            Log.Error("The game couldn't glow: {0}"u8, glowResult.Error);
            return false;
        }

        glowRenderer = glowResult.Value;
        return true;
    }

    private static void Destroy(
        MultiplayerSession session,
        ref World world,
        ref Images images,
        ref Sounds sounds,
        ref Renderer renderer,
        ref GlowRenderer glowRenderer)
    {
        session.Destroy();
        Gpu.WaitIdle();
        world.Get<AnimationClips>().Destroy();
        MapWorld.Destroy(world);
        sounds.Destroy();
        images.Destroy();
        glowRenderer.Destroy();
        renderer.Destroy();
    }
}
