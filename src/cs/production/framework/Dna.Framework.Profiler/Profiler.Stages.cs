// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    internal static void MarkInput()
    {
        if (!IsRecording)
        {
            return;
        }

        ref var state = ref State;
        var ticks = Stopwatch.GetTimestamp();
        ref var input = ref state.Stages[(int)ProfilerStage.Input];
        input.StartTicks = state.InputStartTicks == 0 ? state.FrameStartTicks : state.InputStartTicks;
        input.EndTicks = ticks;
        state.InputStartTicks = ticks;
    }

    internal static void BeginStage(ProfilerStage stage)
    {
        if (IsRecording)
        {
            State.Stages[(int)stage].StartTicks = Stopwatch.GetTimestamp();
        }
    }

    internal static void EndStage(ProfilerStage stage)
    {
        if (IsRecording)
        {
            EndStage(ref State.Stages[(int)stage], Stopwatch.GetTimestamp());
        }
    }

    internal static void SetStageTime(
        long frameNumber,
        ProfilerStage stage,
        long startTicks,
        long endTicks)
    {
        if (!IsRecording)
        {
            return;
        }

        ref var state = ref State;
        ref var frame = ref FindFrame(ref state, frameNumber);
        if (Unsafe.IsNullRef(ref frame))
        {
            return;
        }

        ref var time = ref frame.Stages[(int)stage];
        time.StartTicks = startTicks;
        time.EndTicks = endTicks;
    }

    internal static ProfilerStageTime GetStageTime(long frameNumber, ProfilerStage stage)
    {
        return IsFrameKept(frameNumber) ? FindFrame(ref State, frameNumber).Stages[(int)stage] : default;
    }

    internal static long FindNewestDrawnFrame()
    {
        if (!IsEnabled)
        {
            return 0;
        }

        ref var state = ref State;
        var newest = 0L;
        var newestWithTheNextOnes = 0L;
        foreach (ref readonly var frame in state.Frames[..])
        {
            var isOneOfTheLast = frame.Number > state.NewestKeptFrame - KeptFrameCount;
            if (!isOneOfTheLast || !GetStageTime(frame.Number, ProfilerStage.Gpu).IsTimed)
            {
                continue;
            }

            newest = Math.Max(newest, frame.Number);
            if (frame.Number <= state.NewestKeptFrame - FramesKeptAroundTheShown)
            {
                newestWithTheNextOnes = Math.Max(newestWithTheNextOnes, frame.Number);
            }
        }

        return newestWithTheNextOnes == 0 ? newest : newestWithTheNextOnes;
    }

    private static void EndStage(ref ProfilerStageTime stage, long ticks)
    {
        if (stage.StartTicks != 0 && !stage.IsTimed)
        {
            stage.EndTicks = ticks;
        }
    }

    private static void EndOpenStages(ref ProfilerState state, long ticks)
    {
        foreach (ref var stage in state.Stages[..])
        {
            EndStage(ref stage, ticks);
        }
    }
}
