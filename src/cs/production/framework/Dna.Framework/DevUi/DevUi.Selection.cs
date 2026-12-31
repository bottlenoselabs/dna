// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void HandleTimelineKey(
        ref DevUiTimeline timeline,
        Key key,
        bool isRepeated)
    {
        switch (key)
        {
            case Key.LeftArrow:
                SelectInThread(ref timeline, -1);
                break;
            case Key.RightArrow:
                SelectInThread(ref timeline, 1);
                break;
            case Key.UpArrow:
                SelectInOtherThread(ref timeline, -1);
                break;
            case Key.DownArrow:
                SelectInOtherThread(ref timeline, 1);
                break;
            case Key.Z when !isRepeated:
                timeline.Zoom = GetNextZoom(timeline);
                break;
            case Key.P when !isRepeated:
                timeline.IsPauseSwitched = !timeline.IsPauseSwitched;
                break;
            case Key.Escape:
                LetGo(ref timeline);
                timeline.IsFocused = false;
                break;
        }
    }

    private static DevUiTimelineZoom GetNextZoom(in DevUiTimeline timeline)
    {
        return timeline.Zoom switch
        {
            DevUiTimelineZoom.WholeFrame => DevUiTimelineZoom.Targets,
            DevUiTimelineZoom.Targets when timeline.IsBlockSelected => DevUiTimelineZoom.CloseUp,
            _ => DevUiTimelineZoom.WholeFrame
        };
    }

    private static void LetGo(ref DevUiTimeline timeline)
    {
        timeline.IsBlockSelected = false;
        if (timeline.Zoom == DevUiTimelineZoom.CloseUp)
        {
            timeline.Zoom = DevUiTimelineZoom.WholeFrame;
        }

        HoldShownFrame(ref timeline);
    }

    private static void SelectInThread(ref DevUiTimeline timeline, int direction)
    {
        if (!timeline.IsBlockSelected)
        {
            SelectInOtherThread(ref timeline, 1);
            return;
        }

        var thread = timeline.SelectedThread;
        var selectedNumber = timeline.SelectedNumber;
        var nextNumber = selectedNumber;
        var count = Profiler.FindEvents(timeline.FrameNumber, thread, out var firstNumber, out _);
        for (var number = firstNumber; number < firstNumber + count; number++)
        {
            var isInDirection = CompareStarts(thread, number, selectedNumber) == direction;
            var isNearer = nextNumber == selectedNumber || CompareStarts(thread, number, nextNumber) == -direction;
            if (isInDirection && isNearer && IsInnermost(thread, number, firstNumber))
            {
                nextNumber = number;
            }
        }

        Select(ref timeline, thread, nextNumber);
    }

    private static int CompareStarts(
        int thread,
        long number,
        long other)
    {
        var order = Profiler.GetEvent(thread, number).StartTicks.CompareTo(Profiler.GetEvent(thread, other).StartTicks);
        return Math.Sign(order == 0 ? number.CompareTo(other) : order);
    }

    private static void SelectInOtherThread(ref DevUiTimeline timeline, int direction)
    {
        var thread = GameThread;
        var startTicks = 0L;
        if (timeline.IsBlockSelected)
        {
            thread = timeline.SelectedThread + direction;
            startTicks = Profiler.GetEvent(timeline.SelectedThread, timeline.SelectedNumber).StartTicks;
        }
        else if (!Profiler.TryGetFrame(timeline.FrameNumber, out _, out _))
        {
            timeline.FrameNumber = Profiler.NewestFrameNumber;
        }

        while (thread >= GameThread && thread < Profiler.ThreadCount)
        {
            if (thread <= timeline.ShownWorkerCount && TryFindNearest(
                timeline.FrameNumber,
                thread,
                startTicks,
                out var number))
            {
                Select(ref timeline, thread, number);
                return;
            }

            thread += direction;
        }
    }

    private static bool TryFindNearest(
        long frameNumber,
        int thread,
        long startTicks,
        out long nearest)
    {
        nearest = 0;
        var smallestDistance = long.MaxValue;
        var count = Profiler.FindEvents(frameNumber, thread, out var firstNumber, out _);
        for (var number = firstNumber; number < firstNumber + count; number++)
        {
            var distance = Math.Abs(Profiler.GetEvent(thread, number).StartTicks - startTicks);
            if (distance < smallestDistance && IsInnermost(thread, number, firstNumber))
            {
                smallestDistance = distance;
                nearest = number;
            }
        }

        return smallestDistance != long.MaxValue;
    }

    private static bool IsInnermost(
        int thread,
        long number,
        long firstNumber)
    {
        return number == firstNumber || Profiler.GetEvent(thread, number - 1).Depth <= Profiler.GetEvent(thread, number).Depth;
    }

    private static void Select(
        ref DevUiTimeline timeline,
        int thread,
        long number)
    {
        timeline.IsBlockSelected = true;
        HoldShownFrame(ref timeline);
        timeline.SelectedThread = thread;
        timeline.SelectedNumber = number;
        CountSameName(ref timeline);
    }

    private static void CountSameName(ref DevUiTimeline timeline)
    {
        timeline.SameNameCount = 0;
        timeline.SameNameTicks = 0;
        ref readonly var selected = ref Profiler.GetEvent(timeline.SelectedThread, timeline.SelectedNumber);
        for (var thread = 0; thread < Profiler.ThreadCount; thread++)
        {
            var count = Profiler.FindEvents(timeline.FrameNumber, thread, out var firstNumber, out _);
            var countedFrom = long.MaxValue;
            for (var number = firstNumber + count - 1; number >= firstNumber; number--)
            {
                ref readonly var added = ref Profiler.GetEvent(thread, number);
                if (added.Name == selected.Name)
                {
                    timeline.SameNameCount++;
                    timeline.SameNameTicks += Math.Max(Math.Min(added.EndTicks, countedFrom) - added.StartTicks, 0);
                    countedFrom = Math.Min(countedFrom, added.StartTicks);
                }
            }
        }
    }
}
