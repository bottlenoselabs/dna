// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct StudioGame : IApp
{
    public const string Variable = "DNA_TESTS_STUDIO";
    public const string SoundLine = "sound";
    public const string KeptLine = "player data 1";
    public const string NotKeptLine = "player data 0";
    public const string ReloadLine = "reload textures/wood.texture";
    public const string ShownLine = "shown";
    public const int ExitCode = 7;
    private const int LastStep = 3;
    private const int SlowTextureSize = 4096;
    private const int SlowPassCount = 64;

    public static byte[] PixelColor { get; } = [255, 0, 255, 255];

    [ModuleInitializer]
    internal static void RunIfAsked()
    {
        if (!Enum.TryParse<GpuPixelFormat>(Environment.GetEnvironmentVariable(Variable), out var format))
        {
            return;
        }

        var options = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            SwapchainFormat = format
        };
        Environment.Exit(App.Run<StudioGame>(options));
    }

    public static int Run()
    {
        Console.WriteLine(Audio.IsPlaying ? SoundLine : "silence");
        Console.WriteLine(App.IsPlayerDataKept ? KeptLine : NotKeptLine);
        Console.Write("unfinished");
        HotReload.PushEvent(new HotReloadEvent(HotReloadEventType.AssetReloaded, "textures/wood.texture"u8));
        HotReload.PushEvent(new HotReloadEvent(HotReloadEventType.AssetReloaded, default));
        GpuTexture slowTexture = default;
        if (Display.Settings.IsShownInStudio)
        {
            slowTexture = Gpu.CreateRenderTexture(SlowTextureSize, SlowTextureSize, GpuSharedTextures.Format).Value;
        }

        var world = World.Create("Studio"u8);
        StudioSelection.Select(world, world.CreateEntity());
        var clock = new StepClock(60) { IsPaused = true };
        while (clock.StepCount < LastStep && App.BeginFrame(out var frame))
        {
            var keyCount = 0;
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                if (inputEvent.Type == InputEventType.KeyDown)
                {
                    keyCount++;
                    Console.WriteLine($"key {inputEvent.Key} {inputEvent.MousePosition.X} {inputEvent.MousePosition.Y}");
                    Input.IsTextWanted = inputEvent.Key == Key.T;
                }
            }

            if (keyCount > 0)
            {
                Console.WriteLine($"count {keyCount}");
            }

            App.UpdateClock(ref clock);
            if (StudioSelection.TryTakeShow(out _))
            {
                Console.WriteLine(ShownLine);
            }

            clock.Advance(frame.ElapsedTime);
            while (clock.TryStep())
            {
            }

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                for (var i = 0; i < SlowPassCount && slowTexture.IsAlive; i++)
                {
                    Clear(frame.Commands, slowTexture);
                }

                Clear(frame.Commands, renderTarget);
            }

            frame.End();
        }

        world.Destroy();
        Gpu.WaitIdle();
        slowTexture.Destroy();
        return ExitCode;
    }

    private static void Clear(GpuCommands commands, GpuTexture texture)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = texture,
            ClearColor = new Color(255, 0, 255)
        };
        commands.BeginRenderPass(renderPass);
        commands.EndRenderPass();
    }
}
