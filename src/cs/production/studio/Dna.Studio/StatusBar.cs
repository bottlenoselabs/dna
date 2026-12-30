// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class StatusBar
{
    private const int MaximumPauseBytes = 128;

    public static void Show(in Workspace workspace)
    {
        ref readonly var run = ref workspace.GameRun;
        StudioUi.BeginStatusBar();
        StudioUi.Indent();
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
            _ => run.View.IsAlive ? "Playing {0}. It gets no keys or mouse here yet."u8 : GetKindText(run.Kind)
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
