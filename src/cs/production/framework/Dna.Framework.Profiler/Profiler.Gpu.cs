// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    internal static void AddGpuTime(
        long frameNumber,
        long startTicks,
        long endTicks)
    {
        if (!IsRecording)
        {
            return;
        }

        ref var state = ref State;
        if (frameNumber < state.FirstTimedFrame)
        {
            return;
        }

        if (IsKept(frameNumber))
        {
            ref var frame = ref GetFrame(ref state, frameNumber);
            frame.GpuStartTicks = startTicks;
            frame.GpuEndTicks = endTicks;
        }

        var index = FindOrAddNode(ref state, "GPU"u8, default);
        if (index == FrameNode)
        {
            return;
        }

        var ticks = endTicks - startTicks;
        ref var node = ref state.Nodes[index];
        node.RanFrameCount++;
        node.Count++;
        node.Ticks += ticks;
        node.LastFrame = state.FrameNumber;
        ref var slowestTicks = ref node.SlowestTicks[state.Window];
        slowestTicks = Math.Max(slowestTicks, ticks);
    }

    internal static bool TryGetGpuTime(
        long frameNumber,
        out long startTicks,
        out long endTicks)
    {
        startTicks = 0;
        endTicks = 0;
        if (!IsKept(frameNumber))
        {
            return false;
        }

        ref var frame = ref GetFrame(ref State, frameNumber);
        startTicks = frame.GpuStartTicks;
        endTicks = frame.GpuEndTicks;
        return endTicks != 0;
    }
}
