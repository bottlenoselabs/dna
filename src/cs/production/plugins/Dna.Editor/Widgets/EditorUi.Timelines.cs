// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int DefaultFramesPerSecond = 60;
    private const int FramesPerShiftStep = 10;
    private const float DefaultTimelineLabelWidth = 128;
    private const float SmallestTimelineKeysWidth = 240;
    private const float TimelineKeySize = 12;
    private const float TimelineKeyRingOffset = 1;
    private const float TimelineTickHeight = 6;
    private const float PlayheadWidth = 2;
    private const float PlayheadCapWidth = 8;
    private const float PlayheadCapHeight = 6;

    private static float TimelinePaddingX => Sizes.Space2;

    private static float TimelineTickLabelGap => Sizes.Space4;

    public static bool BeginTimeline(
        ReadOnlySpan<byte> label,
        ref float seconds,
        in EditorUiTimelineOptions options)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (state.Timeline.Id != 0)
        {
            Checks.Fail("EditorUi.BeginTimeline was called again before EditorUi.EndTimeline: a timeline can't be inside a timeline."u8);
            return false;
        }

        var id = Ui.GetId(label);
        _ = Ui.TryGetWidgetNumbers(id, out var kept);
        ref var layout = ref GetLayout(ref state);
        var labelWidth = options.LabelWidth > 0 ? options.LabelWidth : DefaultTimelineLabelWidth;
        var width = Math.Max(layout.ContentWidth - layout.Indent, labelWidth + SmallestTimelineKeysWidth);
        var size = new Vector2(width, (kept.X + 1) * Sizes.RowHeight);
        if (!TryPlaceItem(size, out var box))
        {
            return false;
        }

        layout.IsRowFull = true;
        var keysLeft = box.Position.X + labelWidth + TimelinePaddingX;
        ref var timeline = ref state.Timeline;
        timeline = new EditorUiTimeline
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
            Size = new Vector2(Math.Max(box.Size.X - labelWidth, 0), Sizes.RowHeight)
        };
        _ = Ui.Press(
            id,
            ruler,
            out _,
            out var isHeld);
        _ = Focus(id, ruler, out var isFocused);
        if (isHeld && ui.IsMouseDown)
        {
            seconds = GetTimelineSeconds(timeline, ui.MousePosition.X);
        }
        else if (ui.Keys.Id == id)
        {
            seconds = StepTimeline(timeline, seconds, ui.Keys);
        }

        timeline.Seconds = seconds;
        AddBorderedRectangle(
            box,
            Sizes.RadiusSmall,
            Ui.Colors.BackgroundViewport,
            Ui.Colors.Divider);
        var labelLine = new UiRectangle
        {
            Position = ruler.Position,
            Size = new Vector2(Sizes.BorderWidth, box.Size.Y)
        };
        Ui.AddRectangle(labelLine, Ui.Colors.Divider);
        var readout = new UiRectangle
        {
            Position = box.Position,
            Size = new Vector2(labelWidth, Sizes.RowHeight)
        };
        DrawTimelineReadout(timeline, readout);
        DrawTimelineRuler(timeline, ruler);
        if (isFocused)
        {
            AddFocusOutline(ruler, Sizes.RadiusSmall, -ControlFocusOffset - Sizes.FocusWidth);
        }

        Ui.PushHash(id);
        Ui.PushClip(box);
        return true;
    }

    public static void TimelineTrack(ReadOnlySpan<byte> label)
    {
        ref var state = ref State;
        ref var timeline = ref state.Timeline;
        if (timeline.Id == 0)
        {
            Checks.Fail("EditorUi.TimelineTrack goes between an EditorUi.BeginTimeline that returned true and EditorUi.EndTimeline."u8);
            return;
        }

        EndTimelineTrack(ref state, ref timeline);
        timeline.TrackCount++;
        timeline.KeyCount = 0;
        timeline.IsTrackOpen = true;
        Ui.PushHash(Ui.GetId(label));
        var box = timeline.Box;
        var top = box.Position.Y + (timeline.TrackCount * Sizes.RowHeight);
        timeline.Lane = new UiRectangle
        {
            Position = new Vector2(timeline.KeysLeft - TimelinePaddingX, top),
            Size = new Vector2(timeline.KeysWidth + (TimelinePaddingX * 2), Sizes.RowHeight)
        };
        var line = new UiRectangle
        {
            Position = new Vector2(box.Position.X, top),
            Size = new Vector2(box.Size.X, Sizes.BorderWidth)
        };
        Ui.AddRectangle(line, Ui.Colors.Divider);
        var labelCell = new UiRectangle
        {
            Position = line.Position,
            Size = new Vector2(timeline.Lane.Position.X - box.Position.X, Sizes.RowHeight)
        };
        Ui.PushClip(labelCell);
        Ui.AddText(labelCell.Position + new Vector2(TimelinePaddingX, RowTextTop), Ui.GetLabel(label), Ui.Colors.Text);
        Ui.PopClip();
    }

    public static bool TimelineKey(float seconds, bool isSelected)
    {
        ref var state = ref State;
        ref var timeline = ref state.Timeline;
        if (!timeline.IsTrackOpen)
        {
            Checks.Fail("EditorUi.TimelineKey goes after an EditorUi.TimelineTrack, before EditorUi.EndTimeline."u8);
            return false;
        }

        var id = Ui.GetId(timeline.KeyCount);
        timeline.KeyCount++;
        var left = MathF.Round(GetTimelineX(timeline, seconds) - (TimelineKeySize / 2));
        var lane = timeline.Lane;
        var hit = new UiRectangle
        {
            Position = new Vector2(left, lane.Position.Y),
            Size = new Vector2(TimelineKeySize, Sizes.RowHeight)
        };
        var isClicked = Ui.Press(
            id,
            hit,
            out var isHovered,
            out _);
        var icon = new UiRectangle
        {
            Position = new Vector2(left, lane.Position.Y + ((Sizes.RowHeight - TimelineKeySize) / 2)),
            Size = new Vector2(TimelineKeySize)
        };
        var color = isSelected ? Ui.Colors.Accent : isHovered ? Ui.Colors.Text : Ui.Colors.TextMuted;
        Ui.AddIcon(icon, UiIcon.Keyframe, color);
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
            Checks.Fail("EditorUi.EndTimeline was called without an EditorUi.BeginTimeline that returned true."u8);
            return;
        }

        EndTimelineTrack(ref state, ref timeline);
        DrawPlayhead(timeline);
        Ui.PopClip();
        Ui.PopId();
        Ui.SetWidgetNumbers(timeline.Id, new Vector2(timeline.TrackCount, 0));
        timeline = default;
    }

    private static void EndTimelineTrack(ref EditorUiState state, ref EditorUiTimeline timeline)
    {
        if (!timeline.IsTrackOpen)
        {
            return;
        }

        _ = Ui.Press(
            timeline.Id,
            timeline.Lane,
            out _,
            out _);
        Ui.PopId();
        timeline.IsTrackOpen = false;
    }

    private static int GetFrameCount(in EditorUiTimeline timeline)
    {
        return (int)MathF.Round(timeline.DurationSeconds * timeline.FramesPerSecond);
    }

    private static float GetTimelineX(in EditorUiTimeline timeline, float seconds)
    {
        var fraction = timeline.DurationSeconds > 0 ? Math.Clamp(seconds / timeline.DurationSeconds, 0, 1) : 0;
        return timeline.KeysLeft + (fraction * timeline.KeysWidth);
    }

    private static float GetTimelineSeconds(in EditorUiTimeline timeline, float x)
    {
        var fraction = timeline.KeysWidth > 0 ? Math.Clamp((x - timeline.KeysLeft) / timeline.KeysWidth, 0, 1) : 0;
        var frame = MathF.Round(fraction * GetFrameCount(timeline));
        return Math.Min(frame / timeline.FramesPerSecond, timeline.DurationSeconds);
    }

    private static float StepTimeline(
        in EditorUiTimeline timeline,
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

    private static void DrawTimelineReadout(in EditorUiTimeline timeline, in UiRectangle cell)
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
        var top = (Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
        Ui.PushClip(cell);
        Ui.AddText(
            cell.Position + new Vector2(TimelinePaddingX, top),
            state.Text.AsUtf8(),
            UiTextStyle.Value,
            Ui.Colors.Text);
        Ui.PopClip();
    }

    private static void DrawTimelineRuler(in EditorUiTimeline timeline, in UiRectangle ruler)
    {
        var frameCount = GetFrameCount(timeline);
        if (frameCount <= 0 || timeline.KeysWidth <= 0)
        {
            return;
        }

        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.Append(frameCount);
        var widestLabel = Ui.MeasureText(state.Text.AsUtf8(), UiTextStyle.Value).X + TimelineTickLabelGap;
        var framesPerTick = GetFramesPerTick(widestLabel * frameCount / timeline.KeysWidth);
        var right = ruler.Position.X + ruler.Size.X;
        var textTop = ruler.Position.Y + ((Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2);
        for (var frame = 0; frame <= frameCount; frame += framesPerTick)
        {
            var x = MathF.Round(timeline.KeysLeft + (frame * timeline.KeysWidth / frameCount));
            var tick = new UiRectangle
            {
                Position = new Vector2(x, ruler.Position.Y + Sizes.RowHeight - TimelineTickHeight),
                Size = new Vector2(Sizes.BorderWidth, TimelineTickHeight)
            };
            Ui.AddRectangle(tick, Ui.Colors.BorderStrong);
            state.Text.Clear();
            _ = state.Text.Append(frame);
            var text = state.Text.AsUtf8();
            var textLeft = x + Sizes.Space1;
            if (textLeft + Ui.MeasureText(text, UiTextStyle.Value).X <= right)
            {
                Ui.AddText(
                    new Vector2(textLeft, textTop),
                    text,
                    UiTextStyle.Value,
                    Ui.Colors.TextMuted);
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

    private static void DrawPlayhead(in EditorUiTimeline timeline)
    {
        var box = timeline.Box;
        var middle = MathF.Round(GetTimelineX(timeline, timeline.Seconds));
        var height = Math.Min((timeline.TrackCount + 1) * Sizes.RowHeight, box.Size.Y);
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
        Ui.AddRectangle(line, Ui.Colors.Accent);
        Ui.AddRectangle(cap, Ui.Colors.Accent);
    }
}
