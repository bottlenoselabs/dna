// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameViewPanel
{
    private const int MaximumTextBytes = 256;
    private const int MaximumSizeBytes = 32;

    public static void Show(ref Workspace workspace)
    {
        ref var run = ref workspace.GameRun;
        run.ViewPixels = StudioUi.PictureFramePixels;
        if (!StudioUi.BeginWindow("Game"u8, new StudioUiWindowOptions { IsFilling = true }))
        {
            return;
        }

        var project = run.IsRunning ? run.Project.ToStringSpan() : run.ChosenProject;
        var name = project.IsEmpty ? "No games"u8 : GameListFunctions.GetName(project);
        var text = Memory.LocalStack.CreateStringBounded(MaximumTextBytes);
        _ = text.AppendFormat(GetEmptyText(run), name);
        var picture = run.View.Shown;
        var size = Memory.LocalStack.CreateStringBounded(MaximumSizeBytes);
        if (picture.IsAlive)
        {
            _ = size.AppendFormat("{0} × {1}"u8, picture.Width, picture.Height);
        }

        var options = new StudioUiPictureFrameOptions
        {
            State = GetState(run),
            HasControl = run.View.Control.IsTaken,
            Facts = size,
            EmptyText = text,
            EmptyAction = workspace.CanPlay ? "Play"u8 : default
        };
        var action = StudioUi.PictureFrame(
            name,
            picture,
            options,
            out var area);
        run.View.Control.Picture = new DisplayArea
        {
            Position = area.Position * Ui.Scale,
            Size = area.Size * Ui.Scale
        };
        switch (action)
        {
            case StudioUiPictureAction.Start:
                workspace.Play();
                break;
            case StudioUiPictureAction.TakeControl:
                GameControlFunctions.Take(ref run.View);
                break;
            case StudioUiPictureAction.Click:
                GameControlFunctions.SendClick(run.View, run.Program, Ui.State.LastPressPixels);
                break;
        }

        size.Destroy();
        text.Destroy();
        StudioUi.EndWindow();
    }

    internal static StudioUiPictureState GetState(in GameRun run)
    {
        var isStarting = run.View.IsAlive && run.View.ShownFrame == 0;
        if (run.Step != GameRunStep.Playing || isStarting)
        {
            return StudioUiPictureState.NotRunning;
        }

        return run.Connection.State == GameClockState.Paused ? StudioUiPictureState.Paused : StudioUiPictureState.Live;
    }

    internal static StringSpan GetEmptyText(in GameRun run)
    {
        if (!run.IsRunning)
        {
            return run.ChosenProject.IsEmpty ? "There's no game to start."u8 : "{0} isn't running."u8;
        }

        if (run.Step != GameRunStep.Playing || run.View.IsAlive)
        {
            return "Starting {0}..."u8;
        }

        return run.Kind == GameRunKind.PlayingWithoutWindow ? "{0} plays without a window."u8 : "{0} is open in a window of its own."u8;
    }
}
