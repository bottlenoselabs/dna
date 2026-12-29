// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal partial struct CountedPlugin : IPlugin
{
    public static StringSpan LibraryName => "CountedPlugin"u8;

    public static PluginStateType StateType => default;

    public static bool HasInput => EventCount > 0;

    public static int InitializeCount { get; private set; }

    public static int ShutdownCount { get; private set; }

    public static int EventCount { get; private set; }

    public static int EndWindowCount { get; private set; }

    public static string Replies { get; private set; } = string.Empty;

    public static string StartsAndStops { get; private set; } = string.Empty;

    public static void Reset()
    {
        InitializeCount = 0;
        ShutdownCount = 0;
        EventCount = 0;
        EndWindowCount = 0;
        Replies = string.Empty;
        StartsAndStops = string.Empty;
    }

    public static Result Initialize()
    {
        InitializeCount++;
        StartsAndStops += "Start.";
        return Result.Success;
    }

    public static void Shutdown()
    {
        ShutdownCount++;
        StartsAndStops += "Stop.";
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        EventCount++;
        return inputEvent.Key == Key.F1;
    }

    public static void Update(ref GameClock clock)
    {
        clock.StepOnce();
    }

    public static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock)
    {
        clock.IsPaused = true;
        return new GpuViewport
        {
            Position = new Vector2(0, 60),
            Size = new Vector2(1280, 660)
        };
    }

    public static bool BeginWindow(StringSpan title)
    {
        return title == "Cheats"u8;
    }

    public static void EndWindow()
    {
        EndWindowCount++;
    }

    public static bool Command(
        StringSpan name,
        StringSpan parameters,
        out PluginArguments arguments)
    {
        arguments = new PluginArguments(parameters);
        return name == "spawn"u8;
    }

    public static void CommandReply(StringSpan utf8)
    {
        Replies += $"{Utf8Strings.ToString(utf8.AsUtf8())}.";
    }

    public static void CommandError(StringSpan utf8)
    {
        Replies += $"{Utf8Strings.ToString(utf8.AsUtf8())}!";
    }
}
