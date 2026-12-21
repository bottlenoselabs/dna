// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static bool _isTimeShown;
    private static bool _isPerformanceShown;
    private static bool _isEntitiesShown;
    private static bool _isMemoryShown;

    private static void ShowMenuBar(ref GameClock clock)
    {
        Ui.BeginMenuBar();
        ShowFileMenu();
        ShowEditMenu();
        ShowObjectMenu();
        ShowViewMenu();
        ShowPlaybackMenu(ref clock);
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
        Ui.EndMenu();
    }

    private static void ShowObjectMenu()
    {
        if (!Ui.BeginMenu("Object"u8))
        {
            return;
        }

        var destroyOptions = new UiMenuItemOptions { IsDisabled = !_selectedEntity.IsAlive };
        if (Ui.MenuItem("Destroy Entity…"u8, destroyOptions))
        {
            OpenDestroyDialog(_selectedEntity);
        }

        Ui.EndMenu();
    }

    private static void ShowViewMenu()
    {
        if (!Ui.BeginMenu("View"u8))
        {
            return;
        }

        ShowSectionItem("Time"u8, ref _isTimeShown, false);
        ShowSectionItem("Performance"u8, ref _isPerformanceShown, !Profiler.IsEnabled);
        ShowSectionItem("Entities"u8, ref _isEntitiesShown, false);
        ShowSectionItem("Memory"u8, ref _isMemoryShown, false);
        Ui.Separator();
        var hideOptions = new UiMenuItemOptions { Shortcut = "F1"u8 };
        if (Ui.MenuItem("Hide Editor"u8, hideOptions))
        {
            _isShown = false;
        }

        Ui.EndMenu();
    }

    private static void ShowSectionItem(
        ReadOnlySpan<byte> label,
        ref bool isShown,
        bool isDisabled)
    {
        var options = new UiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = isShown,
            IsDisabled = isDisabled
        };
        if (Ui.MenuItem(label, options))
        {
            isShown = !isShown;
        }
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
            clock.IsPaused = true;
            clock.StepOnce();
        }

        Ui.Separator();
        ShowSpeedItem("Faster"u8, ref clock, Math.Min(clock.Speed * 2, FastestSpeed));
        ShowSpeedItem("Slower"u8, ref clock, Math.Max(clock.Speed / 2, SlowestSpeed));
        ShowSpeedItem("Normal Speed"u8, ref clock, 1);
        Ui.Separator();
        var profilingOptions = new UiMenuItemOptions { IsDisabled = !Profiler.IsEnabled };
        var isRecording = Profiler.IsRecording;
        if (Ui.MenuItem(isRecording ? "Stop Profiling"u8 : "Start Profiling"u8, profilingOptions))
        {
            if (isRecording)
            {
                Profiler.Stop();
            }
            else
            {
                Profiler.Start();
            }
        }

        Ui.EndMenu();
    }

    private static void ShowSpeedItem(
        ReadOnlySpan<byte> label,
        ref GameClock clock,
        double speed)
    {
        var options = new UiMenuItemOptions { IsDisabled = speed == clock.Speed };
        if (Ui.MenuItem(label, options))
        {
            clock.Speed = speed;
        }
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
