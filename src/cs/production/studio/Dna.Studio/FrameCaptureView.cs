// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class FrameCaptureView
{
    private const float PictureHeight = 120;
    private const int TextBytes = 64;

    public static void Show(ref FrameCapture capture, ref GameRun run)
    {
        if (capture.Picture.IsAlive)
        {
            ShowPause(run);
            ShowFrame(ref capture, ref run);
        }

        ShowStatus(capture);
    }

    public static void ShowCapture(ref FrameCapture capture, ref GameRun run)
    {
        var options = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Ghost,
            Icon = UiIcon.Capture,
            IsDisabled = !FrameCaptureFunctions.CanCapture(capture, run)
        };
        if (EditorUi.Button("Capture"u8, options))
        {
            FrameCaptureFunctions.Capture(ref capture, ref run);
        }

        EditorUi.Tooltip("Pauses the game and shows its frame here"u8);
    }

    private static void ShowPause(in GameRun run)
    {
        if (!run.CanPause || run.Connection.State != GameClockState.Paused)
        {
            return;
        }

        StatusBar.ShowPause(run.Connection);
        EditorUi.SameLine();
        var options = new EditorUiButtonOptions
        {
            Icon = UiIcon.Play,
            IsTrailing = true
        };
        if (EditorUi.Button("Resume"u8, options))
        {
            GameRunFunctions.Ask(run, GameConnectionFunctions.ResumeRequest);
        }
    }

    private static void ShowFrame(ref FrameCapture capture, ref GameRun run)
    {
        var time = Memory.LocalStack.CreateStringBounded(TextBytes);
        _ = time.AppendFormat("{0:HH:mm:ss}"u8, capture.Time);
        var step = Memory.LocalStack.CreateStringBounded(TextBytes);
        _ = step.AppendFormat("Step {0}"u8, capture.StepCount);
        var options = new EditorUiCapturedFrameOptions
        {
            Time = time,
            Facts = step,
            PictureHeight = PictureHeight,
            IconButtonCount = 2
        };
        EditorUi.BeginCapturedFrame(capture.GameName, options);
        step.Destroy();
        time.Destroy();
        var retakeOptions = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Ghost,
            IsDisabled = !FrameCaptureFunctions.CanCapture(capture, run)
        };
        if (EditorUi.Button(
            "Retake"u8,
            UiIcon.Capture,
            retakeOptions))
        {
            FrameCaptureFunctions.Capture(ref capture, ref run);
        }

        EditorUi.SameLine();
        var removeOptions = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Ghost,
            IsDisabled = capture.Status == FrameCaptureStatus.Waiting
        };
        var isRemoved = EditorUi.Button(
            "Remove"u8,
            UiIcon.Close,
            removeOptions);
        EditorUi.EndCapturedFrame(capture.Picture);
        if (isRemoved)
        {
            capture.IsRemoveAsked = true;
        }

        var noteOptions = new EditorUiTextOptions { Color = EditorUiTextColor.Muted };
        EditorUi.Text("Only you see this frame. It isn't sent to Claude."u8, noteOptions);
    }

    private static void ShowStatus(in FrameCapture capture)
    {
        if (capture.Status == FrameCaptureStatus.Waiting)
        {
            var waitingOptions = new EditorUiTextOptions { Color = EditorUiTextColor.Muted };
            EditorUi.Text("Capturing the game's frame..."u8, waitingOptions);
            return;
        }

        if (capture.Status is not (FrameCaptureStatus.Failed or FrameCaptureStatus.GameEnded))
        {
            return;
        }

        var failedOptions = new EditorUiTextOptions
        {
            Color = EditorUiTextColor.Error,
            Icon = UiIcon.Error
        };
        var isEnded = capture.Status == FrameCaptureStatus.GameEnded;
        EditorUi.TextWrapped(isEnded ? "The game ended before its frame was captured."u8 : "The game's frame couldn't be captured. Diagnostics or the terminal says why."u8, failedOptions);
    }
}
