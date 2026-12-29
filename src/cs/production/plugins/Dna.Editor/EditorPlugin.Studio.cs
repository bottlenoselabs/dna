// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int RequestCapacity = 256;
    private const int AnswerCapacity = 128;

    internal static bool TryObey(StringSpan request, ref GameClock clock)
    {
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

        if (isStep)
        {
            StepForward(ref clock);
            return true;
        }

        clock.IsPaused = isPause;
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

    private static void ConnectToStudio()
    {
        if (App.IsStartedByStudio)
        {
            State.Requests = LineBuffer.Create(RequestCapacity);
        }
    }

    private static void DisconnectFromStudio()
    {
        State.Requests.Destroy();
        State.IsAnswerDue = false;
    }

    private static void AnswerStudio(ref GameClock clock)
    {
        if (!State.Requests.IsAlive)
        {
            return;
        }

        var length = ParentProgram.ReadInput(State.Requests.GetFree(), out var hasEnded);
        State.Requests.Advance(length);
        while (State.Requests.TryTakeLine(out var request))
        {
            State.IsAnswerDue |= TryObey(request, ref clock);
        }

        if (State.IsAnswerDue)
        {
            var answer = Memory.LocalStack.CreateStringBounded(AnswerCapacity);
            WriteAnswer(answer, clock);
            State.IsAnswerDue = ParentProgram.WriteOutput(answer.AsUtf8()).IsError;
            answer.Destroy();
        }

        if (hasEnded)
        {
            DisconnectFromStudio();
        }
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
