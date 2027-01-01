// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const float HistoryLegendWidth = 200;
    private const float HistoryLegendRowHeight = UiTextStyles.LabelLineHeight + 2;
    private const float SmallestHistoryPlotHeight = 40;
    private const float SmallestCursorMove = 2;
    private const float CursorWidth = 2;
    private const float AreaGap = 1;
    private const float SmallestAreaHeightWithAGap = 3;
    private const float RoomOverTheStack = 1.05f;
    private const int MaximumHistoryTimeCount = 5;

    private static void HandleMemoryHistoryKey(
        ref DevUiState state,
        Key key,
        bool isRepeated)
    {
        ref var view = ref state.MemoryHistory;
        if (key == Key.R && isRepeated)
        {
            return;
        }

        var isStartOverConfirmed = key == Key.R && view.IsStartOverAsked;
        view.IsStartOverAsked = key == Key.R && !view.IsStartOverAsked;
        switch (key)
        {
            case Key.R when isStartOverConfirmed:
                state.MemorySamples.Items.Clear();
                view.IsCursorHeld = false;
                break;
            case Key.LeftArrow:
                MoveInMemoryHistory(ref view, state.MemorySamples, -1);
                break;
            case Key.RightArrow:
                MoveInMemoryHistory(ref view, state.MemorySamples, 1);
                break;
            case Key.LeftBracket:
                MoveToMark(ref view, state.MemorySamples, -1);
                break;
            case Key.RightBracket:
                MoveToMark(ref view, state.MemorySamples, 1);
                break;
            case Key.Z when !isRepeated:
                view.IsLastMinuteShown = !view.IsLastMinuteShown;
                break;
        }
    }

    private static void HandleMemoryHistoryPress(ref DevUiState state, in InputEvent inputEvent)
    {
        ref var view = ref state.MemoryHistory;
        Ui.NotePress(ref Ui.State, inputEvent.MouseButton, true);
        view.IsStartOverAsked = false;
        var position = (inputEvent.MousePosition + new Vector2(HalfAPixel)) / Ui.Scale;
        if (inputEvent.MouseButton == MouseButton.Left && Ui.Contains(view.Plot, position))
        {
            var second = view.StartSecond + (int)((position.X - view.Plot.Position.X) / view.PixelsPerSecond);
            HoldCursor(ref view, state.MemorySamples, FindSample(state.MemorySamples, second));
        }
    }

    private static void MoveInMemoryHistory(
        ref DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        int direction)
    {
        if (samples.Items.IsEmpty || view.PixelsPerSecond <= 0)
        {
            return;
        }

        var cursor = GetCursor(view, samples);
        var moveSeconds = Math.Max((int)MathF.Ceiling(SmallestCursorMove / view.PixelsPerSecond), 1);
        var second = Math.Max(samples.Items[cursor].Second + (moveSeconds * direction), view.StartSecond);
        var next = FindSample(samples, second);
        var isBeforeTheSecond = samples.Items[next].Second < second;
        next += direction > 0 && isBeforeTheSecond ? 1 : 0;
        HoldCursor(ref view, samples, next);
    }

    private static void HoldCursor(
        ref DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        int index)
    {
        view.IsCursorHeld = index < samples.Items.Count - 1;
        view.CursorSecond = view.IsCursorHeld ? samples.Items[index].Second : 0;
    }

    private static int GetCursor(in DevUiMemoryHistory view, in DevUiMemorySamples samples)
    {
        var newest = samples.Items.Count - 1;
        return view.IsCursorHeld ? FindSample(samples, Math.Max(view.CursorSecond, view.StartSecond)) : newest;
    }

    private static void ShowMemoryHistory(ref UiState state, in GpuViewport gameArea)
    {
        ref var view = ref State.MemoryHistory;
        ref readonly var samples = ref State.MemorySamples;
        LayOutMemoryHistory(ref view, samples, gameArea);

        var window = view.Window;
        var plot = view.Plot;
        AddMemoryHistorySurfaces(view);
        Ui.PushClip(window);
        AddMemoryHistoryHeader(ref state, view, samples);
        AddAreas(view, samples);
        AddLimitLine(ref state, view);
        AddMarks(view, samples);
        AddCursor(view, samples);
        AddMarkNames(ref state, view, samples);
        AddAreaNames(ref state, view, samples);
        AddHistoryTimes(ref state, view, samples);
        var infoTop = plot.Position.Y + plot.Size.Y + TimesHeight;
        if (view.InfoHeight > 0)
        {
            AddMomentAtCursor(
                ref state,
                view,
                samples,
                infoTop);
        }

        if (view.HintsHeight > 0)
        {
            AddMemoryHistoryHints(view, samples, infoTop + view.InfoHeight);
        }

        Ui.PopClip();
        AddOutline(window, State.IsViewFocused);
    }

    private static void LayOutMemoryHistory(
        ref DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        in GpuViewport gameArea)
    {
        var window = GetSafeWindow(gameArea);
        var room = window.Size.Y - HeaderHeight - TimesHeight - SmallestHistoryPlotHeight;
        var hasNotice = view.IsStartOverAsked || State.MemorySnapshots.Notice != DevUiMemorySnapshotNotice.None;
        view.Window = window;
        view.HintsHeight = TakeRoom(ref room, State.IsViewFocused ? HintsHeight : 0);
        view.NoticeHeight = TakeRoom(ref room, hasNotice ? NoticeHeight : 0);
        view.InfoHeight = TakeRoom(ref room, State.IsViewFocused ? BudgetInfoHeight : 0);
        var heightAbove = HeaderHeight + view.NoticeHeight;
        var heightOutside = heightAbove + TimesHeight + view.InfoHeight + view.HintsHeight;
        var legendWidth = Math.Min(HistoryLegendWidth, MathF.Floor(window.Size.X / 2));
        view.Plot = new UiRectangle
        {
            Position = window.Position + new Vector2(0, heightAbove),
            Size = new Vector2(Math.Max(window.Size.X - legendWidth, 1), Math.Max(window.Size.Y - heightOutside, 1))
        };

        var newestSecond = samples.Items[samples.Items.Count - 1].Second;
        view.StartSecond = view.IsLastMinuteShown ? Math.Max(newestSecond - RecentSeconds, 0) : 0;
        view.PixelsPerSecond = view.Plot.Size.X / (newestSecond + 1 - view.StartSecond);

        var mostBytes = 1L;
        for (var i = FindSample(samples, view.StartSecond); i < samples.Items.Count; i++)
        {
            mostBytes = Math.Max(mostBytes, GetStackedBytes(samples, i, AreaCount - 1));
        }

        var limit = GetMemoryLimit();
        var isLimitInView = limit <= mostBytes * 2;
        var shownBytes = Math.Max(mostBytes, isLimitInView ? limit : 0) * RoomOverTheStack;
        view.PixelsPerByte = view.Plot.Size.Y / shownBytes;
    }

    private static long GetMemoryLimit()
    {
        var limit = 0L;
        foreach (ref readonly var budget in Memory.Budgets)
        {
            limit += IsUnmeasured(budget) ? 0 : budget.Limit;
        }

        return limit;
    }

    private static void AddMemoryHistorySurfaces(in DevUiMemoryHistory view)
    {
        var window = view.Window;
        var plot = view.Plot;
        var right = window.Position.X + window.Size.X;
        var headerBottom = window.Position.Y + HeaderHeight;
        var plotBottomRight = plot.Position + plot.Size;
        AddSurface(
            window.Position,
            new Vector2(right, headerBottom),
            Ui.Colors.BackgroundRaised,
            UiCorners.CreateRoundTop(UiSizes.RadiusMedium));
        if (view.NoticeHeight > 0)
        {
            AddSurface(
                new Vector2(window.Position.X, headerBottom),
                new Vector2(right, plot.Position.Y),
                Ui.Colors.BackgroundPanel,
                default);
        }

        AddSurface(
            plot.Position,
            plotBottomRight,
            Ui.Colors.BackgroundViewport,
            default);
        AddSurface(
            new Vector2(plotBottomRight.X, plot.Position.Y),
            new Vector2(right, plotBottomRight.Y),
            Ui.Colors.BackgroundPanel,
            default);
        AddSurface(
            new Vector2(window.Position.X, plotBottomRight.Y),
            window.Position + window.Size,
            Ui.Colors.BackgroundPanel,
            UiCorners.CreateRoundBottom(UiSizes.RadiusMedium));
    }

    private static void AddMemoryHistoryHeader(
        ref UiState state,
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples)
    {
        var window = view.Window;
        var newest = samples.Items.Count - 1;
        var headerBottom = window.Position.Y + HeaderHeight;
        var textTop = window.Position.Y + ((HeaderHeight - UiTextStyles.LabelHeight) / 2);
        var position = new Vector2(window.Position.X + UiSizes.Space2, textTop);
        AddRowLine(window, headerBottom);
        AddHeaderText(ref position, "Memory history"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
        state.Text.Clear();
        _ = state.Text.Append("Running "u8);
        AppendDuration(ref state, samples.Items[newest].Second);
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        AddPaused(ref position);

        var all = new DevUiMemoryRow
        {
            Used = GetStackedBytes(samples, newest, AreaCount - 1),
            Limit = GetMemoryLimit()
        };
        state.Text.Clear();
        AppendBytes(ref state, all.Used);
        _ = state.Text.Append(" of "u8);
        AppendBytes(ref state, all.Limit);
        _ = state.Text.Append(GetBudgetWarning(all));
        var right = window.Position.X + window.Size.X - UiSizes.Space2;
        AddTextBefore(new Vector2(right, textTop), state.Text, UiTextStyle.Value, GetBudgetColor(all, Ui.Colors.Text));

        if (view.NoticeHeight > 0 && !view.IsStartOverAsked)
        {
            AddSnapshotNotice(ref state, window, headerBottom);
        }
        else if (view.NoticeHeight > 0)
        {
            var noticeTextTop = headerBottom + ((view.NoticeHeight - UiTextStyles.LabelHeight) / 2);
            AddRowLine(window, headerBottom + view.NoticeHeight);
            state.Text.Clear();
            _ = state.Text.Append(HasMarks(samples) ? "Start over? This clears the history and its marks. Saved snapshots are kept."u8 : "Start over? This clears the history."u8);
            _ = state.Text.Append(Ui.IsGamepadUsed ? " Press Y again to clear, or anything else to keep it."u8 : " Press R again to clear, or anything else to keep it."u8);
            Ui.AddText(new Vector2(window.Position.X + UiSizes.Space2, noticeTextTop), state.Text, Ui.Colors.Error);
        }
    }

    private static void AddAreas(in DevUiMemoryHistory view, in DevUiMemorySamples samples)
    {
        var first = FindSample(samples, view.StartSecond);
        var plotRight = view.Plot.Position.X + view.Plot.Size.X;
        for (var area = 0; area < AreaCount; area++)
        {
            var color = GetKindColor(area + 1);
            var left = view.Plot.Position.X;
            var sides = GetAreaSides(
                view,
                samples,
                first,
                area);
            for (var i = first + 1; i < samples.Items.Count; i++)
            {
                var nextSides = GetAreaSides(
                    view,
                    samples,
                    i,
                    area);
                if (nextSides == sides)
                {
                    continue;
                }

                var right = GetSampleLeft(view, samples.Items[i].Second);
                AddArea(
                    left,
                    right,
                    sides,
                    color);
                left = right;
                sides = nextSides;
            }

            AddArea(
                left,
                plotRight,
                sides,
                color);
        }
    }

    private static Vector2 GetAreaSides(
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        int index,
        int area)
    {
        var top = GetStackTop(view, GetStackedBytes(samples, index, area));
        var bottom = GetStackTop(view, GetStackedBytes(samples, index, area - 1));
        return new Vector2(top, bottom);
    }

    private static float GetStackTop(in DevUiMemoryHistory view, long bytes)
    {
        var plotBottom = view.Plot.Position.Y + view.Plot.Size.Y;
        return plotBottom - MathF.Round((float)(bytes * view.PixelsPerByte));
    }

    private static float GetSampleLeft(in DevUiMemoryHistory view, int second)
    {
        var offset = MathF.Round((second - view.StartSecond) * view.PixelsPerSecond);
        return view.Plot.Position.X + Math.Max(offset, 0);
    }

    private static void AddArea(
        float left,
        float right,
        Vector2 sides,
        Color color)
    {
        var height = sides.Y - sides.X;
        if (left >= right || height <= 0)
        {
            return;
        }

        var gap = height >= SmallestAreaHeightWithAGap ? AreaGap : 0;
        var area = new UiRectangle
        {
            Position = new Vector2(left, sides.X + gap),
            Size = new Vector2(right - left, height - gap)
        };
        Ui.AddRectangle(area, color);
    }

    private static void AddLimitLine(ref UiState state, in DevUiMemoryHistory view)
    {
        var limit = GetMemoryLimit();
        var top = GetStackTop(view, limit);
        if (top < view.Plot.Position.Y)
        {
            return;
        }

        var line = new UiRectangle
        {
            Position = new Vector2(view.Plot.Position.X, top),
            Size = new Vector2(view.Plot.Size.X, LineWidth)
        };
        Ui.AddRectangle(line, Ui.Colors.TextMuted);
        state.Text.Clear();
        _ = state.Text.Append("Limit "u8);
        AppendBytes(ref state, limit);
        var nameTop = Math.Max(top - UiTextStyles.LabelHeight, view.Plot.Position.Y);
        AddCaption(new Vector2(line.Position.X + UiSizes.Space2, nameTop), state.Text);
    }

    private static void AddCursor(in DevUiMemoryHistory view, in DevUiMemorySamples samples)
    {
        var plotRight = view.Plot.Position.X + view.Plot.Size.X;
        var cursorSecond = samples.Items[GetCursor(view, samples)].Second;
        var left = view.IsCursorHeld ? GetSampleLeft(view, cursorSecond) : plotRight;
        var line = new UiRectangle
        {
            Position = new Vector2(Math.Min(left, plotRight - CursorWidth), view.Plot.Position.Y),
            Size = new Vector2(CursorWidth, view.Plot.Size.Y)
        };
        Ui.AddRectangle(line, Ui.Colors.Accent);
    }

    private static void AddAreaNames(
        ref UiState state,
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples)
    {
        var cursor = GetCursor(view, samples);
        var left = view.Plot.Position.X + view.Plot.Size.X + UiSizes.Space2;
        var right = view.Window.Position.X + view.Window.Size.X - UiSizes.Space2;
        var totalTop = view.Plot.Position.Y + view.Plot.Size.Y - HistoryLegendRowHeight - UiSizes.Space1;
        var top = view.Plot.Position.Y + UiSizes.Space2;
        var nameTextTop = (UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2;
        for (var area = AreaCount - 1; area >= 0 && top + HistoryLegendRowHeight <= totalTop; area--)
        {
            var bytes = GetStackedBytes(samples, cursor, area) - GetStackedBytes(samples, cursor, area - 1);
            state.Text.Clear();
            if (IsUnmeasured(Memory.Budgets[area]))
            {
                _ = state.Text.Append("not measured"u8);
            }
            else
            {
                AppendBytes(ref state, bytes);
            }

            var valueLeft = right - Ui.MeasureText(state.Text, UiTextStyle.Value).X;
            var nameRoom = new UiRectangle
            {
                Position = new Vector2(left, top),
                Size = new Vector2(Math.Max(valueLeft - UiSizes.Space1 - left, 0), HistoryLegendRowHeight)
            };
            var isTheRest = area == MaximumAreaCount - 1;
            Ui.PushClip(nameRoom);
            AddKind(nameRoom.Position, isTheRest ? "Other"u8 : Memory.Budgets[area].Name, GetKindColor(area + 1));
            Ui.PopClip();
            Ui.AddText(new Vector2(valueLeft, top + nameTextTop), state.Text, UiTextStyle.Value, Ui.Colors.Text);
            top += HistoryLegendRowHeight;
        }

        var allBytes = GetStackedBytes(samples, cursor, AreaCount - 1);
        AddAllInUse(
            ref state,
            new Vector2(left, totalTop),
            right,
            allBytes);
    }

    private static void AddAllInUse(
        ref UiState state,
        Vector2 topLeft,
        float right,
        long bytes)
    {
        var line = new UiRectangle
        {
            Position = topLeft,
            Size = new Vector2(Math.Max(right - topLeft.X, 0), LineWidth)
        };
        var textTop = topLeft.Y + UiSizes.Space1;
        Ui.AddRectangle(line, Ui.Colors.Divider);
        Ui.AddText(new Vector2(topLeft.X + KindSquareSize + UiSizes.Space1, textTop), "In use"u8, Ui.Colors.Text);
        state.Text.Clear();
        AppendBytes(ref state, bytes);
        AddTextBefore(new Vector2(right, textTop), state.Text, UiTextStyle.Value, Ui.Colors.Text);
    }

    private static void AddHistoryTimes(
        ref UiState state,
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples)
    {
        var top = view.Plot.Position.Y + view.Plot.Size.Y;
        var textTop = top + ((TimesHeight - UiTextStyles.LabelHeight) / 2);
        var seconds = samples.Items[samples.Items.Count - 1].Second - view.StartSecond;
        AddRowLine(view.Window, top);
        var timeCount = view.Plot.Size.X < SmallestTimeWidth * MaximumHistoryTimeCount ? 2 : MaximumHistoryTimeCount;
        for (var i = 0; i < timeCount; i++)
        {
            var share = (float)i / (timeCount - 1);
            state.Text.Clear();
            AppendDuration(ref state, view.StartSecond + (int)MathF.Round(seconds * share));
            var width = Ui.MeasureText(state.Text, UiTextStyle.Value).X * CaptionScale;
            var room = view.Plot.Size.X - (UiSizes.Space2 * 2) - width;
            AddCaption(new Vector2(view.Plot.Position.X + UiSizes.Space2 + (room * share), textTop), state.Text);
        }
    }

    private static void AddMomentAtCursor(
        ref UiState state,
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        float top)
    {
        var cursor = GetCursor(view, samples);
        var second = samples.Items[cursor].Second;
        var textTop = top + ((view.InfoHeight - UiTextStyles.LabelHeight) / 2);
        var position = new Vector2(view.Window.Position.X + UiSizes.Space2, textTop);
        AddRowLine(view.Window, top);
        PushRowClip(view.Window, top, view.InfoHeight);
        state.Text.Clear();
        _ = state.Text.Append(view.IsCursorHeld ? "At "u8 : "Now, "u8);
        AppendDuration(ref state, second);
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.Text);

        state.Text.Clear();
        AppendBytes(ref state, GetStackedBytes(samples, cursor, AreaCount - 1));
        _ = state.Text.Append(" in use"u8);
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        if (view.IsCursorHeld)
        {
            state.Text.Clear();
            AppendDuration(ref state, samples.Items[samples.Items.Count - 1].Second - second);
            _ = state.Text.Append(" ago"u8);
            AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        }

        AddLastMark(
            ref state,
            ref position,
            samples,
            cursor);

        Ui.PopClip();
    }

    private static void AddMemoryHistoryHints(
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        float top)
    {
        var position = new Vector2(view.Window.Position.X + UiSizes.Space2, top + UiSizes.Space1);
        AddRowLine(view.Window, top);
        PushRowClip(view.Window, top, view.HintsHeight);
        AddHint(
            ref position,
            "←→"u8,
            "D-pad"u8,
            "Move in time"u8);
        if (HasMarks(samples))
        {
            AddHint(
                ref position,
                "[ ]"u8,
                "LB RB"u8,
                "Snapshot"u8);
        }

        AddSnapshotHint(ref position);
        AddHint(
            ref position,
            "Z"u8,
            "X"u8,
            view.IsLastMinuteShown ? "Zoom: Last minute"u8 : "Zoom: Whole run"u8);
        AddHint(
            ref position,
            "R"u8,
            "Y"u8,
            view.IsStartOverAsked ? "Press again to start over"u8 : "Start over"u8);
        AddViewHints(ref position);
        Ui.PopClip();
    }

    private static void AppendDuration(ref UiState state, int seconds)
    {
        const int SecondsPerMinute = 60;
        if (seconds < SecondsPerMinute)
        {
            _ = state.Text.AppendFormat("{0} s"u8, seconds);
            return;
        }

        _ = state.Text.AppendFormat("{0} m {1:00} s"u8, seconds / SecondsPerMinute, seconds % SecondsPerMinute);
    }
}
