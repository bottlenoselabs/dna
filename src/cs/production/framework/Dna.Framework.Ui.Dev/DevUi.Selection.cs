// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void HandleTimeHistoryKey(
        ref DevUiTimeHistory timeHistory,
        Key key,
        bool isRepeated)
    {
        LetGoOfAForgottenFrame(ref timeHistory);
        switch (key)
        {
            case Key.LeftArrow:
                SelectInThread(ref timeHistory, -1);
                break;
            case Key.RightArrow:
                SelectInThread(ref timeHistory, 1);
                break;
            case Key.UpArrow:
                SelectInOtherThread(ref timeHistory, -1);
                break;
            case Key.DownArrow:
                SelectInOtherThread(ref timeHistory, 1);
                break;
            case Key.LeftBracket:
                ChooseNextFrame(ref timeHistory, -1);
                break;
            case Key.RightBracket:
                ChooseNextFrame(ref timeHistory, 1);
                break;
            case Key.S:
                ChooseFrame(ref timeHistory, Profiler.FindSlowestFrame());
                break;
            case Key.Enter when !isRepeated:
                timeHistory.IsOnlyThisNameShown = timeHistory.IsBlockSelected && !timeHistory.IsOnlyThisNameShown;
                break;
            case Key.Z when !isRepeated:
                timeHistory.Zoom = GetNextZoom(timeHistory);
                break;
            case Key.Escape:
                LetGo(ref timeHistory);
                timeHistory.IsFocused = false;
                break;
        }
    }

    private static DevUiTimeHistoryZoom GetNextZoom(in DevUiTimeHistory timeHistory)
    {
        return timeHistory.Zoom switch
        {
            DevUiTimeHistoryZoom.WholeFrame => DevUiTimeHistoryZoom.Targets,
            DevUiTimeHistoryZoom.Targets when timeHistory.IsAnythingSelected => DevUiTimeHistoryZoom.CloseUp,
            _ => DevUiTimeHistoryZoom.WholeFrame
        };
    }

    private static void LetGo(ref DevUiTimeHistory timeHistory)
    {
        LetGoOfTheBlock(ref timeHistory);
        timeHistory.IsFrameChosen = false;
        HoldShownFrame(timeHistory);
    }

    private static void LetGoOfTheBlock(ref DevUiTimeHistory timeHistory)
    {
        timeHistory.IsBlockSelected = false;
        timeHistory.SelectedStage = ProfilerStage.None;
        timeHistory.IsOnlyThisNameShown = false;
        if (timeHistory.Zoom == DevUiTimeHistoryZoom.CloseUp)
        {
            timeHistory.Zoom = DevUiTimeHistoryZoom.WholeFrame;
        }
    }

    private static void LetGoOfAForgottenFrame(ref DevUiTimeHistory timeHistory)
    {
        if (!Profiler.IsFrameKept(timeHistory.FrameNumber))
        {
            LetGo(ref timeHistory);
        }
    }

    private static ref readonly ProfilerEvent GetSelected(in DevUiTimeHistory timeHistory)
    {
        return ref Profiler.GetEvents(timeHistory.FrameNumber, timeHistory.SelectedThread)[timeHistory.SelectedIndex];
    }

    private static ProfilerStageTime GetSelectedTime(in DevUiTimeHistory timeHistory)
    {
        if (!timeHistory.IsBlockSelected)
        {
            return Profiler.GetStageTime(timeHistory.FrameNumber, timeHistory.SelectedStage);
        }

        ref readonly var selected = ref GetSelected(timeHistory);
        return new ProfilerStageTime
        {
            StartTicks = selected.StartTicks,
            EndTicks = selected.EndTicks
        };
    }

    private static void SelectInThread(ref DevUiTimeHistory timeHistory, int direction)
    {
        if (timeHistory.SelectedStage != ProfilerStage.None)
        {
            SelectInStageRow(ref timeHistory, direction);
            return;
        }

        if (!timeHistory.IsBlockSelected)
        {
            SelectInOtherThread(ref timeHistory, 1);
            return;
        }

        var thread = timeHistory.SelectedThread;
        var selected = timeHistory.SelectedIndex;
        var next = selected;
        var events = Profiler.GetEvents(timeHistory.FrameNumber, thread);
        for (var i = 0; i < events.Length; i++)
        {
            var isInDirection = CompareStarts(events, i, selected) == direction;
            var isNearer = next == selected || CompareStarts(events, i, next) == -direction;
            if (isInDirection && isNearer && IsInnermost(events, i))
            {
                next = i;
            }
        }

        Select(ref timeHistory, thread, next);
    }

    private static int CompareStarts(
        ReadOnlySpan<ProfilerEvent> events,
        int index,
        int other)
    {
        var order = events[index].StartTicks.CompareTo(events[other].StartTicks);
        return Math.Sign(order == 0 ? index.CompareTo(other) : order);
    }

    private static void SelectInOtherThread(ref DevUiTimeHistory timeHistory, int direction)
    {
        var thread = GameThread;
        var startTicks = 0L;
        if (timeHistory.IsAnythingSelected)
        {
            var selectedRow = timeHistory.IsBlockSelected ? timeHistory.SelectedThread : GetStageRow(timeHistory.SelectedStage);
            thread = selectedRow + direction;
            startTicks = GetSelectedTime(timeHistory).StartTicks;
        }
        else if (!Profiler.IsFrameKept(timeHistory.FrameNumber))
        {
            ShowNewestFrame(ref timeHistory);
        }

        while (thread >= FirstStageRow && thread < Profiler.ThreadCount)
        {
            var stage = thread < GameThread ? FindStageOfRow(timeHistory.FrameNumber, thread) : ProfilerStage.None;
            if (stage != ProfilerStage.None)
            {
                SelectStage(ref timeHistory, stage);
                return;
            }

            var hasRow = thread <= GameThread || State.Layout.WorkerCount > 0;
            if (hasRow && TryFindNearest(
                timeHistory.FrameNumber,
                thread,
                startTicks,
                out var index))
            {
                Select(ref timeHistory, thread, index);
                return;
            }

            thread += direction;
        }
    }

    private static bool TryFindNearest(
        long frameNumber,
        int thread,
        long startTicks,
        out int nearest)
    {
        nearest = 0;
        var smallestDistance = long.MaxValue;
        var events = Profiler.GetEvents(frameNumber, thread);
        for (var i = 0; i < events.Length; i++)
        {
            var distance = Math.Abs(events[i].StartTicks - startTicks);
            if (distance < smallestDistance && IsInnermost(events, i))
            {
                smallestDistance = distance;
                nearest = i;
            }
        }

        return smallestDistance != long.MaxValue;
    }

    private static bool IsInnermost(ReadOnlySpan<ProfilerEvent> events, int index)
    {
        return index == 0 || events[index - 1].Depth <= events[index].Depth;
    }

    private static void Select(
        ref DevUiTimeHistory timeHistory,
        int thread,
        int index)
    {
        timeHistory.IsBlockSelected = true;
        timeHistory.SelectedStage = ProfilerStage.None;
        HoldShownFrame(timeHistory);
        timeHistory.SelectedThread = thread;
        timeHistory.SelectedIndex = index;
        timeHistory.SelectedName = GetSelected(timeHistory).Name;
        CountSameName(ref timeHistory);
    }

    private static void CountSameName(ref DevUiTimeHistory timeHistory)
    {
        timeHistory.SameNameCount = 0;
        timeHistory.SameNameTicks = 0;
        for (var thread = 0; thread < Profiler.ThreadCount; thread++)
        {
            var events = Profiler.GetEvents(timeHistory.FrameNumber, thread);
            var countedFrom = long.MaxValue;
            for (var i = events.Length - 1; i >= 0; i--)
            {
                ref readonly var added = ref events[i];
                if (added.Name == timeHistory.SelectedName)
                {
                    timeHistory.SameNameCount++;
                    timeHistory.SameNameTicks += Math.Max(Math.Min(added.EndTicks, countedFrom) - added.StartTicks, 0);
                    countedFrom = Math.Min(countedFrom, added.StartTicks);
                }
            }
        }
    }
}
