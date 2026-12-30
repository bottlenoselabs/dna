// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class StudioConnection
{
    private const int RequestCapacity = 256;
    private const int AnswerCapacity = 128;

    private static LineBuffer _requests;
    private static bool _isAnswerDue;
    private static bool _isPausedByStudio;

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

        StudioView.SendFinished(App.CompletedCount);
        if (_isAnswerDue)
        {
            var answer = Memory.LocalStack.CreateStringBounded(AnswerCapacity);
            WriteAnswer(answer, clock);
            _isAnswerDue = ParentProgram.WriteOutput(answer.AsUtf8()).IsError;
            answer.Destroy();
        }

        if (hasEnded)
        {
            clock.IsPaused &= !_isPausedByStudio;
            StudioView.Abandon();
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
    }

    internal static bool TryObey(StringSpan request, ref GameClock clock)
    {
        if (request.AsUtf8().StartsWith("free "u8))
        {
            StudioView.GiveBack(request.AsUtf8()["free "u8.Length..]);
            return false;
        }

        var isPause = request == "pause"u8;
        var isResume = request == "resume"u8;
        var isStep = request == "step"u8;
        if (!isPause && !isResume && !isStep)
        {
            return request == "clock"u8;
        }

        if (App.IsRecordingOrReplaying || Multiplayer.IsClient)
        {
            return true;
        }

        _isPausedByStudio = !isResume;
        clock.IsPaused = _isPausedByStudio;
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
