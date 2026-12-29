// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class StudioConnection
{
    private const int RequestCapacity = ProgramPipe.MaximumWriteBytes;
    private const int AnswerCapacity = 128;

    private static LineBuffer _requests;
    private static bool _isAnswerDue;
    private static bool _isPausedByStudio;
    private static AppImageStatus _frameStatus;

    private static StringSpan CaptureRequest => "capture "u8;

    private static bool CanPause => !App.IsRecordingOrReplaying && !Multiplayer.IsClient;

    public static void Update(ref GameClock clock)
    {
        if (!_requests.IsAlive)
        {
            return;
        }

        var length = ParentProgram.ReadInput(_requests.GetFree(), out var hasEnded);
        _requests.Advance(length);
        while (_requests.TryTakeLine(out var request))
        {
            _isAnswerDue |= TryObey(request, ref clock);
        }

        if (_frameStatus == AppImageStatus.Waiting)
        {
            _frameStatus = App.ImageStatus;
        }

        var isFrameDue = _frameStatus is AppImageStatus.Saved or AppImageStatus.Failed;
        if (_isAnswerDue || isFrameDue)
        {
            var answer = Memory.LocalStack.CreateStringBounded(AnswerCapacity);
            WriteAnswer(answer, clock);
            if (isFrameDue)
            {
                _ = answer.Append(_frameStatus == AppImageStatus.Saved ? "frame saved\n"u8 : "frame failed\n"u8);
            }

            _isAnswerDue = ParentProgram.WriteOutput(answer.AsUtf8()).IsError;
            answer.Destroy();
            if (isFrameDue && !_isAnswerDue)
            {
                _frameStatus = AppImageStatus.None;
            }
        }

        if (hasEnded)
        {
            clock.IsPaused &= !_isPausedByStudio;
            Shutdown();
        }
    }

    internal static void Initialize(bool isStartedByStudio)
    {
        if (isStartedByStudio)
        {
            _requests = LineBuffer.Create(RequestCapacity);
        }
    }

    internal static void Shutdown()
    {
        _requests.Destroy();
        _isAnswerDue = false;
        _isPausedByStudio = false;
        _frameStatus = AppImageStatus.None;
    }

    internal static bool TryObey(StringSpan request, ref GameClock clock)
    {
        if (request.AsUtf8().StartsWith(CaptureRequest.AsUtf8()))
        {
            Capture(request.AsUtf8()[CaptureRequest.Length..], ref clock);
            return true;
        }

        var isPause = request == "pause"u8;
        var isResume = request == "resume"u8;
        var isStep = request == "step"u8;
        if (!isPause && !isResume && !isStep)
        {
            return request == "clock"u8;
        }

        if (!CanPause)
        {
            return true;
        }

        SetPaused(!isResume, ref clock);
        if (isStep)
        {
            clock.StepOnce();
        }

        return true;
    }

    internal static void WriteAnswer(StringBounded answer, in GameClock clock)
    {
        _ = answer.AppendFormat(
            "\nclock {0} {1} {2}\n"u8,
            GetClockState(clock),
            clock.StepCount,
            (long)clock.Time.TotalMilliseconds);
    }

    private static void Capture(ReadOnlySpan<byte> path, ref GameClock clock)
    {
        var asked = App.SaveImage(FileFolder.System, path);
        if (asked.IsError)
        {
            Log.Error("DNA Studio couldn't capture the game's frame: {0}"u8, asked.Error);
            _frameStatus = AppImageStatus.Failed;
            return;
        }

        _frameStatus = AppImageStatus.Waiting;
        if (CanPause)
        {
            SetPaused(true, ref clock);
        }
    }

    private static void SetPaused(bool isPaused, ref GameClock clock)
    {
        _isPausedByStudio = isPaused;
        clock.IsPaused = isPaused;
    }

    private static StringSpan GetClockState(in GameClock clock)
    {
        if (App.IsReplaying)
        {
            return "replaying"u8;
        }

        if (App.IsRecordingOrReplaying)
        {
            return "recording"u8;
        }

        return clock.IsPaused ? "paused"u8 : "playing"u8;
    }
}
