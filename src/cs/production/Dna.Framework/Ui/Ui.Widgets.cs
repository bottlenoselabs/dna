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

    private static ArrayFixed<UiHeader> _headers;
    private static StringFixed _text;
    private static Vector2 _contentTopLeft;
    private static Vector2 _contentMax;
    private static Vector2 _cursor;
    private static float _contentWidth;
    private static float _indent;
    private static float _previousItemRight;
    private static float _previousItemTop;
    private static float _lineBottom;
    private static bool _isSameLine;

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
        _text.Clear();
        _ = _text.AppendFormat(template, value0);
        Text(_text.AsUtf8());
    }

    public static void Text(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        _text.Clear();
        _ = _text.AppendFormat(template, value0, value1);
        Text(_text.AsUtf8());
    }

    public static void Text(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        _text.Clear();
        _ = _text.AppendFormat(template, value0, value1, value2);
        Text(_text.AsUtf8());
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
        var text = GetLabel(label);
        var width = Math.Max(_contentWidth - _indent, FrameHeight + MeasureText(text).X + FramePaddingX);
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
        if (TryPlaceItem(new Vector2(_contentWidth - _indent, 1), out var item))
        {
            AddRectangle(item, UiColors.Border);
        }
    }

    public static void SameLine()
    {
        _isSameLine = true;
    }

    public static void Indent()
    {
        _indent += IndentWidth;
        _cursor = new Vector2(_contentTopLeft.X + _indent, _cursor.Y);
    }

    public static void Unindent()
    {
        if (_indent < IndentWidth)
        {
            Checks.Fail("Ui.Unindent was called more times than Ui.Indent."u8);
            return;
        }

        _indent -= IndentWidth;
        _cursor = new Vector2(_contentTopLeft.X + _indent, _cursor.Y);
    }

    private static bool Slider(
        ReadOnlySpan<byte> label,
        ref float value,
        float minimum,
        float maximum,
        bool isWhole)
    {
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
            var grabbed = (_mousePosition.X - frame.Position.X - (GrabWidth / 2)) / (SliderWidth - GrabWidth);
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
        _text.Clear();
        _ = isWhole ? _text.AppendFormat("{0}"u8, (int)MathF.Round(value)) : _text.AppendFormat("{0:F2}"u8, value);
        var valueText = _text.AsUtf8();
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
        for (var i = 0; i < _headers.Count; i++)
        {
            if (_headers[i].Id == id)
            {
                isFound = true;
                return ref _headers[i];
            }
        }

        var header = new UiHeader { Id = id };
        isFound = _headers.Add(header);
        if (!isFound)
        {
            Checks.Fail("The Ui has {0} collapsing headers, as many as it can hold."u8, MaximumHeaderCount);
            return ref Unsafe.NullRef<UiHeader>();
        }

        return ref _headers[_headers.Count - 1];
    }

    private static void InitializeWidgets()
    {
        _headers = ArrayFixed.Create<UiHeader>(Memory.Allocator, MaximumHeaderCount);
        _text = StringFixed.Create(Memory.Allocator, TextCapacity);
    }

    private static void ShutdownWidgets()
    {
        _text.Destroy();
        _headers.Destroy();
        _text = default;
        _headers = default;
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
        _contentTopLeft = topLeft;
        _contentMax = topLeft;
        _cursor = topLeft;
        _contentWidth = contentWidth;
        _indent = 0;
        _previousItemRight = topLeft.X;
        _previousItemTop = topLeft.Y;
        _lineBottom = topLeft.Y;
        _isSameLine = false;
    }

    private static Vector2 EndLayout()
    {
        if (_indent > 0)
        {
            Checks.Fail("Each Ui.Indent needs a Ui.Unindent before Ui.EndWindow."u8);
            _indent = 0;
        }

        return _contentMax - _contentTopLeft;
    }

    private static bool TryPlaceItem(Vector2 size, out UiRectangle item)
    {
        if (_windowIndex < 0)
        {
            Checks.Fail("The Ui's widgets go between a Ui.BeginWindow that returned true and Ui.EndWindow."u8);
            item = default;
            return false;
        }

        var position = _isSameLine ? new Vector2(_previousItemRight + ItemSpacingX, _previousItemTop) : _cursor;
        item = new UiRectangle
        {
            Position = position,
            Size = size
        };
        _lineBottom = _isSameLine ? Math.Max(_lineBottom, position.Y + size.Y) : position.Y + size.Y;
        _previousItemRight = position.X + size.X;
        _previousItemTop = position.Y;
        _cursor = new Vector2(_contentTopLeft.X + _indent, _lineBottom + ItemSpacingY);
        _contentMax = Vector2.Max(_contentMax, position + size);
        _isSameLine = false;
        return true;
    }
}
