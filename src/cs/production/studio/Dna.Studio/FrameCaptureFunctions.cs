// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class FrameCaptureFunctions
{
    private static StringSpan FileName => "frame.png"u8;

    private static StringSpan LineEnd => "\n"u8;

    public static bool CanCapture(in FrameCapture capture, in GameRun run)
    {
        return run.CanCapture && capture.Status != FrameCaptureStatus.Waiting;
    }

    public static void Capture(ref FrameCapture capture, ref GameRun run)
    {
        if (!CanCapture(capture, run))
        {
            return;
        }

        run.Connection.Frame = GameFrameAnswer.None;
        capture.Status = FrameCaptureStatus.Waiting;
        Span<byte> path = stackalloc byte[Files.MaximumPathLength];
        var written = Files.WriteSystemPath(FileName, path);
        if (written.IsError)
        {
            Fail(ref capture, written.Error);
            return;
        }

        var requestBytes = GameConnectionFunctions.CaptureRequest.Length + written.Value + LineEnd.Length;
        var request = Memory.LocalStack.CreateStringBounded(requestBytes);
        _ = request.Append(GameConnectionFunctions.CaptureRequest);
        _ = request.Append(path[..written.Value]);
        _ = request.Append(LineEnd);
        var asked = run.Program.WriteInput(request.AsUtf8());
        request.Destroy();
        if (asked.IsError)
        {
            Fail(ref capture, asked.Error);
        }
    }

    public static void Update(ref FrameCapture capture, ref GameRun run)
    {
        if (capture.IsRemoveAsked)
        {
            Remove(ref capture);
        }

        var isNextGameBeingBuilt = run.IsRunning && run.Step != GameRunStep.Playing;
        if (isNextGameBeingBuilt && capture.Status is (FrameCaptureStatus.Failed or FrameCaptureStatus.GameEnded))
        {
            capture.Status = capture.Picture.IsAlive ? FrameCaptureStatus.Captured : FrameCaptureStatus.None;
        }

        if (capture.Status != FrameCaptureStatus.Waiting)
        {
            return;
        }

        var answer = run.Connection.Frame;
        run.Connection.Frame = GameFrameAnswer.None;
        if (answer == GameFrameAnswer.Saved)
        {
            Show(ref capture, run);
        }
        else if (answer == GameFrameAnswer.Failed)
        {
            capture.Status = FrameCaptureStatus.Failed;
        }
        else if (!run.Connection.IsAlive)
        {
            capture.Status = FrameCaptureStatus.GameEnded;
        }
    }

    private static void Remove(ref FrameCapture capture)
    {
        ReplacePicture(ref capture, default);
        capture.Status = FrameCaptureStatus.None;
        capture.IsRemoveAsked = false;
    }

    private static void Show(ref FrameCapture capture, in GameRun run)
    {
        var file = Files.Open(FileFolder.PlayerData, FileName);
        var read = file.ReadAll(Memory.Allocator, out var png);
        file.Close();
        if (read.IsError)
        {
            Fail(ref capture, read.Error);
            return;
        }

        var created = GpuTexture.CreateFromPng(png.Bytes);
        Memory.Allocator.Free(png);
        if (created.IsError)
        {
            Fail(ref capture, created.Error);
            return;
        }

        ReplacePicture(ref capture, created.Value);
        capture.GameName.Clear();
        _ = capture.GameName.Append(GameListFunctions.GetName(run.Project));
        capture.StepCount = run.Connection.FrameStepCount;
        capture.Time = DateTime.Now;
        capture.Status = FrameCaptureStatus.Captured;
    }

    private static void Fail(ref FrameCapture capture, in Error error)
    {
        Log.Error("The game's frame couldn't be shown: {0}"u8, error);
        capture.Status = FrameCaptureStatus.Failed;
    }

    private static void ReplacePicture(ref FrameCapture capture, GpuTexture picture)
    {
        if (capture.Picture.IsAlive)
        {
            GpuDevice.WaitIdle();
            capture.Picture.Destroy();
        }

        capture.Picture = picture;
    }
}
