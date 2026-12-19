// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public static partial class InGameEditor
{
    private const double SlowestSpeed = 1.0 / 16;
    private const double FastestSpeed = 256;

    public static void ShowTime(ref GameClock clock)
    {
        if (!Ui.CollapsingHeader("Time"u8))
        {
            return;
        }

        Ui.Indent();
        Ui.Text(
            "Step {0}, {1:F1} s of game time"u8,
            clock.StepCount,
            clock.Time.TotalSeconds);
        var isPaused = clock.IsPaused;
        if (Ui.Checkbox("Paused"u8, ref isPaused))
        {
            clock.IsPaused = isPaused;
        }

        Ui.SameLine();
        if (Ui.Button("Step"u8))
        {
            clock.IsPaused = true;
            clock.StepOnce();
        }

        if (Ui.Button("Slower"u8))
        {
            clock.Speed = Math.Max(clock.Speed / 2, SlowestSpeed);
        }

        Ui.SameLine();
        if (Ui.Button("Faster"u8))
        {
            clock.Speed = Math.Min(clock.Speed * 2, FastestSpeed);
        }

        Ui.SameLine();
        Ui.Text("Speed {0}×"u8, clock.Speed);
        Ui.Unindent();
    }
}
