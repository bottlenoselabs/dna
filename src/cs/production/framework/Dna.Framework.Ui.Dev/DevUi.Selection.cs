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
        LetGoOfAForgottenFrame(ref timeline);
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
            case Key.LeftBracket:
                ChooseNextFrame(ref timeline, -1);
                break;
            case Key.RightBracket:
                ChooseNextFrame(ref timeline, 1);
                break;
            case Key.S:
                ChooseFrame(ref timeline, Profiler.FindSlowestFrame());
                break;
            case Key.Enter when !isRepeated:
                timeline.IsOnlyThisNameShown = timeline.IsBlockSelected && !timeline.IsOnlyThisNameShown;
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
            DevUiTimelineZoom.Targets when timeline.IsAnythingSelected => DevUiTimelineZoom.CloseUp,
            _ => DevUiTimelineZoom.WholeFrame
        };
    }

    private static void LetGo(ref DevUiTimeline timeline)
    {
        LetGoOfTheBlock(ref timeline);
        timeline.IsFrameChosen = false;
        HoldShownFrame(timeline);
    }

    private static void LetGoOfTheBlock(ref DevUiTimeline timeline)
    {
        timeline.IsBlockSelected = false;
        timeline.SelectedStage = ProfilerStage.None;
        timeline.IsOnlyThisNameShown = false;
        if (timeline.Zoom == DevUiTimelineZoom.CloseUp)
        {
            timeline.Zoom = DevUiTimelineZoom.WholeFrame;
        }
    }

    private static void LetGoOfAForgottenFrame(ref DevUiTimeline timeline)
    {
        if (!Profiler.IsFrameKept(timeline.FrameNumber))
        {
            LetGo(ref timeline);
        }
    }

    private static ref readonly ProfilerEvent GetSelected(in DevUiTimeline timeline)
    {
        return ref Profiler.GetEvents(timeline.FrameNumber, timeline.SelectedThread)[timeline.SelectedIndex];
    }

    private static ProfilerStageTime GetSelectedTime(in DevUiTimeline timeline)
    {
        if (!timeline.IsBlockSelected)
        {
            return Profiler.GetStageTime(timeline.FrameNumber, timeline.SelectedStage);
        }

        ref readonly var selected = ref GetSelected(timeline);
        return new ProfilerStageTime
        {
            StartTicks = selected.StartTicks,
            EndTicks = selected.EndTicks
        };
    }

    private static void SelectInThread(ref DevUiTimeline timeline, int direction)
    {
        if (timeline.SelectedStage != ProfilerStage.None)
        {
            SelectInStageRow(ref timeline, direction);
            return;
        }

        if (!timeline.IsBlockSelected)
        {
            SelectInOtherThread(ref timeline, 1);
            return;
        }

        var thread = timeline.SelectedThread;
        var selected = timeline.SelectedIndex;
        var next = selected;
        var events = Profiler.GetEvents(timeline.FrameNumber, thread);
        for (var i = 0; i < events.Length; i++)
        {
            var isInDirection = CompareStarts(events, i, selected) == direction;
            var isNearer = next == selected || CompareStarts(events, i, next) == -direction;
            if (isInDirection && isNearer && IsInnermost(events, i))
            {
                next = i;
            }
        }

        Select(ref timeline, thread, next);
    }

    private static int CompareStarts(
        ReadOnlySpan<ProfilerEvent> events,
        int index,
        int other)
    {
        var order = events[index].StartTicks.CompareTo(events[other].StartTicks);
        return Math.Sign(order == 0 ? index.CompareTo(other) : order);
    }

    private static void SelectInOtherThread(ref DevUiTimeline timeline, int direction)
    {
        var thread = GameThread;
        var startTicks = 0L;
        if (timeline.IsAnythingSelected)
        {
            var selectedRow = timeline.IsBlockSelected ? timeline.SelectedThread : GetStageRow(timeline.SelectedStage);
            thread = selectedRow + direction;
            startTicks = GetSelectedTime(timeline).StartTicks;
        }
        else if (!Profiler.IsFrameKept(timeline.FrameNumber))
        {
            ShowNewestFrame(ref timeline);
        }

        while (thread >= FirstStageRow && thread < Profiler.ThreadCount)
        {
            var stage = thread < GameThread ? FindStageOfRow(timeline.FrameNumber, thread) : ProfilerStage.None;
            if (stage != ProfilerStage.None)
            {
                SelectStage(ref timeline, stage);
                return;
            }

            var hasRow = thread <= GameThread || State.Layout.WorkerCount > 0;
            if (hasRow && TryFindNearest(
                timeline.FrameNumber,
                thread,
                startTicks,
                out var index))
            {
                Select(ref timeline, thread, index);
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
        ref DevUiTimeline timeline,
        int thread,
        int index)
    {
        timeline.IsBlockSelected = true;
        timeline.SelectedStage = ProfilerStage.None;
        HoldShownFrame(timeline);
        timeline.SelectedThread = thread;
        timeline.SelectedIndex = index;
        timeline.SelectedName = GetSelected(timeline).Name;
        CountSameName(ref timeline);
    }

    private static void CountSameName(ref DevUiTimeline timeline)
    {
        timeline.SameNameCount = 0;
        timeline.SameNameTicks = 0;
        for (var thread = 0; thread < Profiler.ThreadCount; thread++)
        {
            var events = Profiler.GetEvents(timeline.FrameNumber, thread);
            var countedFrom = long.MaxValue;
            for (var i = events.Length - 1; i >= 0; i--)
            {
                ref readonly var added = ref events[i];
                if (added.Name == timeline.SelectedName)
                {
                    timeline.SameNameCount++;
                    timeline.SameNameTicks += Math.Max(Math.Min(added.EndTicks, countedFrom) - added.StartTicks, 0);
                    countedFrom = Math.Min(countedFrom, added.StartTicks);
                }
            }
        }
    }
}
