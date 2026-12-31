// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void ShowNewestFrame(ref DevUiTimeline timeline)
    {
        var newestDrawn = Profiler.FindNewestDrawnFrame();
        timeline.FrameNumber = newestDrawn == 0 ? Profiler.NewestFrameNumber : newestDrawn;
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

        var index = 0;
        var isBlockMoved = timeline.IsBlockSelected && number != timeline.FrameNumber;
        var isBlockFound = isBlockMoved && TryFindSelectedIn(
            timeline,
            number,
            startTicks,
            out index);
        var stage = timeline.SelectedStage;
        var isStageMissing = stage != ProfilerStage.None && !IsStageShown(stage, Profiler.GetStageTime(number, stage));
        timeline.IsFrameChosen = true;
        timeline.FrameNumber = number;
        HoldShownFrame(timeline);
        if (isBlockFound)
        {
            Select(ref timeline, timeline.SelectedThread, index);
        }
        else if (isBlockMoved || isStageMissing)
        {
            LetGoOfTheBlock(ref timeline);
        }
    }

    private static bool TryFindSelectedIn(
        in DevUiTimeline timeline,
        long number,
        long startTicks,
        out int index)
    {
        _ = Profiler.TryGetFrame(timeline.FrameNumber, out var shownStartTicks, out _);
        ref readonly var selected = ref GetSelected(timeline);
        var wantedTicks = startTicks + selected.StartTicks - shownStartTicks;
        index = 0;
        var smallestDistance = long.MaxValue;
        var events = Profiler.GetEvents(number, timeline.SelectedThread);
        for (var i = 0; i < events.Length; i++)
        {
            ref readonly var added = ref events[i];
            var distance = Math.Abs(added.StartTicks - wantedTicks);
            if (distance < smallestDistance && added.Depth == selected.Depth && added.Name == selected.Name)
            {
                smallestDistance = distance;
                index = i;
            }
        }

        return smallestDistance != long.MaxValue || TryFindNearest(
            number,
            timeline.SelectedThread,
            wantedTicks,
            out index);
    }

    private static void HoldShownFrame(in DevUiTimeline timeline)
    {
        Profiler.HoldFrames(IsShownFrameHeld(timeline) && !AreFramesAfterTheCaughtMissing(timeline));
    }

    private static bool IsShownFrameHeld(in DevUiTimeline timeline)
    {
        var isWanted = timeline.IsFrameChosen || timeline.IsAnythingSelected || State.Pause.IsGamePaused;
        return isWanted && Profiler.IsFrameKept(timeline.FrameNumber);
    }
}
