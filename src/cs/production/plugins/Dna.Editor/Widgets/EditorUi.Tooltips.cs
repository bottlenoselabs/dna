// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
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
            Checks.Fail("EditorUi.Tooltip goes after the widget that it's for, in the same window or list."u8);
            return;
        }

        if (item.HasTooltip)
        {
            Checks.Fail("EditorUi.Tooltip was called after a widget that has a tooltip already: an icon-only button shows its name."u8);
            return;
        }

        item.HasTooltip = true;
        if (text.IsEmpty)
        {
            return;
        }

        var id = item.Id == 0 ? Ui.GetId(text) : item.Id;
        ShowTooltip(
            id,
            item.Rectangle,
            text,
            Ui.IsHovered(item.Rectangle),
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
        ref var ui = ref Ui.State;
        return state.Hover.Id != id && state.Hover.LastFrame >= ui.FrameCount - 1;
    }

    private static bool IsMouseRested(uint id)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        ref var hover = ref state.Hover;
        var wasOnIt = hover.Id == id && hover.LastFrame == ui.FrameCount - 1;
        if (!wasOnIt)
        {
            hover.Id = id;
            hover.Since = ui.Time;
            hover.IsPressed = false;
        }

        hover.LastFrame = ui.FrameCount;
        hover.IsPressed |= ui.IsPressed;
        var restedTicks = (ui.Time - hover.Since).Ticks;
        return !hover.IsPressed && restedTicks >= TooltipDelayTicks;
    }

    private static void AddTooltip(in UiRectangle anchor, ReadOnlySpan<byte> text)
    {
        ref var state = ref State;
        var size = new Vector2(Ui.MeasureText(text).X + (TooltipTextLeft * 2), TooltipHeight);
        var frame = GetTooltipFrame(anchor, size);
        var screen = new UiRectangle { Size = Ui.Size };
        BeginTooltipLayer();
        Ui.AddClip(screen);
        Ui.AddShadow(frame);
        AddBorderedRectangle(
            frame,
            Sizes.RadiusMedium,
            Ui.Colors.BackgroundViewport,
            Ui.Colors.BorderStrong);
        Ui.AddText(frame.Position + new Vector2(TooltipTextLeft, TooltipTextTop), text, Ui.Colors.Text);
        Ui.PopClip();
        Ui.EndLayer(default);
    }

    private static void BeginTooltipLayer()
    {
        var options = new UiLayerOptions { Level = UiLayerLevel.Tooltip };
        Ui.BeginLayer(Ui.GetWindowId("#tooltip"u8), options);
    }

    private static UiRectangle GetTooltipFrame(in UiRectangle anchor, Vector2 size)
    {
        var anchorMiddle = anchor.Position.X + (anchor.Size.X / 2);
        var rightmost = Math.Max(Ui.Size.X - TooltipScreenMargin - size.X, TooltipScreenMargin);
        var left = Math.Clamp(MathF.Floor(anchorMiddle - (size.X / 2)), TooltipScreenMargin, rightmost);
        var topBelow = anchor.Position.Y + anchor.Size.Y + TooltipGap;
        var isBelow = topBelow + size.Y + TooltipScreenMargin <= Ui.Size.Y;
        var top = isBelow ? topBelow : anchor.Position.Y - TooltipGap - size.Y;
        return new UiRectangle
        {
            Position = new Vector2(left, top),
            Size = size
        };
    }
}
