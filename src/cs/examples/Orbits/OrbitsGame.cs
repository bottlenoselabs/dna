// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Orbits;

internal struct OrbitsGame : IGame
{
    private const int StepsPerSecond = 60;
    private const float WorldUnitsUpTheScreen = 1400;
    private const int FontPixelsPerScreen = 720;

    private static readonly Vector4 SpaceColor = new(0.004f, 0.005f, 0.012f, 1);
    private static readonly Vector2 EditorPosition = new(16, 16);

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
        var rendererResult = Renderer2D.Create(GpuFormat.Bgra8Srgb);
        if (uiResult.IsError || rendererResult.IsError)
        {
            Log.Error("The orbits couldn't be drawn: {0}"u8, uiResult.IsError ? uiResult.Error : rendererResult.Error);
            editor.Destroy();
            return 1;
        }

        var renderer = rendererResult.Value;
        var pictures = Pictures.Create();
        var world = World.Create("Orbits"u8);
        world.Set(default(StepTime));
        world.AddSystem(new Orbiting(world), SystemPhase.OnUpdate);
        Transforms2D.AddSystems(world);
        SolarSystem.Create(world, pictures);
        Budgets.Set();
        var clock = new GameClock(StepsPerSecond);

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                if (editor.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent))
                {
                    continue;
                }

                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    Destroy(
                        ref world,
                        ref pictures,
                        ref renderer,
                        ref editor);
                    return 0;
                }
            }

            clock.Advance(frame.ElapsedTime);
            world.Get<StepTime>().Seconds = clock.StepSeconds;
            while (clock.TryStep())
            {
                world.Progress();
            }

            var commands = frame.Commands;
            pictures.CopyOnce(commands);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                ShowEditor(
                    editor,
                    renderTarget,
                    frame.ElapsedTime,
                    ref clock);
                var aspect = (float)renderTarget.Width / renderTarget.Height;
                var camera = new Camera2D { Size = new Vector2(WorldUnitsUpTheScreen * aspect, WorldUnitsUpTheScreen) };
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = SpaceColor,
                    DepthTarget = renderer.GetDepthTarget(renderTarget)
                };
                commands.BeginRenderPass(renderPass);
                renderer.Draw(commands, world, camera);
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

    private static void ShowEditor(
        Plugin editor,
        GpuTexture renderTarget,
        TimeSpan elapsedTime,
        ref GameClock clock)
    {
        var scale = Math.Max(1, (int)MathF.Round((float)renderTarget.Height / FontPixelsPerScreen));
        Ui.BeginFrame(
            renderTarget.Width,
            renderTarget.Height,
            scale,
            elapsedTime);
        var editorOptions = new UiWindowOptions
        {
            Position = EditorPosition
        };
        if (editor.BeginWindow(ref clock, editorOptions))
        {
            editor.EndWindow();
        }
    }

    private static void Destroy(
        ref World world,
        ref Pictures pictures,
        ref Renderer2D renderer,
        ref Plugin editor)
    {
        GpuDevice.WaitIdle();
        world.Destroy();
        pictures.Destroy();
        renderer.Destroy();
        editor.Destroy();
    }
}
