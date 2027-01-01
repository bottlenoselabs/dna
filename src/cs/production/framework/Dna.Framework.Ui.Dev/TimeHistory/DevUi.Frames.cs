// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void ShowNewestFrame(ref DevUiTimeHistory timeHistory)
    {
        var newestDrawn = Profiler.FindNewestDrawnFrame();
        timeHistory.FrameNumber = newestDrawn == 0 ? Profiler.NewestFrameNumber : newestDrawn;
        Profiler.SetShownFrame(timeHistory.FrameNumber);
    }

    private static void ChooseNextFrame(ref DevUiTimeHistory timeHistory, int direction)
    {
        var isOlderThanTheLast = Profiler.NewestFrameNumber - timeHistory.FrameNumber >= Profiler.KeptFrameCount;
        if (isOlderThanTheLast && !IsShownFrameHeld(timeHistory))
        {
            ShowNewestFrame(ref timeHistory);
        }

        ChooseFrame(ref timeHistory, Profiler.FindNextFrame(timeHistory.FrameNumber, direction));
    }

    private static void ChooseFrame(ref DevUiTimeHistory timeHistory, long number)
    {
        if (!Profiler.TryGetFrame(number, out var startTicks, out _))
        {
            return;
        }

        var index = 0;
        var isBlockMoved = timeHistory.IsBlockSelected && number != timeHistory.FrameNumber;
        var isBlockFound = isBlockMoved && TryFindSelectedIn(
            timeHistory,
            number,
            startTicks,
            out index);
        var stage = timeHistory.SelectedStage;
        var isStageMissing = stage != ProfilerStage.None && !IsStageShown(stage, Profiler.GetStageTime(number, stage));
        timeHistory.IsFrameChosen = true;
        timeHistory.FrameNumber = number;
        HoldShownFrame(timeHistory);
        if (isBlockFound)
        {
            Select(ref timeHistory, timeHistory.SelectedThread, index);
        }
        else if (isBlockMoved || isStageMissing)
        {
            LetGoOfTheBlock(ref timeHistory);
        }
    }

    private static bool TryFindSelectedIn(
        in DevUiTimeHistory timeHistory,
        long number,
        long startTicks,
        out int index)
    {
        _ = Profiler.TryGetFrame(timeHistory.FrameNumber, out var shownStartTicks, out _);
        ref readonly var selected = ref GetSelected(timeHistory);
        var wantedTicks = startTicks + selected.StartTicks - shownStartTicks;
        index = 0;
        var smallestDistance = long.MaxValue;
        var events = Profiler.GetEvents(number, timeHistory.SelectedThread);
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
            timeHistory.SelectedThread,
            wantedTicks,
            out index);
    }

    private static void HoldShownFrame(in DevUiTimeHistory timeHistory)
    {
        Profiler.HoldFrames(IsShownFrameHeld(timeHistory) && !AreFramesAfterTheCaughtMissing(timeHistory));
    }

    private static bool IsShownFrameHeld(in DevUiTimeHistory timeHistory)
    {
        var isWanted = timeHistory.IsFrameChosen || timeHistory.IsAnythingSelected || State.Pause.IsGamePaused;
        return isWanted && Profiler.IsFrameKept(timeHistory.FrameNumber);
    }
}
