// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const int GameThread = 0;
    private const int GameLaneCount = 5;
    private const int BlockColorCount = 12;
    private const float HeaderHeight = UiSizes.RowHeight;
    private const float GameLaneHeight = 12;
    private const float GameRowHeight = (GameLaneCount * GameLaneHeight) + UiSizes.Space1;
    private const float WorkerRowHeight = UiSizes.RowHeight;
    private const float WorkerBlockHeight = 16;
    private const float TimesHeight = UiSizes.RowHeight;
    private const float NamesWidth = 80;
    private const float BusyWidth = 48;
    private const float SmallestBlockWidth = 1;
    private const float BlockGap = 1;
    private const float BlockNamePadding = 3;
    private const float SmallestNameWidth = 8;
    private const float BlockNameScale = 10f / 12;
    private const float SmallestTimeWidth = 72;
    private const float LineWidth = 1;
    private const float RoomAfterTheTarget = 1.15f;
    private const float RoomAfterTheFrame = 1.02f;
    private const double SecondsAt60 = 1.0 / 60;
    private const double SecondsAt30 = 1.0 / 30;
    private const double MillisecondsPerSecond = 1000;
    private const double PercentPerShare = 100;

    private static readonly TimeSpan TimePerFrameShown = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 4);

    private static Vector4 BandAt60 => new(0x1F / 255f, 0x33 / 255f, 0x24 / 255f, 1);

    private static Vector4 BandAt30 => new(0x22 / 255f, 0x28 / 255f, 0x4A / 255f, 1);

    private static Vector4 BandBelow30 => new(0x3B / 255f, 0x1F / 255f, 0x22 / 255f, 1);

    internal static void SwitchTimeline(ref DevUiTimeline timeline, bool isShown)
    {
        timeline = default;
        timeline.IsShown = isShown;
        Profiler.RecordForTimeline(isShown);
    }

    private static void ShowTimeline(ref UiState state, in GpuViewport gameArea)
    {
        ref var timeline = ref state.Timeline;
        var isTimeForTheNext = state.Time - timeline.FrameShownAt >= TimePerFrameShown;
        var isKept = Profiler.TryGetFrame(timeline.FrameNumber, out _, out _);
        var isLosingMore = Profiler.CountLostEvents(timeline.FrameNumber) > timeline.LostCount;
        if (isTimeForTheNext || !isKept || isLosingMore)
        {
            timeline.FrameNumber = Profiler.TimedFrameCount;
            timeline.FrameShownAt = state.Time;
            timeline.LostCount = Profiler.CountLostEvents(timeline.FrameNumber);
        }

        var layout = default(DevUiTimelineLayout);
        layout.FrameNumber = timeline.FrameNumber;
        if (!Profiler.TryGetFrame(layout.FrameNumber, out layout.StartTicks, out layout.EndTicks))
        {
            return;
        }

        LayOutTimeline(ref layout, gameArea);
        AddTimelineWindow(ref state, layout);
        AddBands(layout);
        AddTimes(ref state, layout);
        AddThread(
            ref state,
            layout,
            GameThread,
            layout.Tracks.Position.Y);
        for (var worker = 1; worker <= layout.WorkerCount; worker++)
        {
            AddThread(
                ref state,
                layout,
                worker,
                GetWorkerTop(layout, worker));
        }

        AddFrameEnd(layout);
    }

    private static void LayOutTimeline(ref DevUiTimelineLayout layout, in GpuViewport gameArea)
    {
        var safeArea = GameUi.GetSafeArea(gameArea);
        var areaPosition = safeArea.Position / Ui.Scale;
        var areaSize = safeArea.Size / Ui.Scale;
        var heightWithoutWorkers = HeaderHeight + GameRowHeight + TimesHeight;
        var workerRoom = (int)((areaSize.Y - heightWithoutWorkers) / WorkerRowHeight);
        layout.WorkerCount = Math.Clamp(Profiler.ThreadCount - 1, 0, Math.Max(workerRoom, 0));
        var height = heightWithoutWorkers + (layout.WorkerCount * WorkerRowHeight);
        layout.Window = new UiRectangle
        {
            Position = areaPosition + new Vector2(0, areaSize.Y - height),
            Size = new Vector2(areaSize.X, height)
        };
        layout.Tracks = new UiRectangle
        {
            Position = layout.Window.Position + new Vector2(NamesWidth, HeaderHeight),
            Size = new Vector2(Math.Max(areaSize.X - NamesWidth - BusyWidth, 1), height - HeaderHeight - TimesHeight)
        };
        var ticksAt60 = SecondsAt60 * Stopwatch.Frequency;
        var shownTicks = Math.Max(ticksAt60 * RoomAfterTheTarget, (layout.EndTicks - layout.StartTicks) * RoomAfterTheFrame);
        layout.PixelsPerTick = layout.Tracks.Size.X / shownTicks;
    }

    private static void AddTimelineWindow(ref UiState state, in DevUiTimelineLayout layout)
    {
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(UiSizes.RadiusMedium),
            BorderWidth = UiSizes.BorderWidth,
            BorderColor = Ui.Colors.BorderStrong
        };
        Ui.AddRectangle(layout.Window, Ui.Colors.BackgroundPanel, options);

        var textTop = (HeaderHeight - UiTextStyles.LabelHeight) / 2;
        var position = layout.Window.Position + new Vector2(UiSizes.Space2, textTop);
        AddHeaderText(ref position, "Timeline"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);

        var frameTicks = layout.EndTicks - layout.StartTicks;
        var budgetTicks = Profiler.FrameTimeBudgetTicks;
        state.Text.Clear();
        _ = state.Text.AppendFormat("Frame {0}   {1:F2} ms"u8, layout.FrameNumber, GetMilliseconds(frameTicks));
        if (budgetTicks > 0)
        {
            _ = state.Text.AppendFormat(" of {0:F2} ms"u8, GetMilliseconds(budgetTicks));
        }

        var isOverBudget = budgetTicks > 0 && frameTicks > budgetTicks;
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, isOverBudget ? Ui.Colors.Warning : Ui.Colors.Text);
        if (isOverBudget)
        {
            AddHeaderText(ref position, "over budget"u8, UiTextStyle.Label, Ui.Colors.Warning);
        }

        AddWhatIsLeftOut(ref state, ref position, layout);
    }

    private static void AddWhatIsLeftOut(
        ref UiState state,
        ref Vector2 position,
        in DevUiTimelineLayout layout)
    {
        var lostCount = state.Timeline.LostCount;
        if (lostCount > 0)
        {
            state.Text.Clear();
            _ = state.Text.AppendFormat("{0} blocks and batches left out"u8, lostCount);
            AddHeaderText(ref position, state.Text, UiTextStyle.Label, Ui.Colors.Warning);
        }

        var hiddenWorkerCount = Profiler.ThreadCount - 1 - layout.WorkerCount;
        if (hiddenWorkerCount > 0)
        {
            state.Text.Clear();
            _ = state.Text.AppendFormat("{0} more workers"u8, hiddenWorkerCount);
            AddHeaderText(ref position, state.Text, UiTextStyle.Label, Ui.Colors.TextMuted);
        }
    }

    private static void AddHeaderText(
        ref Vector2 position,
        StringSpan text,
        UiTextStyle style,
        Vector4 color)
    {
        Ui.AddText(position, text, style, color);
        position.X += Ui.MeasureText(text, style).X + UiSizes.Space4;
    }

    private static void AddBands(in DevUiTimelineLayout layout)
    {
        var endOf60 = GetLeft(layout, layout.StartTicks + (SecondsAt60 * Stopwatch.Frequency));
        var endOf30 = GetLeft(layout, layout.StartTicks + (SecondsAt30 * Stopwatch.Frequency));
        var right = layout.Tracks.Position.X + layout.Tracks.Size.X;
        AddBand(layout, layout.Tracks.Position.X, Math.Min(endOf60, right), BandAt60);
        AddBand(layout, endOf60, Math.Min(endOf30, right), BandAt30);
        AddBand(layout, endOf30, right, BandBelow30);
    }

    private static void AddBand(
        in DevUiTimelineLayout layout,
        float left,
        float right,
        Vector4 color)
    {
        if (left >= right)
        {
            return;
        }

        var band = new UiRectangle
        {
            Position = new Vector2(left, layout.Tracks.Position.Y),
            Size = new Vector2(right - left, layout.Tracks.Size.Y)
        };
        Ui.AddRectangle(band, color);
    }

    private static void AddTimes(ref UiState state, in DevUiTimelineLayout layout)
    {
        var ticksPerMillisecond = Stopwatch.Frequency / MillisecondsPerSecond;
        var pixelsPerMillisecond = layout.PixelsPerTick * ticksPerMillisecond;
        var step = GetTimeStep(SmallestTimeWidth / pixelsPerMillisecond);
        var shownMilliseconds = layout.Tracks.Size.X / pixelsPerMillisecond;
        var textTop = layout.Tracks.Position.Y + layout.Tracks.Size.Y + ((TimesHeight - UiTextStyles.LabelHeight) / 2);
        for (var time = 0L; time < shownMilliseconds; time += step)
        {
            var left = GetLeft(layout, layout.StartTicks + (time * ticksPerMillisecond));
            AddLine(layout, left, Ui.Colors.Divider);
            state.Text.Clear();
            _ = state.Text.AppendFormat("{0} ms"u8, time);
            Ui.AddText(new Vector2(left, textTop), state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        }
    }

    private static long GetTimeStep(double smallest)
    {
        var step = 1L;
        while (step * 5 < smallest)
        {
            step *= 10;
        }

        if (step >= smallest)
        {
            return step;
        }

        return step * 2 >= smallest ? step * 2 : step * 5;
    }

    private static void AddFrameEnd(in DevUiTimelineLayout layout)
    {
        AddLine(layout, GetLeft(layout, layout.EndTicks), Ui.Colors.Text);
    }

    private static void AddLine(
        in DevUiTimelineLayout layout,
        float left,
        Vector4 color)
    {
        var line = new UiRectangle
        {
            Position = new Vector2(left, layout.Tracks.Position.Y),
            Size = new Vector2(LineWidth, layout.Tracks.Size.Y)
        };
        Ui.AddRectangle(line, color);
    }
}
