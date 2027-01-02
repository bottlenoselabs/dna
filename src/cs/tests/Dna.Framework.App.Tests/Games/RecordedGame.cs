// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Framework.Tests;

internal struct RecordedGame : IApp
{
    public static List<(long Frame, InputEvent Event)> Events { get; } = [];

    public static List<TimeSpan> ElapsedTimes { get; } = [];

    public static bool WasRecordingOrReplaying { get; private set; }

    public static bool WasReplaying { get; private set; }

    public static bool WasDisplayReplaying { get; private set; }

    public static bool WasMultiplayerRecordingOrReplaying { get; private set; }

    public static bool WasPlayerDataKept { get; private set; }

    public static bool HadWindow { get; private set; }

    public static int Run()
    {
        WasRecordingOrReplaying = App.IsRecordingOrReplaying;
        WasReplaying = App.IsReplaying;
        WasDisplayReplaying = Display.Settings.IsReplaying;
        WasMultiplayerRecordingOrReplaying = Multiplayer.IsRecordingOrReplaying;
        WasPlayerDataKept = App.IsPlayerDataKept;
        HadWindow = App.HasWindow;
        Events.Clear();
        ElapsedTimes.Clear();
        var frameNumber = 0L;
        while (App.BeginFrame(out var frame))
        {
            frameNumber++;
            ElapsedTimes.Add(frame.ElapsedTime);
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                Events.Add((frameNumber, inputEvent));
            }

            if (frameNumber == 1)
            {
                PushFirstEvents();
            }

            if (frameNumber == 2)
            {
                PushSecondEvents();
            }

            frame.End();
        }

        return 0;
    }

    private static void PushFirstEvents()
    {
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = new Vector2(10.5f, 20),
            MouseMovement = new Vector2(1, -2)
        };
        Input.PushEvent(move);
        var press = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.W
        };
        Input.PushEvent(press);
        var click = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Left
        };
        Input.PushEvent(click);
    }

    private static void PushSecondEvents()
    {
        var release = new InputEvent
        {
            Type = InputEventType.KeyUp,
            Key = Key.W
        };
        Input.PushEvent(release);
        var turn = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = new Vector2(0, 1.5f)
        };
        Input.PushEvent(turn);
    }
}
