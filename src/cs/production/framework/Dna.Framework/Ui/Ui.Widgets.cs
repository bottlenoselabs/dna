// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MaximumHeaderCount = 128;
    private const int TextCapacity = 256;
    private const float ItemSpacingX = 4;
    private const float ItemSpacingY = 3;
    private const float LabelSpacing = 4;
    private const float CheckInset = 3;
    private const float SliderWidth = 120;
    private const float GrabWidth = 6;
    private const float IndentWidth = 12;
    private const int ArrowWidth = 7;
    private const int ArrowLength = (ArrowWidth + 1) / 2;
    private const float ArrowStart = (FrameHeight - ArrowWidth) / 2;
    private const float ArrowAlong = (FrameHeight - ArrowLength) / 2;

    public static void Text(ReadOnlySpan<byte> utf8)
    {
        if (TryPlaceItem(MeasureText(utf8), out var item))
        {
            AddText(item.Position, utf8, UiColors.Text);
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
        var size = MeasureText(text) + new Vector2(FramePaddingX * 2, FramePaddingY * 2);
        if (!TryPlaceItem(new Vector2(size.X, Math.Max(size.Y, FrameHeight)), out var item))
        {
            return false;
        }

        var isClicked = Press(
            GetId(label),
            item,
            out var isHovered,
            out var isHeld);
        var color = isHeld ? UiColors.ButtonHeld : isHovered ? UiColors.ButtonHovered : UiColors.Button;
        AddRectangle(item, color);
        AddText(item.Position + new Vector2(FramePaddingX, FramePaddingY), text, UiColors.Text);
        return isClicked;
    }

    public static bool Checkbox(ReadOnlySpan<byte> label, ref bool value)
    {
        var text = GetLabel(label);
        var textWidth = MeasureText(text).X;
        if (!TryPlaceItem(new Vector2(FrameHeight + LabelSpacing + textWidth, FrameHeight), out var item))
        {
            return false;
        }

        var isClicked = Press(
            GetId(label),
            item,
            out var isHovered,
            out var isHeld);
        if (isClicked)
        {
            value = !value;
        }

        var box = new UiRectangle
        {
            Position = item.Position,
            Size = new Vector2(FrameHeight)
        };
        AddRectangle(box, GetFrameColor(isHovered, isHeld));
        if (value)
        {
            var check = new UiRectangle
            {
                Position = box.Position + new Vector2(CheckInset),
                Size = box.Size - new Vector2(CheckInset * 2)
            };
            AddRectangle(check, UiColors.CheckMark);
        }

        AddText(item.Position + new Vector2(FrameHeight + LabelSpacing, FramePaddingY), text, UiColors.Text);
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
        var width = Math.Max(state.ContentWidth - state.Indent, FrameHeight + MeasureText(text).X + FramePaddingX);
        if (!TryPlaceItem(new Vector2(width, FrameHeight), out var item))
        {
            return false;
        }

        var id = GetId(label);
        ref var header = ref FindOrAddHeader(id, out var isFound);
        var isClicked = Press(
            id,
            item,
            out var isHovered,
            out var isHeld);
        if (isClicked && isFound)
        {
            header.IsOpen = !header.IsOpen;
        }

        var color = isHeld ? UiColors.HeaderHeld : isHovered ? UiColors.HeaderHovered : UiColors.Header;
        var isOpen = isFound && header.IsOpen;
        AddRectangle(item, color);
        AddArrow(item.Position, isOpen);
        AddText(item.Position + new Vector2(FrameHeight, FramePaddingY), text, UiColors.Text);
        return isOpen;
    }

    public static void Separator()
    {
        ref var state = ref State;
        if (TryPlaceItem(new Vector2(state.ContentWidth - state.Indent, 1), out var item))
        {
            AddRectangle(item, UiColors.Border);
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
        var textWidth = MeasureText(text).X;
        if (!TryPlaceItem(new Vector2(SliderWidth + LabelSpacing + textWidth, FrameHeight), out var item))
        {
            return false;
        }

        var frame = new UiRectangle
        {
            Position = item.Position,
            Size = new Vector2(SliderWidth, FrameHeight)
        };
        _ = Press(
            GetId(label),
            frame,
            out var isHovered,
            out var isHeld);
        var range = maximum - minimum;
        var isChanged = false;
        if (isHeld && range > 0)
        {
            var grabbed = (state.MousePosition.X - frame.Position.X - (GrabWidth / 2)) / (SliderWidth - GrabWidth);
            var newValue = minimum + (Math.Clamp(grabbed, 0, 1) * range);
            newValue = isWhole ? MathF.Round(newValue) : newValue;
            isChanged = newValue != value;
            value = newValue;
        }

        var fraction = range > 0 ? Math.Clamp((value - minimum) / range, 0, 1) : 0;
        var grab = new UiRectangle
        {
            Position = frame.Position + new Vector2(fraction * (SliderWidth - GrabWidth), 1),
            Size = new Vector2(GrabWidth, FrameHeight - 2)
        };
        AddRectangle(frame, GetFrameColor(isHovered, isHeld));
        AddRectangle(grab, isHeld ? UiColors.SliderGrabHeld : UiColors.SliderGrab);
        state.Text.Clear();
        _ = isWhole ? state.Text.AppendFormat("{0}"u8, (int)MathF.Round(value)) : state.Text.AppendFormat("{0:F2}"u8, value);
        var valueText = state.Text.AsUtf8();
        var valueX = (SliderWidth - MeasureText(valueText).X) / 2;
        AddText(frame.Position + new Vector2(valueX, FramePaddingY), valueText, UiColors.Text);
        AddText(item.Position + new Vector2(SliderWidth + LabelSpacing, FramePaddingY), text, UiColors.Text);
        return isChanged;
    }

    private static Vector4 GetFrameColor(bool isHovered, bool isHeld)
    {
        return isHeld ? UiColors.FrameHeld : isHovered ? UiColors.FrameHovered : UiColors.Frame;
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

    private static void AddArrow(Vector2 topLeft, bool isDown)
    {
        for (var i = 0; i < ArrowLength; i++)
        {
            var across = (ArrowWidth / 2) - i;
            var line = new UiRectangle
            {
                Position = isDown
                    ? topLeft + new Vector2(ArrowStart + i, ArrowAlong + i)
                    : topLeft + new Vector2(ArrowAlong + i, ArrowStart + i),
                Size = isDown ? new Vector2((across * 2) + 1, 1) : new Vector2(1, (across * 2) + 1)
            };
            AddRectangle(line, UiColors.Text);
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
        state.PreviousItemTop = topLeft.Y;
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

        var position = state.IsSameLine ? new Vector2(state.PreviousItemRight + ItemSpacingX, state.PreviousItemTop) : state.Cursor;
        item = new UiRectangle
        {
            Position = position,
            Size = size
        };
        state.LineBottom = state.IsSameLine ? Math.Max(state.LineBottom, position.Y + size.Y) : position.Y + size.Y;
        state.PreviousItemRight = position.X + size.X;
        state.PreviousItemTop = position.Y;
        state.Cursor = new Vector2(state.ContentTopLeft.X + state.Indent, state.LineBottom + ItemSpacingY);
        state.ContentMax = Vector2.Max(state.ContentMax, position + size);
        state.IsSameLine = false;
        return true;
    }
}
