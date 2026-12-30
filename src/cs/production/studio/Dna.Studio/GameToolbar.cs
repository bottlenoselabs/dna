// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameToolbar
{
    public static void Show(ref Workspace workspace)
    {
        ref var run = ref workspace.GameRun;
        StudioUi.BeginToolbar();
        StudioUi.BeginToolbarLeading();
        ShowGames(ref run);
        StudioUi.EndToolbarLeading();
        ShowPlay(ref workspace);
        var stepOptions = new StudioUiButtonOptions { IsDisabled = !run.CanPause };
        if (StudioUi.Button(
            "Step Forward"u8,
            UiIcon.Step,
            stepOptions))
        {
            GameRunFunctions.Ask(run, GameConnectionFunctions.StepRequest);
        }

        var stopOptions = new StudioUiButtonOptions { IsDisabled = !run.IsRunning };
        if (StudioUi.Button(
            "Stop"u8,
            UiIcon.Stop,
            stopOptions))
        {
            GameRunFunctions.Stop(ref run);
        }

        _ = StudioUi.ToggleButton("Record"u8, ref workspace.Recordings.IsPlayRecorded);
        StudioUi.Tooltip("Play also writes down the game's input, to replay it later"u8);
        StudioUi.Separator();
        var testOptions = new StudioUiButtonOptions { IsDisabled = !workspace.CanPlay };
        if (StudioUi.Button("Test"u8, testOptions))
        {
            GameRunFunctions.Start(
                ref run,
                run.ChosenProject,
                false);
        }

        StudioUi.Tooltip("Plays 600 frames without a window, then says how the game ended"u8);
        StudioUi.EndToolbar();
    }

    private static void ShowPlay(ref Workspace workspace)
    {
        ref var run = ref workspace.GameRun;
        if (!run.CanPause)
        {
            var playOptions = new StudioUiButtonOptions { IsDisabled = !workspace.CanPlay };
            if (StudioUi.Button(
                "Play"u8,
                UiIcon.Play,
                playOptions))
            {
                workspace.Play();
            }

            return;
        }

        if (run.Connection.State == GameClockState.Paused)
        {
            if (StudioUi.Button("Resume"u8, UiIcon.Play))
            {
                GameRunFunctions.Ask(run, GameConnectionFunctions.ResumeRequest);
            }

            return;
        }

        var isPlaying = true;
        if (StudioUi.ToggleButton(
            "Pause"u8,
            ref isPlaying,
            UiIcon.Pause))
        {
            GameRunFunctions.Ask(run, GameConnectionFunctions.PauseRequest);
        }
    }

    private static void ShowGames(ref GameRun run)
    {
        var project = run.ChosenProject;
        var name = project.IsEmpty ? "No games"u8 : GameListFunctions.GetName(project);
        if (!StudioUi.BeginDropdown("##Game"u8, name))
        {
            return;
        }

        ReadOnlySpan<byte> games = run.Games.Bytes;
        for (var i = 0; GameListFunctions.TryTakeProject(ref games, out project); i++)
        {
            if (StudioUi.DropdownOption(GameListFunctions.GetName(project), i == run.ChosenGame))
            {
                run.ChosenGame = i;
            }
        }

        StudioUi.EndDropdown();
    }
}
