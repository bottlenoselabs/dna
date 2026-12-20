// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const double SlowestSpeed = 1.0 / 16;
    private const double FastestSpeed = 256;

    private static void ShowTime(ref GameClock clock)
    {
        if (!Ui.CollapsingHeader("Time"u8))
        {
            return;
        }

        Ui.Indent();
        var isPaused = clock.IsPaused;
        if (Ui.ToggleButton(
            "Pause"u8,
            ref isPaused,
            UiIcon.Pause))
        {
            clock.IsPaused = isPaused;
        }

        Ui.SameLine();
        if (Ui.Button("Step Forward"u8, UiIcon.Step))
        {
            clock.IsPaused = true;
            clock.StepOnce();
        }

        Ui.BeginForm();
        Ui.Field("Steps"u8, "{0}"u8, clock.StepCount);
        Ui.Field("Game time"u8, "{0:F1} s"u8, clock.Time.TotalSeconds);
        ShowSpeed(ref clock);
        Ui.EndForm();
        Ui.Unindent();
    }

    private static void ShowSpeed(ref GameClock clock)
    {
        _label.Clear();
        _ = _label.AppendFormat("{0}×"u8, clock.Speed);
        if (!Ui.BeginDropdown("Speed"u8, _label.AsUtf8()))
        {
            return;
        }

        for (var speed = SlowestSpeed; speed <= FastestSpeed; speed *= 2)
        {
            _label.Clear();
            _ = _label.AppendFormat("{0}×"u8, speed);
            if (Ui.DropdownOption(_label.AsUtf8(), speed == clock.Speed))
            {
                clock.Speed = speed;
            }
        }

        Ui.EndDropdown();
    }
}
