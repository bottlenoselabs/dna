// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const int GameThread = 0;
    private const int GameLaneCount = 5;
    private const int TargetFrameRate = 60;
    private const int AcceptableFrameRate = 30;
    private const float SurfaceOpacity = 0.8f;
    private const float GrayOpacity = 0.55f;
    private const float HeaderHeight = 28;
    private const float BandNamesHeight = 18;
    private const float GameLaneHeight = 12;
    private const float GameBlockHeight = 11;
    private const float GameRowPadding = 3;
    private const float GameRowHeight = (GameLaneCount * GameLaneHeight) + (GameRowPadding * 2);
    private const float SmallestThreadRowHeight = 10;
    private const float SmallestBlockHeight = 6;
    private const float SmallestNamedBlockHeight = 10;
    private const float TimesHeight = 20;
    private const float TimeMarkHeight = 4;
    private const float NamesWidth = 96;
    private const float BusyWidth = 44;
    private const float SmallestBlockWidth = 1;
    private const float SmallestBlockWidthWithAGap = 3;
    private const float BlockGap = 1;
    private const float BlockNamePadding = 3;
    private const float SmallestNamedBlockWidth = 48;
    private const float SmallestNamedBandWidth = 40;
    private const float SmallestTimeWidth = 76;
    private const float CaptionScale = 11f / 12;
    private const float SmallNameScale = 9f / 12;
    private const float SmallestRowHeightWithFullNames = 14;
    private const float LineWidth = 1;
    private const float FrameEndWidth = 2;
    private const float FocusWidth = 2;
    private const float RoomAfterTheFrame = 1.02f;
    private const float RoomAfterTheTargets = 1.15f;
    private const float CloseUpBlockWidths = 12;
    private const float CloseUpsPerFrame = 40;
    private const float ShareBeforeACloseUp = 0.35f;
    private const double MicrosecondsPerSecond = 1_000_000;
    private const double MicrosecondsPerMillisecond = 1000;
    private const double PercentPerShare = 100;

    private static readonly TimeSpan TimePerFrameShown = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 4);

    private static void SwitchTimeHistory(ref DevUiState state, bool isShown)
    {
        ref var timeHistory = ref state.TimeHistory;
        timeHistory = default;
        timeHistory.IsShown = isShown;
        timeHistory.IsFocused = isShown;
        Profiler.SetShownFrame(0);
        HoldShownFrame(timeHistory);
        RecordIfWanted(state);
    }

    private static void ShowTimeHistory(ref UiState state, in GpuViewport gameArea)
    {
        ref var timeHistory = ref State.TimeHistory;
        KeepShownFrame(ref state, ref timeHistory);

        ref var layout = ref State.Layout;
        layout = default;
        layout.FrameNumber = timeHistory.FrameNumber;
        if (!Profiler.TryGetFrame(layout.FrameNumber, out layout.StartTicks, out layout.EndTicks))
        {
            return;
        }

        LayOutTimeHistory(ref layout, timeHistory, gameArea);
        timeHistory.FirstShownWorker = layout.FirstWorker;
        AddSurfaces(layout);
        AddHeader(ref state, layout);
        AddNotice(ref state, layout);
        AddBands(ref state, layout);
        AddTimes(ref state, layout);
        AddInfo(ref state, layout);
        AddLegend(layout);
        AddHints(layout, timeHistory);
        AddOutline(layout.Window, timeHistory.IsFocused);
        AddThreads(ref state, layout);
    }

    private static void KeepShownFrame(ref UiState state, ref DevUiTimeHistory timeHistory)
    {
        var isTimeForTheNext = state.Time - timeHistory.FrameShownAt >= TimePerFrameShown;
        if (IsShownFrameHeld(timeHistory))
        {
            return;
        }

        LetGoOfAForgottenFrame(ref timeHistory);
        if (isTimeForTheNext || !Profiler.IsFrameKept(timeHistory.FrameNumber))
        {
            ShowNewestFrame(ref timeHistory);
            timeHistory.FrameShownAt = state.Time;
        }
    }

    private static void LayOutTimeHistory(
        ref DevUiTimeHistoryLayout layout,
        in DevUiTimeHistory timeHistory,
        in GpuViewport gameArea)
    {
        layout.Window = GetSafeWindow(gameArea);
        var smallestHeight = HeaderHeight + BandNamesHeight + StageRowsHeight + GameRowHeight + SmallestThreadRowHeight + TimesHeight;
        var room = layout.Window.Size.Y - smallestHeight;
        layout.NoticeHeight = TakeRoom(ref room, IsCaughtFrameShown(timeHistory) ? NoticeHeight : 0);
        layout.HintsHeight = TakeRoom(ref room, timeHistory.IsFocused ? HintsHeight : 0);
        layout.InfoHeight = TakeRoom(ref room, timeHistory.IsFocused ? InfoHeight : 0);
        layout.LegendHeight = TakeRoom(ref room, GetLegendHeight(layout.Window.Size.X));
        var heightAboveTracks = HeaderHeight + layout.NoticeHeight + BandNamesHeight;
        var heightOutsideTracks = heightAboveTracks + TimesHeight + GetFooterHeight(layout);
        layout.Tracks = new UiRectangle
        {
            Position = layout.Window.Position + new Vector2(NamesWidth, heightAboveTracks),
            Size = new Vector2(
                Math.Max(layout.Window.Size.X - NamesWidth - BusyWidth, 1),
                Math.Max(layout.Window.Size.Y - heightOutsideTracks, 1))
        };

        var threadRoom = Math.Max(layout.Tracks.Size.Y - StageRowsHeight - GameRowHeight, 0);
        var largestWorkerCount = (int)(threadRoom / SmallestThreadRowHeight);
        layout.WorkerCount = Math.Clamp(Profiler.ThreadCount - 1, 0, largestWorkerCount);
        var threadRowHeight = MathF.Floor(threadRoom / Math.Max(layout.WorkerCount, 1));
        layout.ThreadRowHeight = Math.Clamp(threadRowHeight, SmallestThreadRowHeight, UiSizes.RowHeight);
        layout.FirstWorker = GetFirstWorker(layout, timeHistory);

        var shownTicks = GetShownTicks(ref layout, timeHistory);
        layout.PixelsPerTick = layout.Tracks.Size.X / shownTicks;
    }

    private static UiRectangle GetSafeWindow(in GpuViewport gameArea)
    {
        var safeArea = Ui.GetSafeArea(gameArea);
        var topLeft = RoundToPixels(safeArea.Position / Ui.Scale);
        var bottomRight = RoundToPixels((safeArea.Position + safeArea.Size) / Ui.Scale);
        return new UiRectangle
        {
            Position = topLeft,
            Size = bottomRight - topLeft
        };
    }

    private static int GetFirstWorker(in DevUiTimeHistoryLayout layout, in DevUiTimeHistory timeHistory)
    {
        var lastFirstWorker = Math.Max(Profiler.ThreadCount - layout.WorkerCount, 1);
        var firstWorker = Math.Clamp(timeHistory.FirstShownWorker, 1, lastFirstWorker);
        if (!timeHistory.IsBlockSelected || timeHistory.SelectedThread == GameThread || layout.WorkerCount == 0)
        {
            return firstWorker;
        }

        return Math.Clamp(firstWorker, timeHistory.SelectedThread - layout.WorkerCount + 1, timeHistory.SelectedThread);
    }

    private static double GetShownTicks(ref DevUiTimeHistoryLayout layout, in DevUiTimeHistory timeHistory)
    {
        double frameTicks = layout.EndTicks - layout.StartTicks;
        var gpu = Profiler.GetStageTime(layout.FrameNumber, ProfilerStage.Gpu);
        double lastTicks = Math.Max(layout.EndTicks, gpu.EndTicks);
        var wholeFrame = Math.Max((lastTicks - layout.StartTicks) * RoomAfterTheFrame, 1);
        layout.ShownStartTicks = layout.StartTicks;
        switch (timeHistory.Zoom)
        {
            case DevUiTimeHistoryZoom.Targets:
                return Math.Max((double)Stopwatch.Frequency / AcceptableFrameRate * RoomAfterTheTargets, wholeFrame);
            case DevUiTimeHistoryZoom.CloseUp:
                var selected = GetSelectedTime(timeHistory);
                var blockTicks = (selected.EndTicks - selected.StartTicks) * CloseUpBlockWidths;
                var shownTicks = Math.Min(Math.Max(blockTicks, frameTicks / CloseUpsPerFrame), wholeFrame);
                var wantedOffset = selected.StartTicks - layout.StartTicks - (shownTicks * ShareBeforeACloseUp);
                layout.ShownStartTicks = layout.StartTicks + Math.Clamp(wantedOffset, 0, wholeFrame - shownTicks);
                return shownTicks;
            default:
                return wholeFrame;
        }
    }

    private static float TakeRoom(ref float room, float height)
    {
        if (height > room)
        {
            return 0;
        }

        room -= height;
        return height;
    }

    private static float GetFooterHeight(in DevUiTimeHistoryLayout layout)
    {
        return layout.InfoHeight + layout.LegendHeight + layout.HintsHeight;
    }

    private static float GetPlotTop(in DevUiTimeHistoryLayout layout)
    {
        return layout.Window.Position.Y + HeaderHeight + layout.NoticeHeight;
    }

    private static Vector2 RoundToPixels(Vector2 position)
    {
        return new Vector2(MathF.Round(position.X), MathF.Round(position.Y));
    }

    private static void AddSurfaces(in DevUiTimeHistoryLayout layout)
    {
        var window = layout.Window;
        var tracks = layout.Tracks;
        var windowRight = window.Position.X + window.Size.X;
        var tracksRight = tracks.Position.X + tracks.Size.X;
        var tracksBottom = tracks.Position.Y + tracks.Size.Y;
        var headerBottom = window.Position.Y + HeaderHeight;
        var plotTop = GetPlotTop(layout);
        var hasFooter = GetFooterHeight(layout) > 0;

        AddSurface(
            window.Position,
            new Vector2(windowRight, headerBottom),
            Ui.Colors.BackgroundRaised,
            UiCorners.CreateRoundTop(UiSizes.RadiusMedium));
        if (layout.NoticeHeight > 0)
        {
            AddSurface(
                new Vector2(window.Position.X, headerBottom),
                new Vector2(windowRight, plotTop),
                Ui.Colors.BackgroundPanel,
                default);
        }

        AddSurface(
            new Vector2(window.Position.X, plotTop),
            new Vector2(tracks.Position.X, tracksBottom),
            Ui.Colors.BackgroundViewport,
            default);
        AddSurface(
            new Vector2(tracksRight, plotTop),
            new Vector2(windowRight, tracksBottom),
            Ui.Colors.BackgroundViewport,
            default);
        AddSurface(
            new Vector2(window.Position.X, tracksBottom),
            new Vector2(windowRight, tracksBottom + TimesHeight),
            Ui.Colors.BackgroundViewport,
            hasFooter ? default : UiCorners.CreateRoundBottom(UiSizes.RadiusMedium));
        if (hasFooter)
        {
            AddSurface(
                new Vector2(window.Position.X, tracksBottom + TimesHeight),
                window.Position + window.Size,
                Ui.Colors.BackgroundPanel,
                UiCorners.CreateRoundBottom(UiSizes.RadiusMedium));
        }
    }

    private static void AddSurface(
        Vector2 topLeft,
        Vector2 bottomRight,
        Color color,
        in UiCorners corners)
    {
        var surface = new UiRectangle
        {
            Position = topLeft,
            Size = bottomRight - topLeft
        };
        var options = new UiRectangleOptions { Corners = corners };
        Ui.AddRectangle(surface, color.WithOpacity(Ui.GetTargetOpacity(SurfaceOpacity)), options);
    }

    private static void AddOutline(in UiRectangle window, bool isFocused)
    {
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(UiSizes.RadiusMedium),
            BorderWidth = isFocused ? FocusWidth : UiSizes.BorderWidth,
            BorderColor = isFocused ? Ui.Colors.Accent : Ui.Colors.BorderStrong
        };
        Ui.AddRectangle(window, default, options);
    }

    private static void AddHeader(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        var textTop = (HeaderHeight - UiTextStyles.LabelHeight) / 2;
        var position = layout.Window.Position + new Vector2(UiSizes.Space2, textTop);
        AddRowLine(layout.Window, layout.Window.Position.Y + HeaderHeight);
        AddHeaderText(ref position, "Time history"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
        state.Text.Clear();
        _ = state.Text.AppendFormat("Frame {0}"u8, layout.FrameNumber);
        if (IsShownFrameHeld(State.TimeHistory))
        {
            var framePosition = Profiler.GetFramePosition(layout.FrameNumber, out var frameCount);
            _ = state.Text.AppendFormat(" ({0} of {1})"u8, framePosition, frameCount);
        }

        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        if (State.Pause.IsGamePaused)
        {
            AddHeaderText(ref position, "Paused"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
        }

        AddWhatIsLeftOut(ref state, ref position, layout);

        var frameTicks = Math.Max(layout.EndTicks - layout.StartTicks, 1);
        var frameRate = GetFrameRate(frameTicks);
        state.Text.Clear();
        AppendLength(ref state, frameTicks);
        var color = AppendMissedTarget(ref state, frameRate);
        if (frameRate >= TargetFrameRate)
        {
            _ = state.Text.AppendFormat(", within {0} FPS"u8, TargetFrameRate);
        }

        position.X = layout.Window.Position.X + layout.Window.Size.X - UiSizes.Space2 - Ui.MeasureText(state.Text, UiTextStyle.Value).X;
        Ui.AddText(position, state.Text, UiTextStyle.Value, color);
    }

    private static double GetFrameRate(long ticks)
    {
        return Math.Round((double)Stopwatch.Frequency / Math.Max(ticks, 1));
    }

    private static void AddWhatIsLeftOut(
        ref UiState state,
        ref Vector2 position,
        in DevUiTimeHistoryLayout layout)
    {
        var lostCount = Profiler.CountLostEvents(layout.FrameNumber);
        if (lostCount > 0)
        {
            state.Text.Clear();
            _ = state.Text.AppendFormat("{0} blocks and batches left out"u8, lostCount);
            AddHeaderText(ref position, state.Text, UiTextStyle.Label, Ui.Colors.Warning);
        }
    }

    private static void AddHeaderText(
        ref Vector2 position,
        StringSpan text,
        UiTextStyle style,
        Color color)
    {
        Ui.AddText(position, text, style, color);
        position.X += Ui.MeasureText(text, style).X + UiSizes.Space3;
    }

    private static void AddBands(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        var left = layout.Tracks.Position.X;
        var right = left + layout.Tracks.Size.X;
        var endOfTarget = Math.Clamp(GetLeft(layout, layout.StartTicks + ((double)Stopwatch.Frequency / TargetFrameRate)), left, right);
        var endOfAcceptable = Math.Clamp(GetLeft(layout, layout.StartTicks + ((double)Stopwatch.Frequency / AcceptableFrameRate)), left, right);

        state.Text.Clear();
        _ = state.Text.AppendFormat("Within {0} FPS"u8, TargetFrameRate);
        AddBand(
            layout,
            left,
            endOfTarget,
            DevUiColors.FrameTarget,
            state.Text);
        state.Text.Clear();
        _ = state.Text.AppendFormat("Within {0} FPS"u8, AcceptableFrameRate);
        AddBand(
            layout,
            endOfTarget,
            endOfAcceptable,
            DevUiColors.FrameAcceptable,
            state.Text);
        AddBand(
            layout,
            endOfAcceptable,
            right,
            DevUiColors.FrameSlow,
            "Too slow"u8);
    }

    private static void AddBand(
        in DevUiTimeHistoryLayout layout,
        float left,
        float right,
        Color color,
        StringSpan name)
    {
        if (left >= right)
        {
            return;
        }

        var tracks = layout.Tracks;
        var top = GetPlotTop(layout);
        AddSurface(
            new Vector2(left, top),
            new Vector2(right, tracks.Position.Y + tracks.Size.Y),
            color,
            default);
        if (left > tracks.Position.X)
        {
            var line = new UiRectangle
            {
                Position = new Vector2(left, top),
                Size = new Vector2(LineWidth, BandNamesHeight + tracks.Size.Y)
            };
            Ui.AddRectangle(line, Ui.Colors.TextMuted);
        }

        if (right - left < SmallestNamedBandWidth)
        {
            return;
        }

        var room = new UiRectangle
        {
            Position = new Vector2(left, top),
            Size = new Vector2(right - left, BandNamesHeight)
        };
        Ui.PushClip(room);
        AddCaption(room.Position + new Vector2(UiSizes.Space1, (BandNamesHeight - UiTextStyles.LabelHeight) / 2), name);
        Ui.PopClip();
    }

    private static void AddTimes(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        var ticksPerMicrosecond = Stopwatch.Frequency / MicrosecondsPerSecond;
        var pixelsPerMicrosecond = layout.PixelsPerTick * ticksPerMicrosecond;
        var step = GetTimeStep(SmallestTimeWidth / pixelsPerMicrosecond);
        var top = layout.Tracks.Position.Y + layout.Tracks.Size.Y;
        var right = layout.Tracks.Position.X + layout.Tracks.Size.X;
        AddRowLine(layout.Window, top);
        var firstTime = (long)Math.Ceiling((layout.ShownStartTicks - layout.StartTicks) / ticksPerMicrosecond / step) * step;
        for (var time = firstTime; ; time += step)
        {
            var left = GetLeft(layout, layout.StartTicks + (time * ticksPerMicrosecond));
            state.Text.Clear();
            AppendTime(ref state, time, step);
            var width = Ui.MeasureText(state.Text, UiTextStyle.Value).X * CaptionScale;
            if (left + BlockNamePadding + width > right)
            {
                return;
            }

            var mark = new UiRectangle
            {
                Position = new Vector2(left, top),
                Size = new Vector2(LineWidth, TimeMarkHeight)
            };
            Ui.AddRectangle(mark, Ui.Colors.TextMuted);
            AddCaption(new Vector2(left + BlockNamePadding, top + ((TimesHeight - UiTextStyles.LabelHeight) / 2)), state.Text);
        }
    }

    private static void AppendTime(
        ref UiState state,
        long microseconds,
        long step)
    {
        const long MicrosecondsWithATenth = 100;
        if (step < MicrosecondsWithATenth)
        {
            _ = state.Text.AppendFormat("{0} µs"u8, microseconds);
            return;
        }

        var milliseconds = microseconds / MicrosecondsPerMillisecond;
        _ = step < MicrosecondsPerMillisecond ? state.Text.AppendFormat("{0:F1} ms"u8, milliseconds) : state.Text.AppendFormat("{0:F0} ms"u8, milliseconds);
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

    private static void AddCaption(Vector2 position, StringSpan text)
    {
        Ui.AddText(
            position,
            text,
            UiTextStyle.Value,
            CaptionScale,
            Ui.Colors.TextMuted);
    }

    private static void AddRowLine(in UiRectangle window, float top)
    {
        var line = new UiRectangle
        {
            Position = new Vector2(window.Position.X + UiSizes.BorderWidth, top),
            Size = new Vector2(window.Size.X - (UiSizes.BorderWidth * 2), LineWidth)
        };
        Ui.AddRectangle(line, Ui.Colors.Divider);
    }
}
