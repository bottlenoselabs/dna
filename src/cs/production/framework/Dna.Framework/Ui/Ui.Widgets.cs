// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int TextCapacity = 256;
    private const int TypedCapacity = 256;
    private const int ShownTextCapacity = 256;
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

    public static void Text(ReadOnlySpan<byte> utf8)
    {
        Text(utf8, UiTextStyle.Label);
    }

    public static void Text(ReadOnlySpan<byte> utf8, UiTextStyle style)
    {
        var spaceInALine = UiTextStyles.GetLineHeight(style) - UiTextStyles.GetHeight(style);
        var lines = MeasureText(utf8, style) + new Vector2(0, spaceInALine);
        if (TryPlaceItem(lines, out var item))
        {
            var spaceAbove = MathF.Floor(spaceInALine / 2);
            AddText(
                item.Position + new Vector2(0, spaceAbove),
                utf8,
                style,
                Colors.Text);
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

    public static void TextWrapped(ReadOnlySpan<byte> utf8)
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        var isFitted = state.WindowIndex >= 0 && state.Windows[state.WindowIndex].IsFitted;
        var left = layout.IsSameLine ? layout.PreviousItemRight + ItemSpacingX : layout.Cursor.X;
        var room = isFitted ? float.MaxValue : layout.ContentTopLeft.X + layout.ContentWidth - left;
        var size = Vector2.Zero;
        var remaining = utf8;
        while (!remaining.IsEmpty)
        {
            var line = TakeNextLine(ref remaining, room);
            size = new Vector2(Math.Max(size.X, MeasureText(line).X), size.Y + UiTextStyles.LabelLineHeight);
        }

        if (!TryPlaceItem(size, out var item))
        {
            return;
        }

        var position = item.Position + new Vector2(0, (UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2);
        remaining = utf8;
        while (!remaining.IsEmpty)
        {
            AddText(position, TakeNextLine(ref remaining, room), Colors.Text);
            position.Y += UiTextStyles.LabelLineHeight;
        }
    }

    public static bool Checkbox(ReadOnlySpan<byte> label, ref bool value)
    {
        var text = GetLabel(label);
        var width = CheckboxSize + CheckboxTextGap + MeasureText(text).X;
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
        var id = GetId(label);
        var isClicked = Press(
            id,
            item,
            out _,
            out _);
        isClicked |= Focus(id, item, out var isFocused);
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
            AddRoundRectangle(box, Sizes.RadiusSmall, Colors.Accent);
            AddCenteredIcon(
                box,
                UiIcon.Check,
                Sizes.Icon,
                Colors.OnAccent);
        }
        else
        {
            AddBorderedRectangle(
                box,
                Sizes.RadiusSmall,
                Colors.BackgroundViewport,
                Colors.BorderStrong);
        }

        AddText(item.Position + new Vector2(CheckboxSize + CheckboxTextGap, RowTextTop), text, Colors.Text);
        if (isFocused)
        {
            AddFocusOutline(box, Sizes.RadiusSmall, ControlFocusOffset);
        }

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
            AddRectangle(line, Colors.Divider);
        }
    }

    public static void SameLine()
    {
        ref var layout = ref GetLayout(ref State);
        if (layout.IsRowFull)
        {
            Checks.Fail("Ui.SameLine was called after a widget that fills its row: a wide button, a table, or a slider or a dropdown in a form."u8);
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
            Checks.Fail("Ui.Unindent was called more times than Ui.Indent."u8);
            return;
        }

        layout.Indent -= IndentWidth;
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y);
    }

    internal static ReadOnlySpan<byte> TakeNextLine(ref ReadOnlySpan<byte> remaining, float room)
    {
        var lineEnd = remaining.IndexOf((byte)'\n');
        var line = lineEnd < 0 ? remaining : remaining[..lineEnd];
        var fitting = UiFont.CountBytesThatFit(
            line,
            UiTextStyle.Label,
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
        ReadOnlySpan<byte> label,
        ref float value,
        float minimum,
        float maximum,
        bool isWhole)
    {
        ref var state = ref State;
        if (!TryPlaceLabeledControl(GetLabel(label), SliderWidth + SliderValueGap + SliderValueWidth, out var control))
        {
            return false;
        }

        var track = new UiRectangle
        {
            Position = control.Position,
            Size = control.Size - new Vector2(SliderValueGap + SliderValueWidth, 0)
        };
        var id = GetId(label);
        _ = Press(
            id,
            track,
            out _,
            out var isHeld);
        _ = Focus(id, control, out var isFocused);
        var range = maximum - minimum;
        var thumbTravel = track.Size.X - SliderThumbSize;
        var newValue = value;
        if (isHeld && range > 0)
        {
            var grabbed = (state.MousePosition.X - track.Position.X - (SliderThumbSize / 2)) / thumbTravel;
            newValue = minimum + (Math.Clamp(grabbed, 0, 1) * range);
        }
        else if (state.Keys.Id == id && range > 0)
        {
            var step = isWhole ? 1 : range / SliderStepsInItsRange;
            newValue = MoveWithKeys(
                state.Keys,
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
        AddRoundRectangle(rail, Sizes.RadiusSmall, Colors.BorderStrong);
        AddRoundRectangle(fill, Sizes.RadiusSmall, Colors.Accent);
        AddBorderedRectangle(
            thumb,
            SliderThumbSize / 2,
            Colors.Text,
            Colors.BackgroundViewport);
        if (isFocused)
        {
            AddFocusOutline(thumb, SliderThumbSize / 2, ThumbFocusOffset);
        }

        state.Text.Clear();
        _ = isWhole ? state.Text.AppendFormat("{0}"u8, (int)MathF.Round(value)) : state.Text.AppendFormat("{0:F2}"u8, value);
        var valueText = state.Text.AsUtf8();
        var valueLeft = control.Size.X - MeasureText(valueText, UiTextStyle.Value).X;
        AddText(
            control.Position + new Vector2(valueLeft, RowTextTop),
            valueText,
            UiTextStyle.Value,
            Colors.TextMuted);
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
        return State.WidgetStates.TryGetValue(id, out var numbers) && numbers.X != 0;
    }

    internal static void SetOpen(uint id, bool isOpen)
    {
        SetWidgetNumbers(id, new Vector2(isOpen ? 1 : 0, 0));
    }

    internal static void SetWidgetNumbers(uint id, Vector2 numbers)
    {
        ref var state = ref State;
        if (state.WidgetStates.IsFull && !state.WidgetStates.ContainsKey(id))
        {
            Checks.Fail("The Ui keeps the state of {0} widgets, as many as it was initialized for: give Ui.Initialize a larger count."u8, state.WidgetStates.Capacity);
            return;
        }

        _ = state.WidgetStates.Set(id, numbers);
    }

    private static void InitializeWidgets(int maximumStateCount)
    {
        ref var state = ref State;
        state.WidgetStates = HashMapFixed.Create<uint, Vector2, HashKey<uint>>(Memory.Allocator, maximumStateCount);
        state.Text = StringFixed.Create(Memory.Allocator, TextCapacity);
        state.TypedSoon = StringFixed.Create(Memory.Allocator, TypedCapacity);
        state.Typed = StringFixed.Create(Memory.Allocator, TypedCapacity);
        state.TextFieldId = 0;
        state.SelectionId = 0;
        state.SelectionAnchor = 0;
        state.IsWordSelected = false;
        state.NumberTextId = 0;
        state.IsNumberTextShown = false;
        state.IsTypingCancelled = false;
        state.NumberText = StringFixed.Create(Memory.Allocator, NumberTextCapacity);
        state.ShownText = StringFixed.Create(Memory.Allocator, ShownTextCapacity);
        state.AutocompleteId = 0;
        state.AutocompleteText = StringFixed.Create(Memory.Allocator, ShownTextCapacity);
        state.Table = default;
        state.ListBox = default;
        state.ListBoxSelected = default;
        state.TableLabels = StringFixed.Create(Memory.Allocator, TableLabelsCapacity);
        state.IsMotionReduced = false;
        state.SafeAreaPercent = GameUi.DefaultSafeAreaPercent;
        state.GameScreen = new GameUiScreen { Hint = StringFixed.Create(Memory.Allocator, GameUi.HintCapacity) };
    }

    private static void ShutdownWidgets()
    {
        ref var state = ref State;
        state.TableLabels.Destroy();
        state.GameScreen.Hint.Destroy();
        state.GameScreen = default;
        state.Text.Destroy();
        state.TypedSoon.Destroy();
        state.Typed.Destroy();
        state.NumberText.Destroy();
        state.ShownText.Destroy();
        state.AutocompleteText.Destroy();
        state.WidgetStates.Destroy();
        Input.IsTextWanted = false;
        state.TableLabels = default;
        state.TableColumns = default;
        state.Panels = default;
        state.Text = default;
        state.TypedSoon = default;
        state.Typed = default;
        state.NumberText = default;
        state.ShownText = default;
        state.AutocompleteText = default;
        state.WidgetStates = default;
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
            BorderWidth = Sizes.BorderWidth,
            BorderColor = borderColor
        };
        AddRectangle(rectangle, color, options);
    }

    internal static void AddCenteredIcon(
        in UiRectangle box,
        UiIcon icon,
        float size,
        Vector4 color)
    {
        var centered = new UiRectangle
        {
            Position = box.Position + ((box.Size - new Vector2(size)) / 2),
            Size = new Vector2(size)
        };
        AddIcon(centered, icon, color);
    }

    private static ref UiLayout GetLayout(ref UiState state)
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
        layout.IsRowFull = false;
        layout.PanelCount = 0;
        layout.TreeDepth = 0;
        layout.LastItem = default;
    }

    private static Vector2 EndLayout()
    {
        ref var layout = ref GetLayout(ref State);
        EndTreeRows(ref layout);
        EndPanels(ref layout);
        ref var table = ref State.Table;
        if (table.IsOpen)
        {
            Checks.Fail("Ui.BeginTable needs a Ui.EndTable before Ui.EndWindow."u8);
            if (table.IsInDetail)
            {
                EndTableDetail();
            }

            table.IsOpen = false;
        }

        if (layout.Indent > 0)
        {
            Checks.Fail("Each Ui.Indent needs a Ui.Unindent before Ui.EndWindow."u8);
            layout.Indent = 0;
        }

        if (layout.IsInForm)
        {
            Checks.Fail("Ui.BeginForm needs a Ui.EndForm before Ui.EndWindow."u8);
        }

        if (State.ListBox.Id != 0)
        {
            Checks.Fail("Ui.BeginListBox needs a Ui.EndListBox before Ui.EndWindow."u8);
            EndListBox();
        }

        if (State.Timeline.Id != 0)
        {
            Checks.Fail("Ui.BeginTimeline needs a Ui.EndTimeline before Ui.EndWindow."u8);
            EndTimeline();
        }

        return layout.ContentMax - layout.ContentTopLeft;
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

        if (GameUi.IsInScreen(ref state))
        {
            Checks.Fail("A widget was shown between GameUi.BeginScreen and GameUi.EndScreen, where only a game menu and a game dialog go."u8);
            item = default;
            return false;
        }

        if (state.Table.IsOpen && !state.Table.IsInDetail)
        {
            Checks.Fail("A widget was shown between Ui.BeginTable and Ui.EndTable, where only the table's columns, rows and cells go, and widgets between Ui.BeginTableDetail and Ui.EndTableDetail."u8);
            item = default;
            return false;
        }

        if (state.ListBox.Id != 0)
        {
            Checks.Fail("A widget was shown between Ui.BeginListBox and Ui.EndListBox, where only Ui.ListBoxRow goes."u8);
            item = default;
            return false;
        }

        if (state.Timeline.Id != 0)
        {
            Checks.Fail("A widget was shown between Ui.BeginTimeline and Ui.EndTimeline, where only Ui.TimelineTrack and Ui.TimelineKey go."u8);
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
