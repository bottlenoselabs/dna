// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static void ShowToolbar(ref GameClock clock)
    {
        Ui.BeginToolbar();
        var isEditing = _isEditing;
        if (Ui.ToggleButton(
            "Edit the Game"u8,
            ref isEditing,
            UiIcon.Select))
        {
            SetEditing(isEditing);
        }

        Ui.Separator();
        var isPaused = clock.IsPaused;
        if (Ui.ToggleButton(
            "Pause"u8,
            ref isPaused,
            UiIcon.Pause))
        {
            clock.IsPaused = isPaused;
        }

        if (Ui.Button("Step Forward"u8, UiIcon.Step))
        {
            StepForward(ref clock);
        }

        Ui.Separator();
        var isProfiling = Profiler.IsRecording;
        var profilingOptions = new UiButtonOptions { IsDisabled = !Profiler.IsEnabled };
        if (Ui.ToggleButton(
            "Profile"u8,
            ref isProfiling,
            UiIcon.Record,
            profilingOptions))
        {
            SetProfiling(isProfiling);
        }

        Ui.EndToolbar();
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
