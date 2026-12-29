// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float CheckboxSize = 14;
    private const float SliderWidth = 120;
    private const float SliderRailHeight = 4;
    private const float SliderThumbSize = 12;
    private const float SliderValueWidth = 40;
    private const float SliderStepsInItsRange = 100;
    private const float SliderStepsWithShift = 10;
    private const float SeparatorHeight = 16;
    private const float SeparatorLineTop = SeparatorHeight / 2;

    private static float ItemSpacingX => Sizes.Space2;

    private static float ItemSpacingY => Sizes.Space1;

    private static float IndentWidth => Sizes.Space4;

    private static float RowTextTop => (Sizes.RowHeight - UiTextStyles.LabelHeight) / 2;

    private static float HeaderTextTop => (Sizes.HeaderHeight - UiTextStyles.LabelHeight) / 2;

    private static float CheckboxTextGap => Sizes.Space2;

    private static float CheckboxTop => (Sizes.RowHeight - CheckboxSize) / 2;

    private static float SliderRailTop => (Sizes.RowHeight - SliderRailHeight) / 2;

    private static float SliderThumbTop => (Sizes.RowHeight - SliderThumbSize) / 2;

    private static float SliderValueGap => Sizes.Space2;

    public static void Text(StringSpan utf8)
    {
        Text(utf8, UiTextStyle.Label);
    }

    public static void Text(StringSpan utf8, UiTextStyle style)
    {
        var options = new EditorUiTextOptions { Style = style };
        Text(utf8, options);
    }

    public static void Text(StringSpan utf8, in EditorUiTextOptions options)
    {
        var lineHeight = GetTextLineHeight(options);
        var spaceInALine = lineHeight - UiTextStyles.GetHeight(options.Style);
        var iconWidth = GetTextIconWidth(options.Icon, utf8);
        var size = Ui.MeasureText(utf8, options.Style) + new Vector2(iconWidth, spaceInALine);
        size.Y = Math.Max(size.Y, lineHeight);
        if (TryPlaceItem(size, out var item))
        {
            var color = GetTextColor(options.Color);
            AddTextIcon(item, options, color);
            Ui.AddText(
                item.Position + new Vector2(iconWidth, MathF.Floor(spaceInALine / 2)),
                utf8,
                options.Style,
                color);
        }
    }

    public static void Text(
        StringSpan template,
        in StringFormatValue value0)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0);
        Text(state.Text);
    }

    public static void Text(
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0, value1);
        Text(state.Text);
    }

    public static void Text(
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0, value1, value2);
        Text(state.Text);
    }

    public static void TextWrapped(StringSpan utf8)
    {
        TextWrapped(utf8, default(EditorUiTextOptions));
    }

    public static void TextWrapped(StringSpan utf8, in EditorUiTextOptions options)
    {
        var size = default(EditorUiWrappedSize);
        TextWrapped(
            utf8,
            ref size,
            options);
    }

    public static void TextWrapped(StringSpan utf8, ref EditorUiWrappedSize size)
    {
        TextWrapped(
            utf8,
            ref size,
            default);
    }

    public static void TextWrapped(
        StringSpan utf8,
        ref EditorUiWrappedSize size,
        in EditorUiTextOptions options)
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        var isFitted = state.WindowIndex >= 0 && state.Windows[state.WindowIndex].IsFitted;
        var left = layout.IsSameLine ? layout.PreviousItemRight + ItemSpacingX : layout.Cursor.X;
        var iconWidth = GetTextIconWidth(options.Icon, utf8);
        var room = isFitted ? float.MaxValue : layout.ContentTopLeft.X + layout.ContentWidth - left - iconWidth;
        if (size.Room != room || size.TextLength != utf8.Length)
        {
            size.Size = MeasureWrapped(
                utf8,
                options.Style,
                room);
            size.Room = room;
            size.TextLength = utf8.Length;
        }

        if (TryPlaceItem(size.Size + new Vector2(iconWidth, 0), out var item) && Ui.IsInClip(item))
        {
            AddTextIcon(item, options, GetTextColor(options.Color));
            AddWrappedText(
                item.Position + new Vector2(iconWidth, 0),
                utf8,
                options,
                room);
        }
    }

    public static void Tag(StringSpan utf8)
    {
        var width = Ui.MeasureText(utf8, UiTextStyle.Value).X + (Sizes.Space1 * 2);
        if (!TryPlaceItem(new Vector2(MathF.Ceiling(width), UiTextStyles.LabelLineHeight), out var item))
        {
            return;
        }

        AddBorderedRectangle(
            item,
            Sizes.RadiusSmall,
            default,
            Ui.Colors.BorderStrong);
        Ui.AddText(
            item.Position + new Vector2(Sizes.Space1, (UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2),
            utf8,
            UiTextStyle.Value,
            Ui.Colors.TextMuted);
    }

    public static void Gap()
    {
        _ = TryPlaceItem(new Vector2(0, Sizes.Space1), out _);
    }

    public static bool Checkbox(StringSpan label, ref bool value)
    {
        var text = Ui.GetLabel(label);
        var width = CheckboxSize + CheckboxTextGap + Ui.MeasureText(text).X;
        var left = GetControlColumnLeft();
        if (!TryPlaceItem(new Vector2(left + width, Sizes.RowHeight), out var row))
        {
            return false;
        }

        var item = new UiRectangle
        {
            Position = row.Position + new Vector2(left, 0),
            Size = new Vector2(width, Sizes.RowHeight)
        };
        var id = Ui.GetId(label);
        var isClicked = PressControl(
            id,
            item,
            out _,
            out _);
        isClicked |= FocusControl(id, item, out var isFocused);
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
            AddRoundRectangle(box, Sizes.RadiusSmall, IsReadOnly ? Ui.Colors.BorderStrong : Ui.Colors.Accent);
            Ui.AddCenteredIcon(
                box,
                UiIcon.Check,
                Sizes.Icon,
                IsReadOnly ? Ui.Colors.TextMuted : Ui.Colors.OnAccent);
        }
        else
        {
            AddBorderedRectangle(
                box,
                Sizes.RadiusSmall,
                Ui.Colors.BackgroundViewport,
                Ui.Colors.BorderStrong);
        }

        Ui.AddText(item.Position + new Vector2(CheckboxSize + CheckboxTextGap, RowTextTop), text, ControlTextColor);
        if (isFocused)
        {
            AddFocusOutline(box, Sizes.RadiusSmall, ControlFocusOffset);
        }

        return isClicked;
    }

    public static bool Slider(
        StringSpan label,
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
        StringSpan label,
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
        value = isChanged ? (int)MathF.Round(number) : value;
        return isChanged;
    }

    public static void Separator()
    {
        if (State.WindowIndex == ToolbarIndex)
        {
            ShowToolbarSeparator();
            return;
        }

        ref var layout = ref GetLayout(ref State);
        if (TryPlaceItem(new Vector2(layout.ContentWidth - layout.Indent, SeparatorHeight), out var item))
        {
            var line = new UiRectangle
            {
                Position = item.Position + new Vector2(0, SeparatorLineTop),
                Size = new Vector2(item.Size.X, Sizes.BorderWidth)
            };
            Ui.AddRectangle(line, Ui.Colors.Divider);
        }
    }

    public static void SameLine()
    {
        ref var layout = ref GetLayout(ref State);
        if (layout.IsRowFull)
        {
            Checks.Fail("EditorUi.SameLine was called after a widget that fills its row: a wide button, a card, a table, or a slider or a dropdown in a form."u8);
            return;
        }

        layout.IsSameLine = true;
    }

    public static void Indent()
    {
        ref var layout = ref GetLayout(ref State);
        layout.Indent += IndentWidth;
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y);
    }

    public static void Unindent()
    {
        ref var layout = ref GetLayout(ref State);
        if (layout.Indent < IndentWidth)
        {
            Checks.Fail("EditorUi.Unindent was called more times than EditorUi.Indent."u8);
            return;
        }

        layout.Indent -= IndentWidth;
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y);
    }

    private static float GetTextIconWidth(UiIcon icon, StringSpan utf8)
    {
        if (icon == UiIcon.None)
        {
            return 0;
        }

        return utf8.IsEmpty ? Sizes.Icon : Sizes.Icon + Sizes.Space1;
    }

    private static Vector4 GetTextColor(EditorUiTextColor color)
    {
        return color switch
        {
            EditorUiTextColor.Muted => Ui.Colors.TextMuted,
            EditorUiTextColor.Success => Ui.Colors.Success,
            EditorUiTextColor.Error => Ui.Colors.Error,
            _ => Ui.Colors.Text
        };
    }

    private static float GetTextLineHeight(in EditorUiTextOptions options)
    {
        var lineHeight = UiTextStyles.GetLineHeight(options.Style);
        return options.IsRowTall ? Math.Max(lineHeight, Sizes.RowHeight) : lineHeight;
    }

    private static void AddTextIcon(
        in UiRectangle item,
        in EditorUiTextOptions options,
        Vector4 color)
    {
        if (options.Icon == UiIcon.None)
        {
            return;
        }

        var top = (GetTextLineHeight(options) - Sizes.Icon) / 2;
        var icon = new UiRectangle
        {
            Position = item.Position + new Vector2(0, top),
            Size = new Vector2(Sizes.Icon)
        };
        Ui.AddIcon(icon, options.Icon, color);
    }

    private static Vector2 MeasureWrapped(
        StringSpan utf8,
        UiTextStyle style,
        float room)
    {
        var lineHeight = UiTextStyles.GetLineHeight(style);
        var size = Vector2.Zero;
        var remaining = utf8.AsUtf8();
        while (!remaining.IsEmpty)
        {
            var line = TakeNextLine(
                ref remaining,
                style,
                room);
            size = new Vector2(Math.Max(size.X, Ui.MeasureText(line, style).X), size.Y + lineHeight);
        }

        return size;
    }

    private static void AddWrappedText(
        Vector2 topLeft,
        StringSpan utf8,
        in EditorUiTextOptions options,
        float room)
    {
        var position = topLeft;
        var lineHeight = UiTextStyles.GetLineHeight(options.Style);
        var lineSize = new Vector2(room, lineHeight);
        var lineToText = new Vector2(0, MathF.Floor((lineHeight - UiTextStyles.GetHeight(options.Style)) / 2));
        var color = GetTextColor(options.Color);
        var hasShown = false;
        var remaining = utf8.AsUtf8();
        while (!remaining.IsEmpty)
        {
            var text = TakeNextLine(
                ref remaining,
                options.Style,
                room);
            var line = new UiRectangle
            {
                Position = position,
                Size = lineSize
            };
            var isInSight = Ui.IsInClip(line);
            if (isInSight)
            {
                Ui.AddText(
                    position + lineToText,
                    text,
                    options.Style,
                    color);
            }
            else if (hasShown)
            {
                return;
            }

            hasShown = isInSight;
            position.Y += lineHeight;
        }
    }

    internal static ReadOnlySpan<byte> TakeNextLine(
        ref ReadOnlySpan<byte> remaining,
        UiTextStyle style,
        float room)
    {
        var lineEnd = remaining.IndexOf((byte)'\n');
        var line = lineEnd < 0 ? remaining : remaining[..lineEnd];
        var fitting = Ui.CountBytesThatFit(
            line,
            style,
            room,
            out _);
        if (fitting == line.Length)
        {
            remaining = remaining[(lineEnd < 0 ? line.Length : line.Length + 1)..];
            return line;
        }

        var space = line[..(fitting + 1)].LastIndexOf((byte)' ');
        if (space > 0)
        {
            remaining = remaining[(space + 1)..];
            return line[..space];
        }

        var length = Math.Max(fitting, FindNextCharacter(line, 0));
        remaining = remaining[length..];
        return line[..length];
    }

    private static bool Slider(
        StringSpan label,
        ref float value,
        float minimum,
        float maximum,
        bool isWhole)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (!TryPlaceLabeledControl(Ui.GetLabel(label), SliderWidth + SliderValueGap + SliderValueWidth, out var control))
        {
            return false;
        }

        var track = new UiRectangle
        {
            Position = control.Position,
            Size = control.Size - new Vector2(SliderValueGap + SliderValueWidth, 0)
        };
        var id = Ui.GetId(label);
        _ = PressControl(
            id,
            track,
            out _,
            out var isHeld);
        _ = FocusControl(id, control, out var isFocused);
        var range = maximum - minimum;
        var thumbTravel = track.Size.X - SliderThumbSize;
        var newValue = value;
        if (isHeld && range > 0)
        {
            var grabbed = (ui.MousePosition.X - track.Position.X - (SliderThumbSize / 2)) / thumbTravel;
            newValue = minimum + (Math.Clamp(grabbed, 0, 1) * range);
        }
        else if (ui.Keys.Id == id && range > 0)
        {
            var step = isWhole ? 1 : range / SliderStepsInItsRange;
            newValue = MoveWithKeys(
                ui.Keys,
                value,
                step,
                minimum,
                maximum);
        }

        newValue = isWhole ? MathF.Round(newValue) : newValue;
        var isChanged = newValue != value;
        value = newValue;

        var fraction = range > 0 ? Math.Clamp((value - minimum) / range, 0, 1) : 0;
        var thumbLeft = fraction * thumbTravel;
        var rail = new UiRectangle
        {
            Position = track.Position + new Vector2(0, SliderRailTop),
            Size = new Vector2(track.Size.X, SliderRailHeight)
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
        AddRoundRectangle(rail, Sizes.RadiusSmall, Ui.Colors.BorderStrong);
        AddRoundRectangle(fill, Sizes.RadiusSmall, IsReadOnly ? Ui.Colors.TextMuted : Ui.Colors.Accent);
        AddBorderedRectangle(
            thumb,
            SliderThumbSize / 2,
            ControlTextColor,
            Ui.Colors.BackgroundViewport);
        if (isFocused)
        {
            AddFocusOutline(thumb, SliderThumbSize / 2, ThumbFocusOffset);
        }

        state.Text.Clear();
        _ = isWhole ? state.Text.AppendFormat("{0}"u8, (int)MathF.Round(value)) : state.Text.AppendFormat("{0:F2}"u8, value);
        var valueText = state.Text.ToStringSpan();
        var valueLeft = control.Size.X - Ui.MeasureText(valueText, UiTextStyle.Value).X;
        Ui.AddText(
            control.Position + new Vector2(valueLeft, RowTextTop),
            valueText,
            UiTextStyle.Value,
            Ui.Colors.TextMuted);
        return isChanged;
    }

    private static float MoveWithKeys(
        in UiKeys keys,
        float value,
        float step,
        float minimum,
        float maximum)
    {
        if (keys.IsEndPressed)
        {
            return maximum;
        }

        if (keys.IsHomePressed)
        {
            return minimum;
        }

        var steps = keys.Arrows.X * (keys.IsShiftDown ? SliderStepsWithShift : 1);
        return Math.Clamp(value + (steps * step), minimum, maximum);
    }

    internal static bool IsOpen(uint id)
    {
        return Ui.TryGetWidgetNumbers(id, out var numbers) && numbers.X != 0;
    }

    internal static void SetOpen(uint id, bool isOpen)
    {
        Ui.SetWidgetNumbers(id, new Vector2(isOpen ? 1 : 0, 0));
    }

    private static void AddRoundRectangle(
        in UiRectangle rectangle,
        float radius,
        Vector4 color)
    {
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(radius) };
        Ui.AddRectangle(rectangle, color, options);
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
            BorderWidth = Sizes.BorderWidth,
            BorderColor = borderColor
        };
        Ui.AddRectangle(rectangle, color, options);
    }

    private static ref EditorUiLayout GetLayout(ref EditorUiState state)
    {
        return ref IsInPopup(ref state) ? ref state.PopupLayout : ref state.WindowLayout;
    }

    private static void BeginLayout(
        Vector2 topLeft,
        float contentWidth,
        float itemSpacingY)
    {
        ref var layout = ref GetLayout(ref State);
        layout.ContentTopLeft = topLeft;
        layout.ContentMax = topLeft;
        layout.Cursor = topLeft;
        layout.ContentWidth = contentWidth;
        layout.ItemSpacingY = itemSpacingY;
        layout.Indent = 0;
        layout.PreviousItemRight = topLeft.X;
        layout.LineTop = topLeft.Y;
        layout.LineBottom = topLeft.Y;
        layout.IsSameLine = false;
        layout.IsInForm = false;
        layout.IsInCard = false;
        layout.IsRowFull = false;
        layout.PanelCount = 0;
        layout.TreeDepth = 0;
        layout.LastItem = default;
        layout.CapturedFrame = default;
    }

    private static Vector2 EndLayout()
    {
        ref var layout = ref GetLayout(ref State);
        EndTreeRows(ref layout);
        EndPanels(ref layout);
        ref var table = ref State.Table;
        if (table.IsOpen)
        {
            Checks.Fail("EditorUi.BeginTable needs an EditorUi.EndTable before EditorUi.EndWindow."u8);
            if (table.IsInDetail)
            {
                EndTableDetail();
            }

            table.IsOpen = false;
        }

        if (layout.IsInCard)
        {
            Checks.Fail("EditorUi.BeginCard needs an EditorUi.EndCard before EditorUi.EndWindow."u8);
            _ = EndCard();
        }

        if (layout.CapturedFrame.Size.Y > 0)
        {
            Checks.Fail("EditorUi.BeginCapturedFrame needs an EditorUi.EndCapturedFrame before EditorUi.EndWindow."u8);
            layout.CapturedFrame = default;
        }

        if (layout.Indent > 0)
        {
            Checks.Fail("Each EditorUi.Indent needs an EditorUi.Unindent before EditorUi.EndWindow."u8);
            layout.Indent = 0;
        }

        if (layout.IsInForm)
        {
            Checks.Fail("EditorUi.BeginForm needs an EditorUi.EndForm before EditorUi.EndWindow."u8);
        }

        if (State.ListBox.Id != 0)
        {
            Checks.Fail("EditorUi.BeginListBox needs an EditorUi.EndListBox before EditorUi.EndWindow."u8);
            EndListBox();
        }

        if (State.Timeline.Id != 0)
        {
            Checks.Fail("EditorUi.BeginTimeline needs an EditorUi.EndTimeline before EditorUi.EndWindow."u8);
            EndTimeline();
        }

        return layout.ContentMax - layout.ContentTopLeft;
    }

    private static bool TryPlaceItem(Vector2 size, out UiRectangle item)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0)
        {
            Checks.Fail("The Ui's widgets go between an EditorUi.BeginWindow that returned true and EditorUi.EndWindow."u8);
            item = default;
            return false;
        }

        if (state.Table.IsOpen && !state.Table.IsInDetail)
        {
            Checks.Fail("A widget was shown between EditorUi.BeginTable and EditorUi.EndTable, where only the table's columns, rows and cells go, and widgets between EditorUi.BeginTableDetail and EditorUi.EndTableDetail."u8);
            item = default;
            return false;
        }

        if (state.ListBox.Id != 0)
        {
            Checks.Fail("A widget was shown between EditorUi.BeginListBox and EditorUi.EndListBox, where only EditorUi.ListBoxRow goes."u8);
            item = default;
            return false;
        }

        if (state.Timeline.Id != 0)
        {
            Checks.Fail("A widget was shown between EditorUi.BeginTimeline and EditorUi.EndTimeline, where only EditorUi.TimelineTrack and EditorUi.TimelineKey go."u8);
            item = default;
            return false;
        }

        ref var layout = ref GetLayout(ref state);
        var position = layout.Cursor;
        if (layout.IsSameLine || (state.WindowIndex == ToolbarIndex && layout.LastItem.IsPlaced))
        {
            var lineHeight = layout.LineBottom - layout.LineTop;
            var down = Math.Max(0, MathF.Floor((lineHeight - size.Y) / 2));
            position = new Vector2(layout.PreviousItemRight + ItemSpacingX, layout.LineTop + down);
        }
        else
        {
            layout.LineTop = position.Y;
            layout.LineBottom = position.Y;
            if (state.WindowIndex == StatusBarIndex)
            {
                layout.LineBottom += Sizes.RowHeight;
                position.Y += MathF.Floor((Sizes.RowHeight - size.Y) / 2);
            }
        }

        item = new UiRectangle
        {
            Position = position,
            Size = size
        };
        layout.LineBottom = Math.Max(layout.LineBottom, position.Y + size.Y);
        layout.PreviousItemRight = position.X + size.X;
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.LineBottom + layout.ItemSpacingY);
        layout.ContentMax = Vector2.Max(layout.ContentMax, position + size);
        layout.IsSameLine = false;
        layout.IsRowFull = false;
        layout.LastItem = default;
        layout.LastItem.Rectangle = item;
        layout.LastItem.IsPlaced = true;
        return true;
    }
}
