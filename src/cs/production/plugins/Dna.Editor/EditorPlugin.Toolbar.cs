// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static void ShowToolbar(ref GameClock clock)
    {
        StudioUi.BeginToolbar();
        _ = StudioUi.ToggleButton(
            "Edit the Game"u8,
            ref State.IsEditing,
            UiIcon.Select);
        StudioUi.Separator();
        var isPaused = clock.IsPaused;
        var clockOptions = new StudioUiButtonOptions { IsDisabled = Multiplayer.IsClient };
        if (StudioUi.ToggleButton(
            "Pause"u8,
            ref isPaused,
            UiIcon.Pause,
            clockOptions))
        {
            clock.IsPaused = isPaused;
        }

        if (StudioUi.Button(
            "Step Forward"u8,
            UiIcon.Step,
            clockOptions))
        {
            StepForward(ref clock);
        }

        StudioUi.Separator();
        var isProfiling = Profiler.IsRecording;
        var profilingOptions = new StudioUiButtonOptions { IsDisabled = !Profiler.IsEnabled };
        if (StudioUi.ToggleButton(
            "Profile"u8,
            ref isProfiling,
            UiIcon.Record,
            profilingOptions))
        {
            SetProfiling(isProfiling);
        }

        StudioUi.EndToolbar();
    }

    private static void StepForward(ref GameClock clock)
    {
        clock.IsPaused = true;
        clock.StepOnce();
    }

    private static void SetProfiling(bool isProfiling)
    {
        if (isProfiling)
        {
            Profiler.Start();
        }
        else
        {
            Profiler.Stop();
        }
    }
}
