// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int TooltipLayer = -2;
    private const long TooltipDelayTicks = TimeSpan.TicksPerSecond / 2;
    private const float TooltipGap = 6;
    private const float TooltipPaddingX = UiSizes.Space2;
    private const float TooltipPaddingY = UiSizes.Space1;
    private const float TooltipScreenMargin = UiSizes.Space1;
    private const float TooltipTextLeft = UiSizes.BorderWidth + TooltipPaddingX;
    private const float TooltipTextTop = UiSizes.BorderWidth + TooltipPaddingY + ((UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2);
    private const float TooltipHeight = (UiSizes.BorderWidth * 2) + (TooltipPaddingY * 2) + UiTextStyles.LabelLineHeight;

    private static void ShowTooltip(
        uint id,
        in UiRectangle anchor,
        ReadOnlySpan<byte> text,
        bool isHovered,
        bool isFocused)
    {
        var isRested = isHovered && IsMouseRested(id);
        if (isRested || (isFocused && !IsMouseOnAnother(id)))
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
            UiSizes.RadiusMedium,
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
