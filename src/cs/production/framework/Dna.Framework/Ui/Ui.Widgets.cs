// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MaximumHeaderCount = 128;
    private const int TextCapacity = 256;
    private const float ItemSpacingX = UiSizes.Space2;
    private const float ItemSpacingY = UiSizes.Space1;
    private const float LabelSpacing = UiSizes.Space2;
    private const float IndentWidth = UiSizes.Space4;
    private const float TextInsetY = (UiFont.LineHeight - UiFont.Height) / 2;
    private const float RowTextTop = (UiSizes.RowHeight - UiFont.Height) / 2;
    private const float HeaderTextTop = (UiSizes.HeaderHeight - UiFont.Height) / 2;
    private const float ButtonPaddingX = UiSizes.Space2;
    private const float CheckboxSize = 14;
    private const float CheckboxTop = (UiSizes.RowHeight - CheckboxSize) / 2;
    private const int CheckLongLegLength = 6;
    private const int CheckShortLegLength = 3;
    private const float CheckStrokeHeight = 2;
    private const float SliderWidth = 120;
    private const float SliderRailHeight = 4;
    private const float SliderRailTop = (UiSizes.RowHeight - SliderRailHeight) / 2;
    private const float SliderThumbSize = 12;
    private const float SliderThumbTop = (UiSizes.RowHeight - SliderThumbSize) / 2;
    private const float SliderValueWidth = 40;
    private const float SeparatorHeight = 16;
    private const float SeparatorLineTop = SeparatorHeight / 2;
    private const float HeaderArrowLeft = UiSizes.Space2;
    private const float HeaderArrowSize = UiFont.Height;
    private const float HeaderTitleLeft = HeaderArrowLeft + HeaderArrowSize + UiSizes.Space2;
    private const int ArrowWidth = 7;
    private const int ArrowLength = (ArrowWidth + 1) / 2;

    private static readonly Vector2 CheckCorner = new(5, 9);

    public static void Text(ReadOnlySpan<byte> utf8)
    {
        var lines = MeasureText(utf8) + new Vector2(0, TextInsetY * 2);
        if (TryPlaceItem(lines, out var item))
        {
            AddText(item.Position + new Vector2(0, TextInsetY), utf8, UiColors.Text);
        }
    }

    public static void Text(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0);
        Text(state.Text.AsUtf8());
    }

    public static void Text(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0, value1);
        Text(state.Text.AsUtf8());
    }

    public static void Text(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0, value1, value2);
        Text(state.Text.AsUtf8());
    }

    public static bool Button(ReadOnlySpan<byte> label)
    {
        var text = GetLabel(label);
        var size = MeasureText(text) + new Vector2(ButtonPaddingX * 2, RowTextTop * 2);
        if (!TryPlaceItem(new Vector2(size.X, Math.Max(size.Y, UiSizes.RowHeight)), out var item))
        {
            return false;
        }

        var isClicked = Press(
            GetId(label),
            item,
            out var isHovered,
            out var isHeld);
        AddBorderedRectangle(
            item,
            UiSizes.RadiusMedium,
            isHovered || isHeld ? UiColors.Divider : UiColors.BackgroundRaised,
            UiColors.BorderStrong);
        AddText(item.Position + new Vector2(ButtonPaddingX, RowTextTop), text, UiColors.Text);
        return isClicked;
    }

    public static bool Checkbox(ReadOnlySpan<byte> label, ref bool value)
    {
        var text = GetLabel(label);
        var textWidth = MeasureText(text).X;
        if (!TryPlaceItem(new Vector2(CheckboxSize + LabelSpacing + textWidth, UiSizes.RowHeight), out var item))
        {
            return false;
        }

        var isClicked = Press(
            GetId(label),
            item,
            out _,
            out _);
        if (isClicked)
        {
            value = !value;
        }

        var box = new UiRectangle
        {
            Position = item.Position + new Vector2(0, CheckboxTop),
            Size = new Vector2(CheckboxSize)
        };
        if (value)
        {
            AddRoundRectangle(box, UiSizes.RadiusSmall, UiColors.Accent);
            AddCheckMark(box.Position);
        }
        else
        {
            AddBorderedRectangle(
                box,
                UiSizes.RadiusSmall,
                UiColors.BackgroundViewport,
                UiColors.BorderStrong);
        }

        AddText(item.Position + new Vector2(CheckboxSize + LabelSpacing, RowTextTop), text, UiColors.Text);
        return isClicked;
    }

    public static bool Slider(
        ReadOnlySpan<byte> label,
        ref float value,
        float minimum,
        float maximum)
    {
        return Slider(
            label,
            ref value,
            minimum,
            maximum,
            false);
    }

    public static bool Slider(
        ReadOnlySpan<byte> label,
        ref int value,
        int minimum,
        int maximum)
    {
        var number = (float)value;
        var isChanged = Slider(
            label,
            ref number,
            minimum,
            maximum,
            true);
        value = (int)MathF.Round(number);
        return isChanged;
    }

    public static bool CollapsingHeader(ReadOnlySpan<byte> label)
    {
        ref var state = ref State;
        var text = GetLabel(label);
        var width = Math.Max(state.ContentWidth - state.Indent, HeaderTitleLeft + MeasureText(text).X + UiSizes.Space1);
        if (!TryPlaceItem(new Vector2(width, UiSizes.HeaderHeight), out var item))
        {
            return false;
        }

        var id = GetId(label);
        ref var header = ref FindOrAddHeader(id, out var isFound);
        var isClicked = Press(
            id,
            item,
            out _,
            out _);
        if (isClicked && isFound)
        {
            header.IsOpen = !header.IsOpen;
        }

        var isOpen = isFound && header.IsOpen;
        var arrow = new UiRectangle
        {
            Position = item.Position + new Vector2(HeaderArrowLeft, HeaderTextTop),
            Size = new Vector2(HeaderArrowSize)
        };
        AddRoundRectangle(item, UiSizes.RadiusMedium, UiColors.BackgroundRaised);
        AddArrow(arrow, isOpen, UiColors.TextMuted);
        AddText(item.Position + new Vector2(HeaderTitleLeft, HeaderTextTop), text, UiColors.TextMuted);
        return isOpen;
    }

    public static void Separator()
    {
        ref var state = ref State;
        if (TryPlaceItem(new Vector2(state.ContentWidth - state.Indent, SeparatorHeight), out var item))
        {
            var line = new UiRectangle
            {
                Position = item.Position + new Vector2(0, SeparatorLineTop),
                Size = new Vector2(item.Size.X, UiSizes.BorderWidth)
            };
            AddRectangle(line, UiColors.Divider);
        }
    }

    public static void SameLine()
    {
        State.IsSameLine = true;
    }

    public static void Indent()
    {
        ref var state = ref State;
        state.Indent += IndentWidth;
        state.Cursor = new Vector2(state.ContentTopLeft.X + state.Indent, state.Cursor.Y);
    }

    public static void Unindent()
    {
        ref var state = ref State;
        if (state.Indent < IndentWidth)
        {
            Checks.Fail("Ui.Unindent was called more times than Ui.Indent."u8);
            return;
        }

        state.Indent -= IndentWidth;
        state.Cursor = new Vector2(state.ContentTopLeft.X + state.Indent, state.Cursor.Y);
    }

    private static bool Slider(
        ReadOnlySpan<byte> label,
        ref float value,
        float minimum,
        float maximum,
        bool isWhole)
    {
        ref var state = ref State;
        var text = GetLabel(label);
        var valueRight = SliderWidth + LabelSpacing + SliderValueWidth;
        var labelLeft = valueRight + LabelSpacing;
        if (!TryPlaceItem(new Vector2(labelLeft + MeasureText(text).X, UiSizes.RowHeight), out var item))
        {
            return false;
        }

        var track = new UiRectangle
        {
            Position = item.Position,
            Size = new Vector2(SliderWidth, UiSizes.RowHeight)
        };
        _ = Press(
            GetId(label),
            track,
            out _,
            out var isHeld);
        var range = maximum - minimum;
        var thumbTravel = SliderWidth - SliderThumbSize;
        var isChanged = false;
        if (isHeld && range > 0)
        {
            var grabbed = (state.MousePosition.X - track.Position.X - (SliderThumbSize / 2)) / thumbTravel;
            var newValue = minimum + (Math.Clamp(grabbed, 0, 1) * range);
            newValue = isWhole ? MathF.Round(newValue) : newValue;
            isChanged = newValue != value;
            value = newValue;
        }

        var fraction = range > 0 ? Math.Clamp((value - minimum) / range, 0, 1) : 0;
        var thumbLeft = fraction * thumbTravel;
        var rail = new UiRectangle
        {
            Position = track.Position + new Vector2(0, SliderRailTop),
            Size = new Vector2(SliderWidth, SliderRailHeight)
        };
        var fill = rail with
        {
            Size = new Vector2(thumbLeft + (SliderThumbSize / 2), SliderRailHeight)
        };
        var thumb = new UiRectangle
        {
            Position = track.Position + new Vector2(thumbLeft, SliderThumbTop),
            Size = new Vector2(SliderThumbSize)
        };
        AddRoundRectangle(rail, UiSizes.RadiusSmall, UiColors.BorderStrong);
        AddRoundRectangle(fill, UiSizes.RadiusSmall, UiColors.Accent);
        AddBorderedRectangle(
            thumb,
            SliderThumbSize / 2,
            UiColors.Text,
            UiColors.BackgroundViewport);
        state.Text.Clear();
        _ = isWhole ? state.Text.AppendFormat("{0}"u8, (int)MathF.Round(value)) : state.Text.AppendFormat("{0:F2}"u8, value);
        var valueText = state.Text.AsUtf8();
        var valueLeft = valueRight - MeasureText(valueText).X;
        AddText(item.Position + new Vector2(valueLeft, RowTextTop), valueText, UiColors.TextMuted);
        AddText(item.Position + new Vector2(labelLeft, RowTextTop), text, UiColors.Text);
        return isChanged;
    }

    private static ref UiHeader FindOrAddHeader(uint id, out bool isFound)
    {
        ref var state = ref State;
        for (var i = 0; i < state.Headers.Count; i++)
        {
            if (state.Headers[i].Id == id)
            {
                isFound = true;
                return ref state.Headers[i];
            }
        }

        var header = new UiHeader { Id = id };
        isFound = state.Headers.Add(header);
        if (!isFound)
        {
            Checks.Fail("The Ui has {0} collapsing headers, as many as it can hold."u8, MaximumHeaderCount);
            return ref Unsafe.NullRef<UiHeader>();
        }

        return ref state.Headers[state.Headers.Count - 1];
    }

    private static void InitializeWidgets()
    {
        ref var state = ref State;
        state.Headers = ArrayFixed.Create<UiHeader>(Memory.Allocator, MaximumHeaderCount);
        state.Text = StringFixed.Create(Memory.Allocator, TextCapacity);
    }

    private static void ShutdownWidgets()
    {
        ref var state = ref State;
        state.Text.Destroy();
        state.Headers.Destroy();
        state.Text = default;
        state.Headers = default;
    }

    private static void AddRoundRectangle(
        in UiRectangle rectangle,
        float radius,
        Vector4 color)
    {
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(radius) };
        AddRectangle(rectangle, color, options);
    }

    private static void AddBorderedRectangle(
        in UiRectangle rectangle,
        float radius,
        Vector4 color,
        Vector4 borderColor)
    {
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(radius),
            BorderWidth = UiSizes.BorderWidth,
            BorderColor = borderColor
        };
        AddRectangle(rectangle, color, options);
    }

    private static void AddCheckMark(Vector2 boxTopLeft)
    {
        var corner = boxTopLeft + CheckCorner;
        var strokeSize = new Vector2(1, CheckStrokeHeight);
        for (var i = 0; i < CheckLongLegLength; i++)
        {
            var longLeg = new UiRectangle
            {
                Position = corner + new Vector2(i, -i),
                Size = strokeSize
            };
            AddRectangle(longLeg, UiColors.OnAccent);
        }

        for (var i = 1; i < CheckShortLegLength; i++)
        {
            var shortLeg = new UiRectangle
            {
                Position = corner + new Vector2(-i, -i),
                Size = strokeSize
            };
            AddRectangle(shortLeg, UiColors.OnAccent);
        }
    }

    private static void AddArrow(
        in UiRectangle box,
        bool isDown,
        Vector4 color)
    {
        var start = MathF.Floor((box.Size.X - ArrowWidth) / 2);
        var along = MathF.Floor((box.Size.X - ArrowLength) / 2);
        for (var i = 0; i < ArrowLength; i++)
        {
            var across = (ArrowWidth / 2) - i;
            var line = new UiRectangle
            {
                Position = isDown
                    ? box.Position + new Vector2(start + i, along + i)
                    : box.Position + new Vector2(along + i, start + i),
                Size = isDown ? new Vector2((across * 2) + 1, 1) : new Vector2(1, (across * 2) + 1)
            };
            AddRectangle(line, color);
        }
    }

    private static void BeginLayout(Vector2 topLeft, float contentWidth)
    {
        ref var state = ref State;
        state.ContentTopLeft = topLeft;
        state.ContentMax = topLeft;
        state.Cursor = topLeft;
        state.ContentWidth = contentWidth;
        state.Indent = 0;
        state.PreviousItemRight = topLeft.X;
        state.LineTop = topLeft.Y;
        state.LineBottom = topLeft.Y;
        state.IsSameLine = false;
    }

    private static Vector2 EndLayout()
    {
        ref var state = ref State;
        if (state.Indent > 0)
        {
            Checks.Fail("Each Ui.Indent needs a Ui.Unindent before Ui.EndWindow."u8);
            state.Indent = 0;
        }

        return state.ContentMax - state.ContentTopLeft;
    }

    private static bool TryPlaceItem(Vector2 size, out UiRectangle item)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0)
        {
            Checks.Fail("The Ui's widgets go between a Ui.BeginWindow that returned true and Ui.EndWindow."u8);
            item = default;
            return false;
        }

        var position = state.Cursor;
        if (state.IsSameLine)
        {
            var lineHeight = state.LineBottom - state.LineTop;
            var down = Math.Max(0, MathF.Floor((lineHeight - size.Y) / 2));
            position = new Vector2(state.PreviousItemRight + ItemSpacingX, state.LineTop + down);
        }
        else
        {
            state.LineTop = position.Y;
            state.LineBottom = position.Y;
        }

        item = new UiRectangle
        {
            Position = position,
            Size = size
        };
        state.LineBottom = Math.Max(state.LineBottom, position.Y + size.Y);
        state.PreviousItemRight = position.X + size.X;
        state.Cursor = new Vector2(state.ContentTopLeft.X + state.Indent, state.LineBottom + ItemSpacingY);
        state.ContentMax = Vector2.Max(state.ContentMax, position + size);
        state.IsSameLine = false;
        return true;
    }
}
