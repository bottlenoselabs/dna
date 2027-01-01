// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const int FirstStageRow = -StageRowCount;
    private const int StageRowCount = 4;
    private const float StageLaneHeight = 14;
    private const float StageBlockHeight = 13;
    private const float StageRowsHeight = (StageRowCount * StageLaneHeight) + (GameRowPadding * 2);

    private static readonly TimeSpan ShortestWaitShown = TimeSpan.FromMicroseconds(50);

    private static void AddStages(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        AddRowLine(layout.Window, layout.Tracks.Position.Y);
        AddStageTexts(ref state, layout);
        for (var distance = -Profiler.FramesKeptAroundTheShown; distance <= Profiler.FramesKeptAroundTheShown; distance++)
        {
            for (var stage = ProfilerStage.Input; stage <= ProfilerStage.Gpu; stage++)
            {
                AddStage(
                    ref state,
                    layout,
                    layout.FrameNumber + distance,
                    stage);
            }
        }
    }

    private static void AddStageTexts(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        var left = layout.Window.Position.X + UiSizes.Space2;
        for (var stage = ProfilerStage.Input; stage <= ProfilerStage.Gpu; stage++)
        {
            if (IsWait(stage))
            {
                continue;
            }

            var top = GetStageTop(layout, stage) + ((StageBlockHeight - UiTextStyles.LabelHeight) / 2);
            var isSelected = State.TimeHistory.SelectedStage != ProfilerStage.None && GetStageRow(State.TimeHistory.SelectedStage) == GetStageRow(stage);
            Ui.AddText(new Vector2(left, top), GetStageName(stage), isSelected ? Ui.Colors.Text : Ui.Colors.TextMuted);
            var time = Profiler.GetStageTime(layout.FrameNumber, stage);
            if (stage != ProfilerStage.Input && time.IsTimed)
            {
                AddShare(
                    ref state,
                    layout,
                    time.EndTicks - time.StartTicks,
                    top,
                    1);
            }

            if (stage == ProfilerStage.Gpu && Profiler.FindNewestDrawnFrame() == 0)
            {
                Ui.AddText(new Vector2(layout.Tracks.Position.X + UiSizes.Space2, top), "not timed"u8, Ui.Colors.TextMuted);
            }
        }
    }

    private static void AddStage(
        ref UiState state,
        in DevUiTimeHistoryLayout layout,
        long frameNumber,
        ProfilerStage stage)
    {
        var time = Profiler.GetStageTime(frameNumber, stage);
        if (!IsStageShown(stage, time))
        {
            return;
        }

        MakeWayForTheShownFrame(
            ref time,
            layout,
            frameNumber,
            stage);
        if (time.StartTicks >= time.EndTicks || !IsInView(layout, time.StartTicks, time.EndTicks))
        {
            return;
        }

        var isOfTheShownFrame = frameNumber == layout.FrameNumber;
        var block = GetStageRectangle(layout, stage, time);
        var color = isOfTheShownFrame ? Ui.Colors.Text : Ui.Colors.BorderStrong.WithOpacity(GrayOpacity);
        if (IsWait(stage))
        {
            var options = new UiRectangleOptions
            {
                BorderWidth = UiSizes.BorderWidth,
                BorderColor = color
            };
            Ui.AddRectangle(block, default, options);
        }
        else
        {
            Ui.AddRectangle(block, color);
        }

        AddStageName(
            ref state,
            block,
            frameNumber,
            stage,
            isOfTheShownFrame);
    }

    private static void MakeWayForTheShownFrame(
        ref ProfilerStageTime time,
        in DevUiTimeHistoryLayout layout,
        long frameNumber,
        ProfilerStage stage)
    {
        if (frameNumber < layout.FrameNumber)
        {
            var next = Profiler.GetStageTime(frameNumber + 1, stage);
            time.EndTicks = next.IsTimed ? Math.Min(time.EndTicks, next.StartTicks) : time.EndTicks;
        }
        else if (frameNumber > layout.FrameNumber)
        {
            time.StartTicks = Math.Max(time.StartTicks, Profiler.GetStageTime(frameNumber - 1, stage).EndTicks);
        }
    }

    private static void AddStageName(
        ref UiState state,
        in UiRectangle block,
        long frameNumber,
        ProfilerStage stage,
        bool isOfTheShownFrame)
    {
        const int MostDetail = 2;
        var time = Profiler.GetStageTime(frameNumber, stage);
        for (var detail = isOfTheShownFrame ? MostDetail : MostDetail - 1; detail >= 0; detail--)
        {
            state.Text.Clear();
            _ = (IsWait(stage), detail) switch
            {
                (true, 0) => state.Text.Append("Wait"u8),
                (true, _) => state.Text.Append(GetStageName(stage)),
                (false, 0) => state.Text.AppendFormat("{0}"u8, frameNumber),
                _ => state.Text.AppendFormat("Frame {0}"u8, frameNumber)
            };
            if (detail == MostDetail)
            {
                _ = state.Text.Append(", "u8);
                AppendLength(ref state, time.EndTicks - time.StartTicks);
            }

            var size = Ui.MeasureText(state.Text, UiTextStyle.BlockLabel);
            if (size.X <= block.Size.X - (BlockNamePadding * 2))
            {
                var isOnABrightBlock = isOfTheShownFrame && !IsWait(stage);
                Ui.AddText(
                    block.Position + new Vector2(BlockNamePadding, (block.Size.Y - size.Y) / 2),
                    state.Text,
                    UiTextStyle.BlockLabel,
                    isOnABrightBlock ? Ui.Colors.OnAccent : Ui.Colors.Text);
                return;
            }
        }
    }

    private static void AddSelectedStage(
        ref UiState state,
        in DevUiTimeHistoryLayout layout,
        Vector2 position)
    {
        var stage = State.TimeHistory.SelectedStage;
        var time = Profiler.GetStageTime(layout.FrameNumber, stage);
        var secondLine = position + new Vector2(0, UiTextStyles.LabelLineHeight);
        AddHeaderText(ref position, GetStageName(stage), UiTextStyle.Value, Ui.Colors.Text);

        state.Text.Clear();
        AppendLength(ref state, time.EndTicks - time.StartTicks);
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        var description = stage switch
        {
            ProfilerStage.Input => "What a player pressed in this time is in this frame."u8,
            ProfilerStage.GpuWait => "Until the GPU was done with an earlier frame."u8,
            ProfilerStage.ScreenWait => "Until it was time for another image."u8,
            ProfilerStage.Update => "The game's systems and its Ui."u8,
            ProfilerStage.Draw => "Writes the commands for the GPU."u8,
            _ => "Runs the commands of the frame."u8
        };
        AddHeaderText(ref secondLine, description, UiTextStyle.Value, Ui.Colors.TextMuted);
    }

    private static void AddTimeToAnImage(ref UiState state, ref Vector2 position)
    {
        var frameNumber = State.TimeHistory.FrameNumber;
        var input = Profiler.GetStageTime(frameNumber, ProfilerStage.Input);
        var gpu = Profiler.GetStageTime(frameNumber, ProfilerStage.Gpu);
        if (!input.IsTimed || !gpu.IsTimed)
        {
            return;
        }

        state.Text.Clear();
        _ = state.Text.Append("From input to finished image: "u8);
        AppendLength(ref state, gpu.EndTicks - input.EndTicks);
        _ = state.Text.Append(" to "u8);
        AppendLength(ref state, gpu.EndTicks - input.StartTicks);
        Ui.AddText(position, state.Text, UiTextStyle.Value, Ui.Colors.Text);
        position.Y += UiTextStyles.LabelLineHeight;
    }

    private static void SelectStage(ref DevUiTimeHistory timeHistory, ProfilerStage stage)
    {
        timeHistory.IsBlockSelected = false;
        timeHistory.IsOnlyThisNameShown = false;
        timeHistory.SelectedStage = stage;
        HoldShownFrame(timeHistory);
    }

    private static void SelectInStageRow(ref DevUiTimeHistory timeHistory, int direction)
    {
        var row = GetStageRow(timeHistory.SelectedStage);
        for (var stage = timeHistory.SelectedStage + direction; stage is > ProfilerStage.None and <= ProfilerStage.Gpu; stage += direction)
        {
            if (GetStageRow(stage) == row && IsStageShown(stage, Profiler.GetStageTime(timeHistory.FrameNumber, stage)))
            {
                SelectStage(ref timeHistory, stage);
                return;
            }
        }
    }

    private static ProfilerStage FindStageOfRow(long frameNumber, int row)
    {
        for (var stage = ProfilerStage.Gpu; stage > ProfilerStage.None; stage--)
        {
            if (GetStageRow(stage) == row && IsStageShown(stage, Profiler.GetStageTime(frameNumber, stage)))
            {
                return stage;
            }
        }

        return ProfilerStage.None;
    }

    private static ProfilerStage FindNearestStage(
        long frameNumber,
        int row,
        double ticks)
    {
        var nearest = ProfilerStage.None;
        var smallestDistance = double.MaxValue;
        for (var stage = ProfilerStage.Input; stage <= ProfilerStage.Gpu; stage++)
        {
            var time = Profiler.GetStageTime(frameNumber, stage);
            var distance = Math.Max(Math.Max(time.StartTicks - ticks, ticks - time.EndTicks), 0);
            if (GetStageRow(stage) == row && IsStageShown(stage, time) && distance < smallestDistance)
            {
                smallestDistance = distance;
                nearest = stage;
            }
        }

        return nearest;
    }

    private static bool TryPressStage(
        ref DevUiTimeHistory timeHistory,
        in DevUiTimeHistoryLayout layout,
        Vector2 position)
    {
        var top = position.Y - layout.Tracks.Position.Y;
        if (top >= StageRowsHeight)
        {
            return false;
        }

        var lane = Math.Clamp((int)((top - GameRowPadding) / StageLaneHeight), 0, StageRowCount - 1);
        var ticks = layout.ShownStartTicks + ((position.X - layout.Tracks.Position.X) / layout.PixelsPerTick);
        var stage = FindNearestStage(layout.FrameNumber, FirstStageRow + lane, ticks);
        if (stage == ProfilerStage.None)
        {
            return true;
        }

        var time = Profiler.GetStageTime(layout.FrameNumber, stage);
        var block = GetBlock(
            layout,
            time.StartTicks,
            time.EndTicks,
            0);
        if (position.X >= block.Left - LargestClickDistance && position.X <= block.Right + LargestClickDistance)
        {
            SelectStage(ref timeHistory, stage);
        }

        return true;
    }

    private static UiRectangle GetStageRectangle(
        in DevUiTimeHistoryLayout layout,
        ProfilerStage stage,
        ProfilerStageTime time)
    {
        var block = GetBlock(
            layout,
            time.StartTicks,
            time.EndTicks,
            0);
        return new UiRectangle
        {
            Position = new Vector2(block.Left, GetStageTop(layout, stage)),
            Size = new Vector2(GetWidthWithAGap(block), StageBlockHeight)
        };
    }

    private static float GetStageTop(in DevUiTimeHistoryLayout layout, ProfilerStage stage)
    {
        return layout.Tracks.Position.Y + GameRowPadding + ((GetStageRow(stage) - FirstStageRow) * StageLaneHeight);
    }

    private static bool IsStageShown(ProfilerStage stage, ProfilerStageTime time)
    {
        return time.IsTimed && (!IsWait(stage) || Stopwatch.GetElapsedTime(time.StartTicks, time.EndTicks) >= ShortestWaitShown);
    }

    private static bool IsWait(ProfilerStage stage)
    {
        return stage is ProfilerStage.GpuWait or ProfilerStage.ScreenWait;
    }

    private static int GetStageRow(ProfilerStage stage)
    {
        return FirstStageRow + stage switch
        {
            ProfilerStage.Input => 0,
            ProfilerStage.GpuWait or ProfilerStage.ScreenWait or ProfilerStage.Update => 1,
            ProfilerStage.Draw => 2,
            _ => 3
        };
    }

    private static StringSpan GetStageName(ProfilerStage stage)
    {
        return stage switch
        {
            ProfilerStage.Input => "Input"u8,
            ProfilerStage.GpuWait => "Wait for the GPU"u8,
            ProfilerStage.ScreenWait => "Wait for the screen"u8,
            ProfilerStage.Update => "Update"u8,
            ProfilerStage.Draw => "Draw"u8,
            _ => "GPU"u8
        };
    }
}
