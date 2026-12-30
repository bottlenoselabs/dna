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
        StudioUi.BeginMenuBar();
        ShowFileMenu();
        ShowEditMenu();
        ShowObjectMenu();
        ShowViewMenu();
        ShowPlaybackMenu(ref clock);
        ShowWindowMenu();
        ShowHelpMenu();
        StudioUi.EndMenuBar();
    }

    private static void ShowFileMenu()
    {
        if (!StudioUi.BeginMenu("File"u8))
        {
            return;
        }

        ShowDisabledItem("Quit"u8);
        StudioUi.EndMenu();
    }

    private static void ShowEditMenu()
    {
        if (!StudioUi.BeginMenu("Edit"u8))
        {
            return;
        }

        ShowDisabledItem("Undo"u8);
        ShowDisabledItem("Redo"u8);
        StudioUi.Separator();
        var editOptions = new StudioUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = State.IsEditing,
            Shortcut = "Key under Escape"u8
        };
        if (StudioUi.MenuItem("Edit the Game"u8, editOptions))
        {
            State.IsEditing = !State.IsEditing;
        }

        StudioUi.EndMenu();
    }

    private static void ShowObjectMenu()
    {
        if (!StudioUi.BeginMenu("Object"u8))
        {
            return;
        }

        var destroyOptions = new StudioUiMenuItemOptions { IsDisabled = !State.SelectedEntity.IsAlive || Multiplayer.IsClient };
        if (StudioUi.MenuItem("Destroy Entity…"u8, destroyOptions))
        {
            OpenDestroyDialog(State.SelectedEntity);
        }

        StudioUi.EndMenu();
    }

    private static void ShowViewMenu()
    {
        if (!StudioUi.BeginMenu("View"u8))
        {
            return;
        }

        var hideOptions = new StudioUiMenuItemOptions { Shortcut = "F1"u8 };
        if (StudioUi.MenuItem("Hide Editor"u8, hideOptions))
        {
            Hide();
        }

        StudioUi.EndMenu();
    }

    private static void ShowPlaybackMenu(ref GameClock clock)
    {
        if (!StudioUi.BeginMenu("Playback"u8))
        {
            return;
        }

        var clockOptions = new StudioUiMenuItemOptions { IsDisabled = Multiplayer.IsClient };
        if (StudioUi.MenuItem(clock.IsPaused ? "Resume"u8 : "Pause"u8, clockOptions))
        {
            clock.IsPaused = !clock.IsPaused;
        }

        if (StudioUi.MenuItem("Step Forward"u8, clockOptions))
        {
            StepForward(ref clock);
        }

        StudioUi.Separator();
        ShowSpeedItems(ref clock);
        StudioUi.Separator();
        var profilingOptions = new StudioUiMenuItemOptions { IsDisabled = !Profiler.IsEnabled };
        if (StudioUi.MenuItem(Profiler.IsRecording ? "Stop Profiling"u8 : "Start Profiling"u8, profilingOptions))
        {
            SetProfiling(!Profiler.IsRecording);
        }

        var hotReloadOptions = new StudioUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = State.IsHotReloading,
            IsDisabled = !State.CanHotReload
        };
        if (StudioUi.MenuItem("Hot Reload"u8, hotReloadOptions))
        {
            State.IsHotReloading = !State.IsHotReloading;
        }

        StudioUi.Separator();
        ShowClock(clock);
        StudioUi.EndMenu();
    }

    private static void ShowSpeedItems(ref GameClock clock)
    {
        var fasterOptions = new StudioUiMenuItemOptions { IsDisabled = clock.Speed >= FastestSpeed || Multiplayer.IsClient };
        if (StudioUi.MenuItem("Faster"u8, fasterOptions))
        {
            clock.Speed = Math.Min(clock.Speed * 2, FastestSpeed);
        }

        var slowerOptions = new StudioUiMenuItemOptions { IsDisabled = clock.Speed <= SlowestSpeed || Multiplayer.IsClient };
        if (StudioUi.MenuItem("Slower"u8, slowerOptions))
        {
            clock.Speed = Math.Max(clock.Speed / 2, SlowestSpeed);
        }

        StudioUi.Separator();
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

            var options = new StudioUiMenuItemOptions
            {
                IsCheckable = true,
                IsChecked = speed == clock.Speed,
                IsDisabled = Multiplayer.IsClient
            };
            if (StudioUi.MenuItem(State.Label, options))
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
        ShowDisabledItem(State.Label);
    }

    private static void AppendSpeed(double speed)
    {
        _ = speed < 1 ? State.Label.AppendFormat("1/{0}×"u8, 1 / speed) : State.Label.AppendFormat("{0}×"u8, speed);
    }

    private static void ShowDisabledItem(StringSpan label)
    {
        _ = StudioUi.MenuItem(label, new StudioUiMenuItemOptions { IsDisabled = true });
    }

    private static void ShowHelpMenu()
    {
        if (!StudioUi.BeginMenu("Help"u8))
        {
            return;
        }

        ShowDisabledItem("About DNA"u8);
        StudioUi.EndMenu();
    }
}
