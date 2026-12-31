// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void AddThreads(ref UiState state, in DevUiTimelineLayout layout)
    {
        var rows = new UiRectangle
        {
            Position = new Vector2(layout.Window.Position.X, layout.Tracks.Position.Y),
            Size = new Vector2(layout.Window.Size.X, layout.Tracks.Size.Y)
        };
        Ui.PushClip(rows);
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
                GetRowTop(layout, worker));
        }

        AddGpu(layout, GetRowTop(layout, layout.WorkerCount + 1));
        AddFrameEnd(layout);
        AddSelection(layout, State.Timeline);
        Ui.PopClip();
    }

    private static void AddGpu(in DevUiTimelineLayout layout, float top)
    {
        AddRowLine(layout, top);
        var textTop = top + GetTextTop(layout);
        Ui.AddText(new Vector2(layout.Window.Position.X + UiSizes.Space2, textTop), "GPU"u8, Ui.Colors.TextMuted);
        Ui.AddText(new Vector2(layout.Tracks.Position.X + UiSizes.Space2, textTop), "not timed yet"u8, Ui.Colors.TextMuted);
    }

    private static void AddThread(
        ref UiState state,
        in DevUiTimelineLayout layout,
        int thread,
        float top)
    {
        AddRowLine(layout, top);
        if (State.Timeline.IsOnlyThisNameShown)
        {
            AddBlocks(
                layout,
                thread,
                top,
                true);
        }

        AddBlocks(
            layout,
            thread,
            top,
            false);
        AddThreadTexts(
            ref state,
            layout,
            thread,
            top);
    }

    private static void AddBlocks(
        in DevUiTimelineLayout layout,
        int thread,
        float top,
        bool areGray)
    {
        Span<DevUiTimelineBlock> waiting = stackalloc DevUiTimelineBlock[GameLaneCount];
        waiting.Clear();
        var events = Profiler.GetEvents(layout.FrameNumber, thread);
        for (var i = events.Length - 1; i >= 0; i--)
        {
            ref readonly var added = ref events[i];
            var lane = GetLane(thread, added);
            if (!IsInView(layout, added) || IsGray(added.Name) != areGray)
            {
                continue;
            }

            var block = GetBlock(layout, added, i);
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
                top);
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
                top);
        }
    }

    private static bool IsGray(in StringInline name)
    {
        ref var timeline = ref State.Timeline;
        return timeline.IsOnlyThisNameShown && name != timeline.SelectedName;
    }

    private static bool IsInView(in DevUiTimelineLayout layout, in ProfilerEvent added)
    {
        var tracksRight = layout.Tracks.Position.X + layout.Tracks.Size.X;
        return added.EndTicks >= layout.ShownStartTicks && GetLeft(layout, added.StartTicks) <= tracksRight;
    }

    private static DevUiTimelineBlock GetBlock(
        in DevUiTimelineLayout layout,
        in ProfilerEvent added,
        int index)
    {
        var tracksLeft = layout.Tracks.Position.X;
        var tracksRight = tracksLeft + layout.Tracks.Size.X;
        var left = GetLeft(layout, added.StartTicks);
        var right = GetLeft(layout, added.EndTicks);
        left = Math.Max(Math.Min(left, tracksRight - SmallestBlockWidth), tracksLeft);
        right = Math.Max(Math.Min(right, tracksRight), left + SmallestBlockWidth);
        return new DevUiTimelineBlock
        {
            Index = index,
            Left = left,
            Right = right
        };
    }

    private static bool IsPartOf(
        DevUiTimelineBlock later,
        DevUiTimelineBlock block,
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
        in DevUiTimelineLayout layout,
        DevUiTimelineBlock block,
        ReadOnlySpan<ProfilerEvent> events,
        int thread,
        int lane,
        float top)
    {
        if (block.Right == 0)
        {
            return;
        }

        var shown = GetBlockRectangle(
            layout,
            block,
            thread,
            lane,
            top);
        ref readonly var added = ref events[block.Index];
        if (IsGray(added.Name))
        {
            Ui.AddRectangle(shown, Ui.Colors.BorderStrong with { W = GrayOpacity });
            return;
        }

        Ui.AddRectangle(shown, GetBlockColor(added.Name));
        AddBlockName(shown, added.Name);
    }

    private static void AddSelection(in DevUiTimelineLayout layout, in DevUiTimeline timeline)
    {
        if (!timeline.IsBlockSelected || timeline.SelectedThread > layout.WorkerCount)
        {
            return;
        }

        var thread = timeline.SelectedThread;
        ref readonly var selected = ref GetSelected(timeline);
        var block = GetBlockRectangle(
            layout,
            GetBlock(layout, selected, timeline.SelectedIndex),
            thread,
            GetLane(thread, selected),
            thread == GameThread ? layout.Tracks.Position.Y : GetRowTop(layout, thread));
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
        Ui.AddRectangle(outline, Vector4.Zero, options);
    }

    private static int GetLane(int thread, in ProfilerEvent added)
    {
        return thread == GameThread ? Math.Min(added.Depth, GameLaneCount - 1) : 0;
    }

    private static UiRectangle GetBlockRectangle(
        in DevUiTimelineLayout layout,
        DevUiTimelineBlock block,
        int thread,
        int lane,
        float top)
    {
        var isGameThread = thread == GameThread;
        var height = isGameThread ? GameBlockHeight : Math.Max(layout.ThreadRowHeight - UiSizes.Space2, SmallestBlockHeight);
        var laneTop = isGameThread ? GameRowPadding + (lane * GameLaneHeight) : (layout.ThreadRowHeight - height) / 2;
        var width = block.Right - block.Left;
        return new UiRectangle
        {
            Position = new Vector2(block.Left, top + laneTop),
            Size = new Vector2(width > SmallestBlockWidthWithAGap ? width - BlockGap : width, height)
        };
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
        in DevUiTimelineLayout layout,
        int thread,
        float top)
    {
        var textTop = top + (thread == GameThread ? GameRowPadding : GetTextTop(layout));
        state.Text.Clear();
        AppendThread(ref state, thread);
        var isSelected = State.Timeline.IsBlockSelected && State.Timeline.SelectedThread == thread;
        Ui.AddText(
            new Vector2(layout.Window.Position.X + UiSizes.Space2, textTop),
            state.Text,
            isSelected ? Ui.Colors.Text : Ui.Colors.TextMuted);

        if (thread == GameThread)
        {
            return;
        }

        var frameTicks = Math.Max(layout.EndTicks - layout.StartTicks, 1);
        var busyTicks = Profiler.GetBusyTicks(layout.FrameNumber, thread);
        state.Text.Clear();
        _ = state.Text.AppendFormat("{0:F0}%"u8, busyTicks * PercentPerShare / frameTicks);
        var width = Ui.MeasureText(state.Text, UiTextStyle.Value).X;
        var right = layout.Window.Position.X + layout.Window.Size.X - UiSizes.Space2;
        Ui.AddText(
            new Vector2(right - width, textTop),
            state.Text,
            UiTextStyle.Value,
            Ui.Colors.TextMuted);
    }

    private static void AddFrameEnd(in DevUiTimelineLayout layout)
    {
        if (GetLeft(layout, layout.EndTicks) > layout.Tracks.Position.X + layout.Tracks.Size.X)
        {
            return;
        }

        var line = new UiRectangle
        {
            Position = new Vector2(GetLeft(layout, layout.EndTicks), layout.Tracks.Position.Y),
            Size = new Vector2(FrameEndWidth, layout.Tracks.Size.Y)
        };
        Ui.AddRectangle(line, Ui.Colors.Text);
    }

    private static float GetRowTop(in DevUiTimelineLayout layout, int row)
    {
        return layout.Tracks.Position.Y + GameRowHeight + ((row - 1) * layout.ThreadRowHeight);
    }

    private static float GetTextTop(in DevUiTimelineLayout layout)
    {
        return (layout.ThreadRowHeight - UiTextStyles.LabelHeight) / 2;
    }

    private static float GetLeft(in DevUiTimelineLayout layout, double ticks)
    {
        return MathF.Round(layout.Tracks.Position.X + (float)((ticks - layout.ShownStartTicks) * layout.PixelsPerTick));
    }
}
