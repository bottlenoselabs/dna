// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameToolbar
{
    public static void Show(ref Workspace workspace)
    {
        ref var run = ref workspace.GameRun;
        EditorUi.BeginToolbar();
        EditorUi.BeginToolbarLeading();
        ShowGames(ref run);
        EditorUi.EndToolbarLeading();
        var playOptions = new EditorUiButtonOptions { IsDisabled = !workspace.CanPlay };
        if (EditorUi.Button(
            "Play"u8,
            UiIcon.Play,
            playOptions))
        {
            workspace.Play();
        }

        var stopOptions = new EditorUiButtonOptions { IsDisabled = !run.IsRunning };
        if (EditorUi.Button(
            "Stop"u8,
            UiIcon.Stop,
            stopOptions))
        {
            GameRunFunctions.Stop(ref run);
        }

        _ = EditorUi.ToggleButton("Record"u8, ref workspace.Recordings.IsPlayRecorded);
        EditorUi.Tooltip("Play also writes down the game's input, to replay it later"u8);
        EditorUi.Separator();
        if (EditorUi.Button("Test"u8, playOptions))
        {
            GameRunFunctions.Start(
                ref run,
                run.ChosenProject,
                false);
        }

        EditorUi.Tooltip("Plays 600 frames without a window, then says how the game ended"u8);
        EditorUi.EndToolbar();
    }

    private static void ShowGames(ref GameRun run)
    {
        var project = run.ChosenProject;
        var name = project.IsEmpty ? "No games"u8 : GameListFunctions.GetName(project);
        if (!EditorUi.BeginDropdown("##Game"u8, name))
        {
            return;
        }

        ReadOnlySpan<byte> games = run.Games.Bytes;
        for (var i = 0; GameListFunctions.TryTakeProject(ref games, out project); i++)
        {
            if (EditorUi.DropdownOption(GameListFunctions.GetName(project), i == run.ChosenGame))
            {
                run.ChosenGame = i;
            }
        }

        EditorUi.EndDropdown();
    }
}
