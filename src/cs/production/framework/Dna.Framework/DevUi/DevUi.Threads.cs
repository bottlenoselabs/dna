// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void AddThread(
        ref UiState state,
        in DevUiTimelineLayout layout,
        int thread,
        float top)
    {
        var separator = new UiRectangle
        {
            Position = new Vector2(layout.Window.Position.X + UiSizes.BorderWidth, top),
            Size = new Vector2(layout.Window.Size.X - (UiSizes.BorderWidth * 2), LineWidth)
        };
        Ui.AddRectangle(separator, Ui.Colors.Divider);

        Span<DevUiTimelineBlock> waiting = stackalloc DevUiTimelineBlock[GameLaneCount];
        waiting.Clear();
        var count = Profiler.FindEvents(layout.FrameNumber, thread, out var firstNumber, out _);
        for (var number = firstNumber + count - 1; number >= firstNumber; number--)
        {
            ref readonly var added = ref Profiler.GetEvent(thread, number);
            var lane = thread == GameThread ? Math.Min(added.Depth, GameLaneCount - 1) : 0;
            var block = GetBlock(layout, added, number);
            if (IsPartOf(waiting[lane], block, thread))
            {
                waiting[lane].Left = Math.Min(waiting[lane].Left, block.Left);
                continue;
            }

            AddBlock(
                waiting[lane],
                thread,
                lane,
                top);
            waiting[lane] = block;
        }

        for (var lane = 0; lane < GameLaneCount; lane++)
        {
            AddBlock(
                waiting[lane],
                thread,
                lane,
                top);
        }

        AddThreadTexts(
            ref state,
            layout,
            thread,
            top);
    }

    private static DevUiTimelineBlock GetBlock(
        in DevUiTimelineLayout layout,
        in ProfilerEvent added,
        long number)
    {
        var tracksLeft = layout.Tracks.Position.X;
        var tracksRight = tracksLeft + layout.Tracks.Size.X;
        var left = MathF.Round(GetLeft(layout, added.StartTicks));
        var right = MathF.Round(GetLeft(layout, added.EndTicks));
        left = Math.Max(Math.Min(left, tracksRight - SmallestBlockWidth), tracksLeft);
        right = Math.Max(Math.Min(right, tracksRight), left + SmallestBlockWidth);
        return new DevUiTimelineBlock
        {
            Number = number,
            Left = left,
            Right = right
        };
    }

    private static bool IsPartOf(
        DevUiTimelineBlock later,
        DevUiTimelineBlock block,
        int thread)
    {
        var isTiny = block.Right - block.Left <= SmallestBlockWidth;
        if (!isTiny || later.Right == 0 || block.Right < later.Left)
        {
            return false;
        }

        return Profiler.GetEvent(thread, later.Number).Name == Profiler.GetEvent(thread, block.Number).Name;
    }

    private static void AddBlock(
        DevUiTimelineBlock block,
        int thread,
        int lane,
        float top)
    {
        if (block.Right == 0)
        {
            return;
        }

        var isGameThread = thread == GameThread;
        var laneTop = isGameThread ? (UiSizes.Space1 / 2) + (lane * GameLaneHeight) : (WorkerRowHeight - WorkerBlockHeight) / 2;
        var width = block.Right - block.Left;
        var hasGap = width > SmallestBlockWidth * 2;
        var shown = new UiRectangle
        {
            Position = new Vector2(block.Left, top + laneTop),
            Size = new Vector2(hasGap ? width - BlockGap : width, isGameThread ? GameLaneHeight - BlockGap : WorkerBlockHeight)
        };
        ref readonly var added = ref Profiler.GetEvent(thread, block.Number);
        Ui.AddRectangle(shown, GetBlockColor(added.Name));
        AddBlockName(shown, added.Name);
    }

    private static void AddBlockName(in UiRectangle block, in StringInline name)
    {
        var room = block.Size.X - (BlockNamePadding * 2);
        if (room < SmallestNameWidth)
        {
            return;
        }

        var size = Ui.MeasureText(name, UiTextStyle.Label) * BlockNameScale;
        if (size.X > room)
        {
            return;
        }

        var position = block.Position + new Vector2(BlockNamePadding, (block.Size.Y - size.Y) / 2);
        Ui.AddText(
            position,
            name,
            UiTextStyle.Label,
            BlockNameScale,
            Ui.Colors.OnStatus);
    }

    private static void AddThreadTexts(
        ref UiState state,
        in DevUiTimelineLayout layout,
        int thread,
        float top)
    {
        var textTop = top + ((UiSizes.RowHeight - UiTextStyles.LabelHeight) / 2);
        state.Text.Clear();
        _ = thread == GameThread ? state.Text.Append("Game"u8) : state.Text.AppendFormat("Worker {0}"u8, thread);
        Ui.AddText(
            new Vector2(layout.Window.Position.X + UiSizes.Space2, textTop),
            state.Text,
            Ui.Colors.TextMuted);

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

    private static float GetWorkerTop(in DevUiTimelineLayout layout, int worker)
    {
        return layout.Tracks.Position.Y + GameRowHeight + ((worker - 1) * WorkerRowHeight);
    }

    private static float GetLeft(in DevUiTimelineLayout layout, double ticks)
    {
        return layout.Tracks.Position.X + (float)((ticks - layout.StartTicks) * layout.PixelsPerTick);
    }

    private static double GetMilliseconds(long ticks)
    {
        return ticks * MillisecondsPerSecond / Stopwatch.Frequency;
    }

    private static Vector4 GetBlockColor(in StringInline name)
    {
        var index = (int)(Utf8.GetHash(name.AsUtf8()) % BlockColorCount);
        var color = index switch
        {
            0 => 0x8FD0A5,
            1 => 0xD98A8A,
            2 => 0x9D9BE8,
            3 => 0xD6CF7A,
            4 => 0x6FB7C9,
            5 => 0xC99AD6,
            6 => 0xA8C97A,
            7 => 0xE0A98A,
            8 => 0xE8A33D,
            9 => 0x8F9BB3,
            10 => 0xC77DBA,
            _ => 0x7FC4D6
        };
        var red = (color >> 16) & 0xFF;
        var green = (color >> 8) & 0xFF;
        var blue = color & 0xFF;
        return new Vector4(red / 255f, green / 255f, blue / 255f, 1);
    }
}
