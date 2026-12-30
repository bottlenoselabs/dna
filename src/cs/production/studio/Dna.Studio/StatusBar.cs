// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class StatusBar
{
    private const int MaximumPauseBytes = 128;

    public static void Show(ref Workspace workspace)
    {
        ref var run = ref workspace.GameRun;
        StudioUi.BeginStatusBar();
        StudioUi.Indent();
        ShowHotReload(
            ref run.HotReload,
            ref run.Diagnostics,
            ref workspace.Panels);
        StudioUi.SameLine();
        if (run.ChosenProject.IsEmpty)
        {
            StudioUi.Text("There's no game to start. Build DNA Studio again after you add one."u8);
        }
        else if (run.CanPause && run.Connection.State == GameClockState.Paused)
        {
            ShowPause(run.Connection);
        }
        else if (run.IsRunning)
        {
            StudioUi.Text(GetStepText(run), GameListFunctions.GetName(run.Project));
            ShowClock(run);
        }
        else if (workspace.Sound.IsBeingMade)
        {
            StudioUi.Text(SoundPanel.GetStepText(workspace.Sound));
        }
        else if (run.Result.IsEmpty)
        {
            StudioUi.Text("{0} isn't running."u8, GameListFunctions.GetName(run.ChosenProject));
        }
        else
        {
            StudioUi.Text(run.Result);
        }

        StudioUi.Unindent();
        StudioUi.EndStatusBar();
    }

    private static void ShowHotReload(
        ref HotReload hotReload,
        ref Diagnostics diagnostics,
        ref PanelPlaces panels)
    {
        HotReloadFunctions.WriteStatus(
            hotReload,
            hotReload.Label,
            out var icon,
            out var iconColor);
        if (!StudioUi.BeginPopover(
            "Hot Reload"u8,
            hotReload.Label,
            icon,
            iconColor))
        {
            return;
        }

        _ = StudioUi.Checkbox("Hot reload"u8, ref hotReload.IsEnabled);
        ShowWatchNote(hotReload);
        ShowFailures(
            hotReload,
            ref diagnostics,
            ref panels);
        ShowEvents(
            hotReload,
            ref diagnostics,
            ref panels);
        StudioUi.EndPopover();
    }

    private static void ShowWatchNote(in HotReload hotReload)
    {
        var muted = new StudioUiTextOptions { Color = StudioUiTextColor.Muted };
        if (!hotReload.IsActive)
        {
            StudioUi.Text("Starts when a game is playing."u8, muted);
        }
        else if (!hotReload.CanHotReload)
        {
            StudioUi.Text("No raw assets or hot-reload libraries for this build."u8, muted);
        }
        else if (hotReload.Assetyard.CanStart && hotReload.WatchCode.CanStart)
        {
            StudioUi.Text("Watching assets and code."u8, muted);
        }
        else if (hotReload.Assetyard.CanStart)
        {
            StudioUi.Text("Watching assets."u8, muted);
        }
        else
        {
            StudioUi.Text("Watching code."u8, muted);
        }
    }

    private static void ShowFailures(
        in HotReload hotReload,
        ref Diagnostics diagnostics,
        ref PanelPlaces panels)
    {
        if (hotReload.CodeState != HotReloadCodeState.Failed && hotReload.FailedAssetCount == 0)
        {
            return;
        }

        StudioUi.Separator();
        if (hotReload.CodeState == HotReloadCodeState.Failed)
        {
            var errorText = new StudioUiTextOptions
            {
                Icon = UiIcon.Error,
                Color = StudioUiTextColor.Error
            };
            StudioUi.Text("Code failed"u8, errorText);
            StudioUi.SameLine();
            if (StudioUi.Button("Show##Code"u8))
            {
                OpenErrors(ref diagnostics, ref panels);
            }
        }

        if (hotReload.FailedAssetCount > 0)
        {
            StudioUi.Text("{0} failed to reload"u8, hotReload.FailedAssetCount);
            StudioUi.SameLine();
            if (StudioUi.Button("Show##Assets"u8))
            {
                OpenErrors(ref diagnostics, ref panels);
            }
        }
    }

    private static void ShowEvents(
        in HotReload hotReload,
        ref Diagnostics diagnostics,
        ref PanelPlaces panels)
    {
        if (hotReload.Events.IsEmpty)
        {
            return;
        }

        StudioUi.Separator();
        for (var i = 0; i < hotReload.Events.Count; i++)
        {
            ref readonly var reloadEvent = ref hotReload.Events[i];
            var asset = HotReloadFunctions.GetAsset(hotReload, reloadEvent);
            var isFailed = reloadEvent.Kind == HotReloadEventKind.Failed;
            if (reloadEvent.Milliseconds > 0)
            {
                StudioUi.Text(
                    "{0:HH:mm:ss}  {1} · {2:F1} s"u8,
                    reloadEvent.Time,
                    asset,
                    reloadEvent.Milliseconds / 1000f);
            }
            else
            {
                StudioUi.Text(
                    "{0:HH:mm:ss}  {1}"u8,
                    reloadEvent.Time,
                    asset);
            }

            if (isFailed)
            {
                StudioUi.SameLine();
                Ui.PushId(i);
                if (StudioUi.Button("Show##Event"u8))
                {
                    OpenErrors(ref diagnostics, ref panels);
                }

                Ui.PopId();
                var error = HotReloadFunctions.GetError(hotReload, reloadEvent);
                if (!error.IsEmpty)
                {
                    var muted = new StudioUiTextOptions { Color = StudioUiTextColor.Muted };
                    StudioUi.Text(error, muted);
                }
            }
        }
    }

    private static void OpenErrors(ref Diagnostics diagnostics, ref PanelPlaces panels)
    {
        diagnostics.IsShowingErrors = true;
        panels.Open(Panel.Diagnostics);
    }

    private static void ShowPause(in GameConnection connection)
    {
        var text = Memory.LocalStack.CreateStringBounded(MaximumPauseBytes);
        _ = text.AppendFormat("Paused at step {0} · {1:F2} s"u8, connection.StepCount, connection.Time.TotalSeconds);
        var options = new StudioUiTextOptions { Icon = UiIcon.Pause };
        StudioUi.Text(text, options);
        text.Destroy();
    }

    private static void ShowClock(in GameRun run)
    {
        if (run.IsStopping || run.Connection.State == GameClockState.None)
        {
            return;
        }

        StudioUi.SameLine();
        StudioUi.Text("Step {0} · {1:F2} s"u8, run.Connection.StepCount, run.Connection.Time.TotalSeconds);
    }

    private static StringSpan GetStepText(in GameRun run)
    {
        if (run.IsStopping)
        {
            return "Stopping {0}... If it doesn't stop, press Stop again."u8;
        }

        return run.Step switch
        {
            GameRunStep.BuildingAssetyard => "Building Assetyard, which cooks the assets of {0}..."u8,
            GameRunStep.Cooking => "Cooking the assets of {0}..."u8,
            GameRunStep.Building => "Building {0}..."u8,
            _ => GetKindText(run.Kind)
        };
    }

    private static StringSpan GetKindText(GameRunKind kind)
    {
        return kind switch
        {
            GameRunKind.PlayingWithoutWindow => "Testing {0} without a window..."u8,
            GameRunKind.Recording => "Recording {0}, and everything that's typed in it."u8,
            GameRunKind.Replaying => "Replaying {0}..."u8,
            _ => "Playing {0}."u8
        };
    }
}
