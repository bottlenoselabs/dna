// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void AddThreads(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        var plot = new UiRectangle
        {
            Position = new Vector2(layout.Window.Position.X, GetPlotTop(layout)),
            Size = new Vector2(layout.Window.Size.X, BandNamesHeight + layout.Tracks.Size.Y)
        };
        Ui.PushClip(plot);
        AddShownWorkers(ref state, layout);
        AddStages(ref state, layout);
        AddThread(
            ref state,
            layout,
            GameThread,
            GetRowTop(layout, GameThread));
        for (var i = 0; i < layout.WorkerCount; i++)
        {
            var worker = layout.FirstWorker + i;
            AddThread(
                ref state,
                layout,
                worker,
                GetRowTop(layout, worker));
        }

        AddFrameEnd(layout);
        AddSelection(layout, State.TimeHistory);
        AddNextFrames(layout);
        Ui.PopClip();
    }

    private static void AddShownWorkers(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        var workerCount = Profiler.ThreadCount - 1;
        if (layout.WorkerCount == 0 || layout.WorkerCount >= workerCount)
        {
            return;
        }

        state.Text.Clear();
        _ = state.Text.AppendFormat(
            "{0} to {1} of {2}"u8,
            layout.FirstWorker,
            layout.FirstWorker + layout.WorkerCount - 1,
            workerCount);
        var textTop = (BandNamesHeight - UiTextStyles.LabelHeight) / 2;
        Ui.AddText(
            new Vector2(layout.Window.Position.X + UiSizes.Space2, GetPlotTop(layout) + textTop),
            state.Text,
            UiTextStyle.Label,
            CaptionScale,
            Ui.Colors.Text);
    }

    private static void AddNextFrames(in DevUiTimeHistoryLayout layout)
    {
        var left = GetLeft(layout, layout.EndTicks) + FrameEndWidth;
        var right = layout.Tracks.Position.X + layout.Tracks.Size.X;
        if (left >= right)
        {
            return;
        }

        var afterTheFrame = new UiRectangle
        {
            Position = new Vector2(left, layout.Tracks.Position.Y),
            Size = new Vector2(right - left, layout.Tracks.Size.Y)
        };
        Ui.PushClip(afterTheFrame);
        for (var distance = 1; distance <= Profiler.FramesKeptAroundTheShown; distance++)
        {
            for (var thread = GameThread; thread < Profiler.ThreadCount; thread++)
            {
                if (IsThreadShown(layout, thread))
                {
                    AddBlocks(
                        layout,
                        layout.FrameNumber + distance,
                        thread,
                        true);
                }
            }
        }

        Ui.PopClip();
    }

    private static void AddThread(
        ref UiState state,
        in DevUiTimeHistoryLayout layout,
        int thread,
        float top)
    {
        AddRowLine(layout.Window, top);
        if (State.TimeHistory.IsOnlyThisNameShown)
        {
            AddBlocks(
                layout,
                layout.FrameNumber,
                thread,
                true);
        }

        AddBlocks(
            layout,
            layout.FrameNumber,
            thread,
            false);
        AddThreadTexts(
            ref state,
            layout,
            thread,
            top);
    }

    private static void AddBlocks(
        in DevUiTimeHistoryLayout layout,
        long frameNumber,
        int thread,
        bool areGray)
    {
        Span<DevUiTimeHistoryBlock> waiting = stackalloc DevUiTimeHistoryBlock[GameLaneCount];
        waiting.Clear();
        var isOfTheShownFrame = frameNumber == layout.FrameNumber;
        var events = Profiler.GetEvents(frameNumber, thread);
        for (var i = events.Length - 1; i >= 0; i--)
        {
            ref readonly var added = ref events[i];
            var lane = GetLane(thread, added);
            var isLeftForLater = isOfTheShownFrame && IsGray(added.Name) != areGray;
            if (isLeftForLater || !IsInView(layout, added.StartTicks, added.EndTicks))
            {
                continue;
            }

            var block = GetBlock(
                layout,
                added.StartTicks,
                added.EndTicks,
                i);
            if (IsPartOf(waiting[lane], block, events))
            {
                waiting[lane].Left = Math.Min(waiting[lane].Left, block.Left);
                continue;
            }

            AddBlock(
                layout,
                waiting[lane],
                events,
                thread,
                lane,
                areGray);
            waiting[lane] = block;
        }

        for (var lane = 0; lane < GameLaneCount; lane++)
        {
            AddBlock(
                layout,
                waiting[lane],
                events,
                thread,
                lane,
                areGray);
        }
    }

    private static bool IsGray(in StringInline name)
    {
        ref var timeHistory = ref State.TimeHistory;
        return timeHistory.IsOnlyThisNameShown && name != timeHistory.SelectedName;
    }

    private static bool IsInView(
        in DevUiTimeHistoryLayout layout,
        long startTicks,
        long endTicks)
    {
        var tracksRight = layout.Tracks.Position.X + layout.Tracks.Size.X;
        return endTicks >= layout.ShownStartTicks && GetLeft(layout, startTicks) <= tracksRight;
    }

    private static DevUiTimeHistoryBlock GetBlock(
        in DevUiTimeHistoryLayout layout,
        long startTicks,
        long endTicks,
        int index)
    {
        var tracksLeft = layout.Tracks.Position.X;
        var tracksRight = tracksLeft + layout.Tracks.Size.X;
        var left = GetLeft(layout, startTicks);
        var right = GetLeft(layout, endTicks);
        left = Math.Max(Math.Min(left, tracksRight - SmallestBlockWidth), tracksLeft);
        right = Math.Max(Math.Min(right, tracksRight), left + SmallestBlockWidth);
        return new DevUiTimeHistoryBlock
        {
            Index = index,
            Left = left,
            Right = right
        };
    }

    private static bool IsPartOf(
        DevUiTimeHistoryBlock later,
        DevUiTimeHistoryBlock block,
        ReadOnlySpan<ProfilerEvent> events)
    {
        var isTiny = block.Right - block.Left <= SmallestBlockWidth;
        if (!isTiny || later.Right == 0 || block.Right < later.Left)
        {
            return false;
        }

        return events[later.Index].Name == events[block.Index].Name;
    }

    private static void AddBlock(
        in DevUiTimeHistoryLayout layout,
        DevUiTimeHistoryBlock block,
        ReadOnlySpan<ProfilerEvent> events,
        int thread,
        int lane,
        bool isGray)
    {
        if (block.Right == 0)
        {
            return;
        }

        var shown = GetBlockRectangle(
            layout,
            block,
            thread,
            lane);
        ref readonly var added = ref events[block.Index];
        if (isGray)
        {
            Ui.AddRectangle(shown, Ui.Colors.BorderStrong.WithOpacity(GrayOpacity));
            return;
        }

        Ui.AddRectangle(shown, GetBlockColor(added.Name));
        AddBlockName(shown, added.Name);
    }

    private static void AddSelection(in DevUiTimeHistoryLayout layout, in DevUiTimeHistory timeHistory)
    {
        if (!timeHistory.IsAnythingSelected || (timeHistory.IsBlockSelected && !IsThreadShown(layout, timeHistory.SelectedThread)))
        {
            return;
        }

        var block = GetSelectedRectangle(layout, timeHistory);
        var outline = new UiRectangle
        {
            Position = block.Position - new Vector2(FocusWidth),
            Size = block.Size + new Vector2(FocusWidth * 2)
        };
        var options = new UiRectangleOptions
        {
            BorderWidth = FocusWidth,
            BorderColor = Ui.Colors.Accent
        };
        Ui.AddRectangle(outline, default, options);
    }

    private static UiRectangle GetSelectedRectangle(in DevUiTimeHistoryLayout layout, in DevUiTimeHistory timeHistory)
    {
        if (!timeHistory.IsBlockSelected)
        {
            var time = Profiler.GetStageTime(timeHistory.FrameNumber, timeHistory.SelectedStage);
            return GetStageRectangle(layout, timeHistory.SelectedStage, time);
        }

        var thread = timeHistory.SelectedThread;
        ref readonly var selected = ref GetSelected(timeHistory);
        var block = GetBlock(
            layout,
            selected.StartTicks,
            selected.EndTicks,
            timeHistory.SelectedIndex);
        return GetBlockRectangle(
            layout,
            block,
            thread,
            GetLane(thread, selected));
    }

    private static int GetLane(int thread, in ProfilerEvent added)
    {
        return thread == GameThread ? Math.Min(added.Depth, GameLaneCount - 1) : 0;
    }

    private static UiRectangle GetBlockRectangle(
        in DevUiTimeHistoryLayout layout,
        DevUiTimeHistoryBlock block,
        int thread,
        int lane)
    {
        var isGameThread = thread == GameThread;
        var height = isGameThread ? GameBlockHeight : Math.Max(layout.ThreadRowHeight - UiSizes.Space2, SmallestBlockHeight);
        var laneTop = isGameThread ? GameRowPadding + (lane * GameLaneHeight) : (layout.ThreadRowHeight - height) / 2;
        return new UiRectangle
        {
            Position = new Vector2(block.Left, GetRowTop(layout, thread) + laneTop),
            Size = new Vector2(GetWidthWithAGap(block), height)
        };
    }

    private static float GetWidthWithAGap(DevUiTimeHistoryBlock block)
    {
        var width = block.Right - block.Left;
        return width > SmallestBlockWidthWithAGap ? width - BlockGap : width;
    }

    private static void AddBlockName(in UiRectangle block, in StringInline name)
    {
        if (block.Size.X <= SmallestNamedBlockWidth || block.Size.Y < SmallestNamedBlockHeight)
        {
            return;
        }

        var size = Ui.MeasureText(name, UiTextStyle.BlockLabel);
        if (size.X > block.Size.X - (BlockNamePadding * 2))
        {
            return;
        }

        var position = block.Position + new Vector2(BlockNamePadding, (block.Size.Y - size.Y) / 2);
        Ui.AddText(
            position,
            name,
            UiTextStyle.BlockLabel,
            Ui.Colors.OnAccent);
    }

    private static void AddThreadTexts(
        ref UiState state,
        in DevUiTimeHistoryLayout layout,
        int thread,
        float top)
    {
        var isSmall = thread != GameThread && layout.ThreadRowHeight < SmallestRowHeightWithFullNames;
        var scale = isSmall ? SmallNameScale : 1;
        var textTop = top + (thread == GameThread ? GameRowPadding : (layout.ThreadRowHeight - (UiTextStyles.LabelHeight * scale)) / 2);
        state.Text.Clear();
        AppendThread(ref state, thread);
        var isSelected = State.TimeHistory.IsBlockSelected && State.TimeHistory.SelectedThread == thread;
        Ui.AddText(
            new Vector2(layout.Window.Position.X + UiSizes.Space2, textTop),
            state.Text,
            UiTextStyle.Label,
            scale,
            isSelected ? Ui.Colors.Text : Ui.Colors.TextMuted);

        if (thread == GameThread)
        {
            return;
        }

        AddShare(
            ref state,
            layout,
            Profiler.GetBusyTicks(layout.FrameNumber, thread),
            textTop,
            scale);
    }

    private static void AddShare(
        ref UiState state,
        in DevUiTimeHistoryLayout layout,
        long ticks,
        float textTop,
        float scale)
    {
        var frameTicks = Math.Max(layout.EndTicks - layout.StartTicks, 1);
        state.Text.Clear();
        _ = state.Text.AppendFormat("{0:F0}%"u8, ticks * PercentPerShare / frameTicks);
        var width = Ui.MeasureText(state.Text, UiTextStyle.Value).X * scale;
        var right = layout.Window.Position.X + layout.Window.Size.X - UiSizes.Space2;
        Ui.AddText(
            new Vector2(right - width, textTop),
            state.Text,
            UiTextStyle.Value,
            scale,
            Ui.Colors.TextMuted);
    }

    private static void AddFrameEnd(in DevUiTimeHistoryLayout layout)
    {
        var left = GetLeft(layout, layout.EndTicks);
        if (left < layout.Tracks.Position.X || left > layout.Tracks.Position.X + layout.Tracks.Size.X)
        {
            return;
        }

        var line = new UiRectangle
        {
            Position = new Vector2(left, GetPlotTop(layout)),
            Size = new Vector2(FrameEndWidth, BandNamesHeight + layout.Tracks.Size.Y)
        };
        Ui.AddRectangle(line, Ui.Colors.Text);
    }

    private static float GetRowTop(in DevUiTimeHistoryLayout layout, int row)
    {
        var gameTop = layout.Tracks.Position.Y + StageRowsHeight;
        return row == GameThread ? gameTop : gameTop + GameRowHeight + ((row - layout.FirstWorker) * layout.ThreadRowHeight);
    }

    private static bool IsThreadShown(in DevUiTimeHistoryLayout layout, int thread)
    {
        return thread == GameThread || (thread >= layout.FirstWorker && thread < layout.FirstWorker + layout.WorkerCount);
    }

    private static float GetLeft(in DevUiTimeHistoryLayout layout, double ticks)
    {
        return MathF.Round(layout.Tracks.Position.X + (float)((ticks - layout.ShownStartTicks) * layout.PixelsPerTick));
    }
}
