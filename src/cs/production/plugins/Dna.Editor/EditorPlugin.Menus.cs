// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const double SlowestSpeed = 1.0 / 16;
    private const double FastestSpeed = 256;
    private const double SpeedItemFactor = 4;

    private static void ShowMenuBar(ref GameClock clock)
    {
        Ui.BeginMenuBar();
        ShowFileMenu();
        ShowEditMenu();
        ShowObjectMenu();
        ShowViewMenu();
        ShowPlaybackMenu(ref clock);
        ShowWindowMenu();
        ShowHelpMenu();
        Ui.EndMenuBar();
    }

    private static void ShowFileMenu()
    {
        if (!Ui.BeginMenu("File"u8))
        {
            return;
        }

        ShowDisabledItem("Quit"u8);
        Ui.EndMenu();
    }

    private static void ShowEditMenu()
    {
        if (!Ui.BeginMenu("Edit"u8))
        {
            return;
        }

        ShowDisabledItem("Undo"u8);
        ShowDisabledItem("Redo"u8);
        Ui.Separator();
        var editOptions = new UiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = State.IsEditing,
            Shortcut = "Key under Escape"u8
        };
        if (Ui.MenuItem("Edit the Game"u8, editOptions))
        {
            State.IsEditing = !State.IsEditing;
        }

        Ui.EndMenu();
    }

    private static void ShowObjectMenu()
    {
        if (!Ui.BeginMenu("Object"u8))
        {
            return;
        }

        var destroyOptions = new UiMenuItemOptions { IsDisabled = !State.SelectedEntity.IsAlive };
        if (Ui.MenuItem("Destroy Entity…"u8, destroyOptions))
        {
            OpenDestroyDialog(State.SelectedEntity);
        }

        Ui.EndMenu();
    }

    private static void ShowViewMenu()
    {
        if (!Ui.BeginMenu("View"u8))
        {
            return;
        }

        var hideOptions = new UiMenuItemOptions { Shortcut = "F1"u8 };
        if (Ui.MenuItem("Hide Editor"u8, hideOptions))
        {
            Hide();
        }

        Ui.EndMenu();
    }

    private static void ShowPlaybackMenu(ref GameClock clock)
    {
        if (!Ui.BeginMenu("Playback"u8))
        {
            return;
        }

        if (Ui.MenuItem(clock.IsPaused ? "Resume"u8 : "Pause"u8))
        {
            clock.IsPaused = !clock.IsPaused;
        }

        if (Ui.MenuItem("Step Forward"u8))
        {
            StepForward(ref clock);
        }

        Ui.Separator();
        ShowSpeedItems(ref clock);
        Ui.Separator();
        var profilingOptions = new UiMenuItemOptions { IsDisabled = !Profiler.IsEnabled };
        if (Ui.MenuItem(Profiler.IsRecording ? "Stop Profiling"u8 : "Start Profiling"u8, profilingOptions))
        {
            SetProfiling(!Profiler.IsRecording);
        }

        var hotReloadOptions = new UiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = State.IsHotReloading,
            IsDisabled = !State.CanHotReload
        };
        if (Ui.MenuItem("Hot Reload"u8, hotReloadOptions))
        {
            State.IsHotReloading = !State.IsHotReloading;
        }

        Ui.Separator();
        ShowClock(clock);
        Ui.EndMenu();
    }

    private static void ShowSpeedItems(ref GameClock clock)
    {
        var fasterOptions = new UiMenuItemOptions { IsDisabled = clock.Speed >= FastestSpeed };
        if (Ui.MenuItem("Faster"u8, fasterOptions))
        {
            clock.Speed = Math.Min(clock.Speed * 2, FastestSpeed);
        }

        var slowerOptions = new UiMenuItemOptions { IsDisabled = clock.Speed <= SlowestSpeed };
        if (Ui.MenuItem("Slower"u8, slowerOptions))
        {
            clock.Speed = Math.Max(clock.Speed / 2, SlowestSpeed);
        }

        Ui.Separator();
        for (var speed = SlowestSpeed; speed <= FastestSpeed; speed *= SpeedItemFactor)
        {
            State.Label.Clear();
            if (speed == 1)
            {
                _ = State.Label.Append("Normal Speed"u8);
            }
            else
            {
                AppendSpeed(speed);
            }

            var options = new UiMenuItemOptions
            {
                IsCheckable = true,
                IsChecked = speed == clock.Speed
            };
            if (Ui.MenuItem(State.Label.AsUtf8(), options))
            {
                clock.Speed = speed;
            }
        }
    }

    private static void ShowClock(in GameClock clock)
    {
        State.Label.Clear();
        AppendSpeed(clock.Speed);
        _ = State.Label.AppendFormat(", {0} steps, {1:F1} s##Clock"u8, clock.StepCount, clock.Time.TotalSeconds);
        ShowDisabledItem(State.Label.AsUtf8());
    }

    private static void AppendSpeed(double speed)
    {
        _ = speed < 1 ? State.Label.AppendFormat("1/{0}×"u8, 1 / speed) : State.Label.AppendFormat("{0}×"u8, speed);
    }

    private static void ShowDisabledItem(ReadOnlySpan<byte> label)
    {
        _ = Ui.MenuItem(label, new UiMenuItemOptions { IsDisabled = true });
    }

    private static void ShowHelpMenu()
    {
        if (!Ui.BeginMenu("Help"u8))
        {
            return;
        }

        ShowDisabledItem("About DNA"u8);
        Ui.EndMenu();
    }
}
