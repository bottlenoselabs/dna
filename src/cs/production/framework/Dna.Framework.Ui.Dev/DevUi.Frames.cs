// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void ShowNewestFrame(ref DevUiTimeline timeline)
    {
        timeline.FrameNumber = Profiler.NewestFrameNumber;
        Profiler.SetShownFrame(timeline.FrameNumber);
    }

    private static void ChooseNextFrame(ref DevUiTimeline timeline, int direction)
    {
        var isOlderThanTheLast = Profiler.NewestFrameNumber - timeline.FrameNumber >= Profiler.KeptFrameCount;
        if (isOlderThanTheLast && !IsShownFrameHeld(timeline))
        {
            ShowNewestFrame(ref timeline);
        }

        ChooseFrame(ref timeline, Profiler.FindNextFrame(timeline.FrameNumber, direction));
    }

    private static void ChooseFrame(ref DevUiTimeline timeline, long number)
    {
        if (!Profiler.TryGetFrame(number, out var startTicks, out _))
        {
            return;
        }

        var isBlockMoved = timeline.IsBlockSelected && number != timeline.FrameNumber;
        var timeInFrame = isBlockMoved ? GetTimeInFrame(timeline) : 0;
        timeline.IsFrameChosen = true;
        timeline.FrameNumber = number;
        HoldShownFrame(timeline);
        if (isBlockMoved)
        {
            SelectAtTime(ref timeline, startTicks + timeInFrame);
        }
    }

    private static long GetTimeInFrame(in DevUiTimeline timeline)
    {
        _ = Profiler.TryGetFrame(timeline.FrameNumber, out var startTicks, out _);
        return GetSelected(timeline).StartTicks - startTicks;
    }

    private static void SelectAtTime(ref DevUiTimeline timeline, long ticks)
    {
        var thread = timeline.SelectedThread;
        if (TryFindNearest(
            timeline.FrameNumber,
            thread,
            ticks,
            out var index))
        {
            Select(ref timeline, thread, index);
        }
        else
        {
            LetGoOfTheBlock(ref timeline);
        }
    }

    private static void HoldShownFrame(in DevUiTimeline timeline)
    {
        Profiler.HoldFrames(IsShownFrameHeld(timeline));
    }

    private static bool IsShownFrameHeld(in DevUiTimeline timeline)
    {
        var isWanted = timeline.IsFrameChosen || timeline.IsBlockSelected || timeline.IsGamePaused;
        return isWanted && Profiler.IsFrameKept(timeline.FrameNumber);
    }
}
