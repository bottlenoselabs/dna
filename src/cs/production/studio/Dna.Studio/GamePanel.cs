// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GamePanel
{
    public static void Show(ref GameRun run, bool isAssetyardFree)
    {
        var project = GameListFunctions.GetProject(run.Games.Bytes, run.ChosenGame);
        if (project.IsEmpty)
        {
            EditorUi.TextWrapped("There's no game to start. Build DNA Studio again after you add one."u8);
            return;
        }

        ShowGames(ref run, project);
        ShowButtons(
            ref run,
            project,
            !run.IsRunning && isAssetyardFree);
        if (run.IsRunning)
        {
            EditorUi.TextWrapped(GetStepText(run));
        }
        else if (!run.Result.IsEmpty)
        {
            EditorUi.TextWrapped(run.Result.AsUtf8());
        }
    }

    private static void ShowGames(ref GameRun run, ReadOnlySpan<byte> chosen)
    {
        if (!EditorUi.BeginDropdown("##Game"u8, GameListFunctions.GetName(chosen)))
        {
            return;
        }

        ReadOnlySpan<byte> games = run.Games.Bytes;
        for (var i = 0; GameListFunctions.TryTakeProject(ref games, out var project); i++)
        {
            if (EditorUi.DropdownOption(GameListFunctions.GetName(project), i == run.ChosenGame))
            {
                run.ChosenGame = i;
            }
        }

        EditorUi.EndDropdown();
    }

    private static void ShowButtons(
        ref GameRun run,
        ReadOnlySpan<byte> project,
        bool canStart)
    {
        var playOptions = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Primary,
            IsDisabled = !canStart
        };
        if (EditorUi.Button("Play"u8, playOptions))
        {
            GameRunFunctions.Start(
                ref run,
                project,
                true);
        }

        EditorUi.SameLine();
        var testOptions = new EditorUiButtonOptions { IsDisabled = !canStart };
        if (EditorUi.Button("Play Without a Window"u8, testOptions))
        {
            GameRunFunctions.Start(
                ref run,
                project,
                false);
        }

        EditorUi.SameLine();
        var stopOptions = new EditorUiButtonOptions { IsDisabled = !run.IsRunning };
        if (EditorUi.Button("Stop##Game"u8, stopOptions))
        {
            GameRunFunctions.Stop(ref run);
        }
    }

    private static ReadOnlySpan<byte> GetStepText(in GameRun run)
    {
        if (run.IsStopping)
        {
            return "Stopping... If it doesn't, press Stop again."u8;
        }

        return run.Step switch
        {
            GameRunStep.BuildingAssetyard => "Building Assetyard, which cooks its assets..."u8,
            GameRunStep.Cooking => "Cooking its assets..."u8,
            GameRunStep.Building => "Building..."u8,
            _ => run.HasWindow ? "Playing. F1 in the game shows the in-game editor."u8 : "Playing without a window..."u8
        };
    }
}
