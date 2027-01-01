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

    public static List<string> Replies { get; } = [];

    public static List<string> StartsAndStops { get; } = [];

    public static void Reset()
    {
        InitializeCount = 0;
        ShutdownCount = 0;
        EventCount = 0;
        EndWindowCount = 0;
        Replies.Clear();
        StartsAndStops.Clear();
    }

    public static Result Initialize()
    {
        InitializeCount++;
        StartsAndStops.Add("Start");
        return Result.Success;
    }

    public static void Shutdown()
    {
        ShutdownCount++;
        StartsAndStops.Add("Stop");
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        EventCount++;
        return inputEvent.Key == Key.F1;
    }

    public static void Update(ref StepClock clock)
    {
        clock.StepOnce();
    }

    public static void Show(
        Plugin plugin,
        Plugin host,
        ref StepClock clock)
    {
        clock.IsPaused = true;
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
        Replies.Add($"{Utf8Strings.ToString(utf8.AsUtf8())}.");
    }

    public static void CommandError(StringSpan utf8)
    {
        Replies.Add($"{Utf8Strings.ToString(utf8.AsUtf8())}!");
    }
}
