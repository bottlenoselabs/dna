// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct DevUiGame : IApp
{
    public static List<Key> Keys { get; } = [];

    public static List<bool> PausedFrames { get; } = [];

    public static int Run()
    {
        Keys.Clear();
        PausedFrames.Clear();
        if (Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError)
        {
            return 1;
        }

        var clock = new StepClock(60);
        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                if (inputEvent.Type == InputEventType.KeyDown)
                {
                    Keys.Add(inputEvent.Key);
                }
            }

            App.UpdateClock(ref clock);
            PausedFrames.Add(clock.IsPaused);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                UiTestFrame.Begin(renderTarget.Width, renderTarget.Height, 1);
                DevUi.Show(Ui.FreeArea);
            }

            if (PausedFrames.Count == 1 && !App.IsReplaying)
            {
                Press([Key.A, Key.Grave, Key.Enter, Key.Enter, Key.P]);
            }

            if (PausedFrames.Count == 2 && !App.IsReplaying)
            {
                Press([Key.Grave, Key.W]);
            }

            frame.End();
        }

        Ui.Shutdown();
        return 0;
    }

    private static void Press(ReadOnlySpan<Key> keys)
    {
        foreach (var key in keys)
        {
            var keyDown = new InputEvent
            {
                Type = InputEventType.KeyDown,
                Key = key
            };
            Input.PushEvent(keyDown);
            Input.PushEvent(keyDown with { Type = InputEventType.KeyUp });
        }
    }
}
