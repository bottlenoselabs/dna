// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct CountedPlugin : IPlugin
{
    public static ReadOnlySpan<byte> LibraryName => "CountedPlugin"u8;

    public static int InitializeCount { get; private set; }

    public static int ShutdownCount { get; private set; }

    public static int EventCount { get; private set; }

    public static int EndWindowCount { get; private set; }

    public static void Reset()
    {
        InitializeCount = 0;
        ShutdownCount = 0;
        EventCount = 0;
        EndWindowCount = 0;
    }

    public static Result Initialize()
    {
        InitializeCount++;
        return Result.Success;
    }

    public static void Shutdown()
    {
        ShutdownCount++;
    }

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        EventCount++;
        return inputEvent.Key == Key.F1;
    }

    public static bool BeginWindow(ref GameClock clock, in UiWindowOptions options)
    {
        clock.IsPaused = true;
        return options.Position.X > 0;
    }

    public static void EndWindow()
    {
        EndWindowCount++;
    }
}
