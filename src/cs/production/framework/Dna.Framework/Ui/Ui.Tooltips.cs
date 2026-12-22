// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int TooltipLayer = -2;
    private const long TooltipDelayTicks = TimeSpan.TicksPerSecond / 2;
    private const float TooltipGap = 6;

    private static float TooltipPaddingX => Sizes.Space2;

    private static float TooltipPaddingY => Sizes.Space1;

    private static float TooltipScreenMargin => Sizes.Space1;

    private static float TooltipTextLeft => Sizes.BorderWidth + TooltipPaddingX;

    private static float TooltipTextTop => Sizes.BorderWidth + TooltipPaddingY + ((UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2);

    private static float TooltipHeight => (Sizes.BorderWidth * 2) + (TooltipPaddingY * 2) + UiTextStyles.LabelLineHeight;

    public static void Tooltip(ReadOnlySpan<byte> text)
    {
        ref var state = ref State;
        ref var item = ref GetLayout(ref state).LastItem;
        if (state.WindowIndex < 0 || !item.IsPlaced)
        {
            Checks.Fail("Ui.Tooltip goes after the widget that it's for, in the same window or list."u8);
            return;
        }

        if (item.HasTooltip)
        {
            Checks.Fail("Ui.Tooltip was called after a widget that has a tooltip already: an icon-only button shows its name."u8);
            return;
        }

        item.HasTooltip = true;
        if (text.IsEmpty)
        {
            return;
        }

        var id = item.Id == 0 ? GetId(text) : item.Id;
        ShowTooltip(
            id,
            item.Rectangle,
            text,
            IsHovered(item.Rectangle),
            item.IsFocused);
    }

    private static void ShowTooltip(
        uint id,
        in UiRectangle anchor,
        ReadOnlySpan<byte> text,
        bool isHovered,
        bool isFocused)
    {
        var isRested = isHovered && IsMouseRested(id);
        var isListOpen = State.OpenPopupId != 0;
        if (isRested || (isFocused && !isListOpen && !IsMouseOnAnother(id)))
        {
            AddTooltip(anchor, text);
        }
    }

    private static bool IsMouseOnAnother(uint id)
    {
        ref var state = ref State;
        return state.Hover.Id != id && state.Hover.LastFrame >= state.FrameCount - 1;
    }

    private static bool IsMouseRested(uint id)
    {
        ref var state = ref State;
        ref var hover = ref state.Hover;
        var wasOnIt = hover.Id == id && hover.LastFrame == state.FrameCount - 1;
        if (!wasOnIt)
        {
            hover.Id = id;
            hover.Since = state.Time;
            hover.IsPressed = false;
        }

        hover.LastFrame = state.FrameCount;
        hover.IsPressed |= state.IsPressed;
        var restedTicks = (state.Time - hover.Since).Ticks;
        return !hover.IsPressed && restedTicks >= TooltipDelayTicks;
    }

    private static void AddTooltip(in UiRectangle anchor, ReadOnlySpan<byte> text)
    {
        ref var state = ref State;
        var size = new Vector2(MeasureText(text).X + (TooltipTextLeft * 2), TooltipHeight);
        var frame = GetTooltipFrame(anchor, size);
        var screen = new UiRectangle { Size = Size };
        StartQuadRun(TooltipLayer);
        AddClip(screen);
        AddShadow(frame);
        AddBorderedRectangle(
            frame,
            Sizes.RadiusMedium,
            UiColors.BackgroundViewport,
            UiColors.BorderStrong);
        AddText(frame.Position + new Vector2(TooltipTextLeft, TooltipTextTop), text, UiColors.Text);
        state.Clips.RemoveAt(state.Clips.Count - 1);
        StartQuadRun(state.WindowIndex);
    }

    private static UiRectangle GetTooltipFrame(in UiRectangle anchor, Vector2 size)
    {
        var anchorMiddle = anchor.Position.X + (anchor.Size.X / 2);
        var rightmost = Math.Max(Size.X - TooltipScreenMargin - size.X, TooltipScreenMargin);
        var left = Math.Clamp(MathF.Floor(anchorMiddle - (size.X / 2)), TooltipScreenMargin, rightmost);
        var topBelow = anchor.Position.Y + anchor.Size.Y + TooltipGap;
        var isBelow = topBelow + size.Y + TooltipScreenMargin <= Size.Y;
        var top = isBelow ? topBelow : anchor.Position.Y - TooltipGap - size.Y;
        return new UiRectangle
        {
            Position = new Vector2(left, top),
            Size = size
        };
    }
}
