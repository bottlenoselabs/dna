// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int DefaultFramesPerSecond = 60;
    private const int FramesPerShiftStep = 10;
    private const float DefaultTimelineLabelWidth = 128;
    private const float SmallestTimelineKeysWidth = 240;
    private const float TimelinePaddingX = UiSizes.Space2;
    private const float TimelineKeySize = 12;
    private const float TimelineKeyRingOffset = 1;
    private const float TimelineTickHeight = 6;
    private const float TimelineTickLabelGap = UiSizes.Space4;
    private const float PlayheadWidth = 2;
    private const float PlayheadCapWidth = 8;
    private const float PlayheadCapHeight = 6;

    public static bool BeginTimeline(
        ReadOnlySpan<byte> label,
        ref float seconds,
        in UiTimelineOptions options)
    {
        ref var state = ref State;
        if (state.Timeline.Id != 0)
        {
            Checks.Fail("Ui.BeginTimeline was called again before Ui.EndTimeline: a timeline can't be inside a timeline."u8);
            return false;
        }

        var id = GetId(label);
        _ = state.WidgetStates.TryGetValue(id, out var kept);
        ref var layout = ref GetLayout(ref state);
        var labelWidth = options.LabelWidth > 0 ? options.LabelWidth : DefaultTimelineLabelWidth;
        var width = Math.Max(layout.ContentWidth - layout.Indent, labelWidth + SmallestTimelineKeysWidth);
        var size = new Vector2(width, (kept.X + 1) * UiSizes.RowHeight);
        if (!TryPlaceItem(size, out var box))
        {
            return false;
        }

        layout.IsRowFull = true;
        var keysLeft = box.Position.X + labelWidth + TimelinePaddingX;
        ref var timeline = ref state.Timeline;
        timeline = new UiTimeline
        {
            Id = id,
            Box = box,
            KeysLeft = keysLeft,
            KeysWidth = Math.Max(box.Position.X + box.Size.X - TimelinePaddingX - keysLeft, 0),
            DurationSeconds = Math.Max(options.DurationSeconds, 0),
            FramesPerSecond = options.FramesPerSecond > 0 ? options.FramesPerSecond : DefaultFramesPerSecond
        };
        var ruler = new UiRectangle
        {
            Position = box.Position + new Vector2(labelWidth, 0),
            Size = new Vector2(Math.Max(box.Size.X - labelWidth, 0), UiSizes.RowHeight)
        };
        _ = Press(
            id,
            ruler,
            out _,
            out var isHeld);
        _ = Focus(id, ruler, out var isFocused);
        if (isHeld && state.IsMouseDown)
        {
            seconds = GetTimelineSeconds(timeline, state.MousePosition.X);
        }
        else if (state.Keys.Id == id)
        {
            seconds = StepTimeline(timeline, seconds, state.Keys);
        }

        timeline.Seconds = seconds;
        AddBorderedRectangle(
            box,
            UiSizes.RadiusSmall,
            UiColors.BackgroundViewport,
            UiColors.Divider);
        var labelLine = new UiRectangle
        {
            Position = ruler.Position,
            Size = new Vector2(UiSizes.BorderWidth, box.Size.Y)
        };
        AddRectangle(labelLine, UiColors.Divider);
        var readout = new UiRectangle
        {
            Position = box.Position,
            Size = new Vector2(labelWidth, UiSizes.RowHeight)
        };
        DrawTimelineReadout(timeline, readout);
        DrawTimelineRuler(timeline, ruler);
        if (isFocused)
        {
            AddFocusOutline(ruler, UiSizes.RadiusSmall, -ControlFocusOffset - UiSizes.FocusWidth);
        }

        PushHash(id);
        PushClip(box);
        return true;
    }

    public static void TimelineTrack(ReadOnlySpan<byte> label)
    {
        ref var state = ref State;
        ref var timeline = ref state.Timeline;
        if (timeline.Id == 0)
        {
            Checks.Fail("Ui.TimelineTrack goes between a Ui.BeginTimeline that returned true and Ui.EndTimeline."u8);
            return;
        }

        EndTimelineTrack(ref state, ref timeline);
        timeline.TrackCount++;
        timeline.KeyCount = 0;
        timeline.IsTrackOpen = true;
        PushHash(GetId(label));
        var box = timeline.Box;
        var top = box.Position.Y + (timeline.TrackCount * UiSizes.RowHeight);
        timeline.Lane = new UiRectangle
        {
            Position = new Vector2(timeline.KeysLeft - TimelinePaddingX, top),
            Size = new Vector2(timeline.KeysWidth + (TimelinePaddingX * 2), UiSizes.RowHeight)
        };
        var line = new UiRectangle
        {
            Position = new Vector2(box.Position.X, top),
            Size = new Vector2(box.Size.X, UiSizes.BorderWidth)
        };
        AddRectangle(line, UiColors.Divider);
        var labelCell = new UiRectangle
        {
            Position = line.Position,
            Size = new Vector2(timeline.Lane.Position.X - box.Position.X, UiSizes.RowHeight)
        };
        PushClip(labelCell);
        AddText(labelCell.Position + new Vector2(TimelinePaddingX, RowTextTop), GetLabel(label), UiColors.Text);
        PopClip();
    }

    public static bool TimelineKey(float seconds, bool isSelected)
    {
        ref var state = ref State;
        ref var timeline = ref state.Timeline;
        if (!timeline.IsTrackOpen)
        {
            Checks.Fail("Ui.TimelineKey goes after a Ui.TimelineTrack, before Ui.EndTimeline."u8);
            return false;
        }

        Span<byte> number = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(number, timeline.KeyCount);
        var id = GetId(number);
        timeline.KeyCount++;
        var left = MathF.Round(GetTimelineX(timeline, seconds) - (TimelineKeySize / 2));
        var lane = timeline.Lane;
        var hit = new UiRectangle
        {
            Position = new Vector2(left, lane.Position.Y),
            Size = new Vector2(TimelineKeySize, UiSizes.RowHeight)
        };
        var isClicked = Press(
            id,
            hit,
            out var isHovered,
            out _);
        var icon = new UiRectangle
        {
            Position = new Vector2(left, lane.Position.Y + ((UiSizes.RowHeight - TimelineKeySize) / 2)),
            Size = new Vector2(TimelineKeySize)
        };
        var color = isSelected ? UiColors.Accent : isHovered ? UiColors.Text : UiColors.TextMuted;
        AddIcon(icon, UiIcon.Keyframe, color);
        if (isSelected)
        {
            AddFocusOutline(icon, TimelineKeySize / 2, TimelineKeyRingOffset);
        }

        return isClicked;
    }

    public static void EndTimeline()
    {
        ref var state = ref State;
        ref var timeline = ref state.Timeline;
        if (timeline.Id == 0)
        {
            Checks.Fail("Ui.EndTimeline was called without a Ui.BeginTimeline that returned true."u8);
            return;
        }

        EndTimelineTrack(ref state, ref timeline);
        DrawPlayhead(timeline);
        PopClip();
        state.Ids.RemoveAt(state.Ids.Count - 1);
        SetWidgetNumbers(timeline.Id, new Vector2(timeline.TrackCount, 0));
        timeline = default;
    }

    private static void EndTimelineTrack(ref UiState state, ref UiTimeline timeline)
    {
        if (!timeline.IsTrackOpen)
        {
            return;
        }

        _ = Press(
            timeline.Id,
            timeline.Lane,
            out _,
            out _);
        state.Ids.RemoveAt(state.Ids.Count - 1);
        timeline.IsTrackOpen = false;
    }

    private static int GetFrameCount(in UiTimeline timeline)
    {
        return (int)MathF.Round(timeline.DurationSeconds * timeline.FramesPerSecond);
    }

    private static float GetTimelineX(in UiTimeline timeline, float seconds)
    {
        var fraction = timeline.DurationSeconds > 0 ? Math.Clamp(seconds / timeline.DurationSeconds, 0, 1) : 0;
        return timeline.KeysLeft + (fraction * timeline.KeysWidth);
    }

    private static float GetTimelineSeconds(in UiTimeline timeline, float x)
    {
        var fraction = timeline.KeysWidth > 0 ? Math.Clamp((x - timeline.KeysLeft) / timeline.KeysWidth, 0, 1) : 0;
        var frame = MathF.Round(fraction * GetFrameCount(timeline));
        return Math.Min(frame / timeline.FramesPerSecond, timeline.DurationSeconds);
    }

    private static float StepTimeline(
        in UiTimeline timeline,
        float seconds,
        in UiKeys keys)
    {
        if (keys.IsHomePressed)
        {
            return 0;
        }

        if (keys.IsEndPressed)
        {
            return timeline.DurationSeconds;
        }

        var frames = keys.Arrows.X * (keys.IsShiftDown ? FramesPerShiftStep : 1);
        var frame = MathF.Round(seconds * timeline.FramesPerSecond) + frames;
        return Math.Clamp(frame / timeline.FramesPerSecond, 0, timeline.DurationSeconds);
    }

    private static void DrawTimelineReadout(in UiTimeline timeline, in UiRectangle cell)
    {
        ref var state = ref State;
        var seconds = Math.Clamp(timeline.Seconds, 0, timeline.DurationSeconds);
        var frame = (int)MathF.Round(seconds * timeline.FramesPerSecond);
        state.Text.Clear();
        _ = state.Text.AppendFormat(
            "{0} / {1}  {2:F2} s"u8,
            frame,
            GetFrameCount(timeline),
            seconds);
        var top = (UiSizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
        PushClip(cell);
        AddText(
            cell.Position + new Vector2(TimelinePaddingX, top),
            state.Text.AsUtf8(),
            UiTextStyle.Value,
            UiColors.Text);
        PopClip();
    }

    private static void DrawTimelineRuler(in UiTimeline timeline, in UiRectangle ruler)
    {
        var frameCount = GetFrameCount(timeline);
        if (frameCount <= 0 || timeline.KeysWidth <= 0)
        {
            return;
        }

        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.Append(frameCount);
        var widestLabel = MeasureText(state.Text.AsUtf8(), UiTextStyle.Value).X + TimelineTickLabelGap;
        var framesPerTick = GetFramesPerTick(widestLabel * frameCount / timeline.KeysWidth);
        var right = ruler.Position.X + ruler.Size.X;
        var textTop = ruler.Position.Y + ((UiSizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2);
        for (var frame = 0; frame <= frameCount; frame += framesPerTick)
        {
            var x = MathF.Round(timeline.KeysLeft + (frame * timeline.KeysWidth / frameCount));
            var tick = new UiRectangle
            {
                Position = new Vector2(x, ruler.Position.Y + UiSizes.RowHeight - TimelineTickHeight),
                Size = new Vector2(UiSizes.BorderWidth, TimelineTickHeight)
            };
            AddRectangle(tick, UiColors.BorderStrong);
            state.Text.Clear();
            _ = state.Text.Append(frame);
            var text = state.Text.AsUtf8();
            var textLeft = x + UiSizes.Space1;
            if (textLeft + MeasureText(text, UiTextStyle.Value).X <= right)
            {
                AddText(
                    new Vector2(textLeft, textTop),
                    text,
                    UiTextStyle.Value,
                    UiColors.TextMuted);
            }
        }
    }

    private static int GetFramesPerTick(float fewestFrames)
    {
        var scale = 1;
        while (scale < int.MaxValue / 10)
        {
            if (scale >= fewestFrames)
            {
                return scale;
            }

            if (2 * scale >= fewestFrames)
            {
                return 2 * scale;
            }

            if (5 * scale >= fewestFrames)
            {
                return 5 * scale;
            }

            scale *= 10;
        }

        return scale;
    }

    private static void DrawPlayhead(in UiTimeline timeline)
    {
        var box = timeline.Box;
        var middle = MathF.Round(GetTimelineX(timeline, timeline.Seconds));
        var height = Math.Min((timeline.TrackCount + 1) * UiSizes.RowHeight, box.Size.Y);
        var line = new UiRectangle
        {
            Position = new Vector2(middle - (PlayheadWidth / 2), box.Position.Y),
            Size = new Vector2(PlayheadWidth, height)
        };
        var cap = new UiRectangle
        {
            Position = new Vector2(middle - (PlayheadCapWidth / 2), box.Position.Y),
            Size = new Vector2(PlayheadCapWidth, PlayheadCapHeight)
        };
        AddRectangle(line, UiColors.Accent);
        AddRectangle(cap, UiColors.Accent);
    }
}
