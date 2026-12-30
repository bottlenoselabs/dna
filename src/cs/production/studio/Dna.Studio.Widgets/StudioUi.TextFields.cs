// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private const float SmallestTextFieldWidth = 120;
    private const float CaretWidth = 1;

    private static float TextFieldPaddingX => Sizes.Space2;

    private static float TextFieldIconGap => Sizes.Space1;

    private static float IconTop => (Sizes.RowHeight - Sizes.Icon) / 2;

    public static bool TextField(StringSpan label, [EndsRef] ref StringBounded text)
    {
        return TextField(
            label,
            ref text,
            default);
    }

    public static bool TextField(
        StringSpan label,
        [EndsRef] ref StringBounded text,
        in StudioUiTextFieldOptions options)
    {
        ref var state = ref State;
        if (!text.IsAlive)
        {
            Checks.Fail("StudioUi.TextField was given a StringBounded that isn't alive."u8);
            return false;
        }

        if (!TryPlaceTextField(Ui.GetLabel(label), GetTextFieldHeight(options), out var field))
        {
            return false;
        }

        return EditTextBox(
            Ui.GetId(label),
            field,
            GetTextArea(field, options),
            ref text,
            options,
            out _);
    }

    private static bool EditTextBox(
        uint id,
        in UiRectangle field,
        in UiRectangle textArea,
        ref StringBounded text,
        in StudioUiTextFieldOptions options,
        out bool isFocused)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        var isKept = Ui.TryGetWidgetNumbers(id, out var kept);
        var cursor = Utf8.FindCharacterStart(text.AsUtf8(), (int)kept.X);
        var anchor = state.SelectionId == id ? Utf8.FindCharacterStart(text.AsUtf8(), state.SelectionAnchor) : cursor;
        var scroll = kept.Y;
        _ = PressControl(
            id,
            field,
            out var isHovered,
            out var isHeld);
        var isMultiline = IsMultiline(options);
        var lineWidth = isMultiline ? Math.Max(textArea.Size.X - CaretWidth, 1) : OneLineWidth;
        var mouseX = ui.MousePosition.X - textArea.Position.X + GetScrollOffset(isMultiline, scroll).X;
        var line = default(StudioUiTextLine);
        if (isHeld)
        {
            line = FindLineUnderMouse(
                text.AsUtf8(),
                lineWidth,
                textArea,
                scroll);
        }

        if (isHeld && ui.IsPressed)
        {
            ui.FocusedId = id;
            state.IsWordSelected = ui.IsDoublePressed && line.End > line.Start;
            cursor = FindCursorInLine(text.AsUtf8(), line, mouseX);
            anchor = cursor;
        }
        else if (isHeld && ui.IsMouseDown && !state.IsWordSelected)
        {
            cursor = FindCursorInLine(text.AsUtf8(), line, mouseX);
        }

        if (isHeld && ui.IsPressed && state.IsWordSelected)
        {
            var character = FindCharacterUnder(text.AsUtf8()[line.Start..line.End], mouseX);
            var word = FindWordAt(text.AsUtf8(), line.Start + character);
            cursor = word.Cursor;
            anchor = word.Anchor;
        }

        _ = FocusControl(id, field, out isFocused);
        var isChanged = false;
        var selection = new StudioUiTextSelection
        {
            Cursor = cursor,
            Anchor = anchor
        };
        if (isFocused)
        {
            ui.TextFieldId = id;
            ui.MultilineFieldId = isMultiline ? id : 0;
            isChanged = EditText(
                id,
                ref text,
                ref selection,
                lineWidth);
            state.SelectionId = id;
            state.SelectionAnchor = selection.Anchor;
        }
        else
        {
            selection.Anchor = selection.Cursor;
        }

        if (isMultiline)
        {
            scroll = ScrollToRow(text.AsUtf8(), lineWidth, selection.Cursor, scroll, textArea.Size.Y);
        }
        else
        {
            scroll = ScrollToCursor(text.AsUtf8(), selection.Cursor, scroll, textArea.Size.X);
        }

        DrawTextField(
            field,
            textArea,
            text.AsUtf8(),
            options,
            selection,
            lineWidth,
            scroll,
            isFocused,
            isHovered);
        if (isKept || isFocused)
        {
            Ui.SetWidgetNumbers(id, new Vector2(selection.Cursor, scroll));
        }

        return isChanged;
    }

    private static void SelectAllText(
        ref StudioUiState state,
        uint id,
        int length)
    {
        state.SelectionId = id;
        state.SelectionAnchor = 0;
        Ui.SetWidgetNumbers(id, new Vector2(length, 0));
    }

    private static bool TryPlaceTextField(StringSpan label, out UiRectangle field)
    {
        return TryPlaceTextField(
            label,
            Sizes.RowHeight,
            out field);
    }

    private static bool TryPlaceTextField(
        StringSpan label,
        float height,
        out UiRectangle field)
    {
        if (GetLayout(ref State).IsInForm)
        {
            return TryPlaceField(label, height, out field);
        }

        var labelWidth = label.IsEmpty ? 0 : Sizes.LabelGap + Ui.MeasureText(label).X;
        if (!TryPlaceItem(new Vector2(SmallestTextFieldWidth + labelWidth, height), out var item))
        {
            field = default;
            return false;
        }

        var row = FillRow(item);
        field = new UiRectangle
        {
            Position = row.Position,
            Size = new Vector2(row.Size.X - labelWidth, height)
        };
        if (!label.IsEmpty)
        {
            Ui.AddText(row.Position + new Vector2(field.Size.X + Sizes.LabelGap, RowTextTop), label, Ui.Colors.Text);
        }

        return true;
    }

    private static UiRectangle GetTextArea(in UiRectangle field, in StudioUiTextFieldOptions options)
    {
        var left = TextFieldPaddingX + (options.Icon == UiIcon.None ? 0 : Sizes.Icon + TextFieldIconGap);
        var top = IsMultiline(options) ? Sizes.Space1 : 0;
        return new UiRectangle
        {
            Position = field.Position + new Vector2(left, top),
            Size = new Vector2(Math.Max(field.Size.X - left - TextFieldPaddingX, 0), field.Size.Y - (top * 2))
        };
    }

    private static Vector2 GetScrollOffset(bool isMultiline, float scroll)
    {
        return isMultiline ? new Vector2(0, scroll) : new Vector2(scroll, 0);
    }

    private static bool EditText(
        uint id,
        ref StringBounded text,
        ref StudioUiTextSelection selection,
        float lineWidth)
    {
        ref var ui = ref Ui.State;
        var isChanged = false;
        ref readonly var keys = ref ui.Keys;
        if (keys.Id == id)
        {
            isChanged |= UseKeys(
                ref text,
                ref selection,
                keys,
                lineWidth);
        }

        var typed = ui.Typed.AsUtf8();
        if (typed.IsEmpty)
        {
            return isChanged;
        }

        isChanged |= DeleteSelected(ref text, ref selection);
        var free = text.Capacity - text.AsUtf8().Length;
        var fitting = Utf8.FindCharacterStart(typed, Math.Min(typed.Length, free));
        if (fitting > 0)
        {
            _ = text.Insert(selection.Cursor, typed[..fitting]);
            selection.Cursor += fitting;
            selection.Anchor = selection.Cursor;
            isChanged = true;
        }

        return isChanged;
    }

    private static bool UseKeys(
        ref StringBounded text,
        ref StudioUiTextSelection selection,
        in UiKeys keys,
        float lineWidth)
    {
        if (keys.IsSelectAllPressed)
        {
            selection.Anchor = 0;
            selection.Cursor = text.AsUtf8().Length;
        }

        if ((keys.IsCopyPressed || keys.IsCutPressed) && !selection.IsEmpty)
        {
            Display.Copy(text.AsUtf8()[selection.Start..selection.End]);
        }

        var isChanged = keys.IsCutPressed && DeleteSelected(ref text, ref selection);
        isChanged |= DeleteCharacters(
            ref text,
            ref selection,
            keys);
        MoveCursor(
            text.AsUtf8(),
            ref selection,
            keys,
            lineWidth);
        return isChanged;
    }

    private static bool DeleteSelected(ref StringBounded text, ref StudioUiTextSelection selection)
    {
        if (selection.IsEmpty)
        {
            return false;
        }

        var start = selection.Start;
        text.Remove(start, selection.End - start);
        selection.Cursor = start;
        selection.Anchor = start;
        return true;
    }

    private static bool DeleteCharacters(
        ref StringBounded text,
        ref StudioUiTextSelection selection,
        in UiKeys keys)
    {
        var backspaceCount = keys.BackspaceCount;
        var deleteCount = keys.DeleteCount;
        var isChanged = backspaceCount + deleteCount > 0 && DeleteSelected(ref text, ref selection);
        if (isChanged && backspaceCount > 0)
        {
            backspaceCount--;
        }
        else if (isChanged)
        {
            deleteCount--;
        }

        var cursor = selection.Cursor;
        for (var i = 0; i < backspaceCount && cursor > 0; i++)
        {
            var start = FindPrevious(text.AsUtf8(), cursor, keys.IsByWord);
            text.Remove(start, cursor - start);
            cursor = start;
            isChanged = true;
        }

        for (var i = 0; i < deleteCount && cursor < text.AsUtf8().Length; i++)
        {
            var end = FindNext(text.AsUtf8(), cursor, keys.IsByWord);
            text.Remove(cursor, end - cursor);
            isChanged = true;
        }

        selection.Cursor = cursor;
        selection.Anchor = isChanged ? cursor : selection.Anchor;
        return isChanged;
    }

    private static void MoveCursor(
        ReadOnlySpan<byte> utf8,
        ref StudioUiTextSelection selection,
        in UiKeys keys,
        float lineWidth)
    {
        var isHomeOrEnd = keys.IsHomePressed || keys.IsEndPressed;
        var rowCount = lineWidth == OneLineWidth ? 0 : (int)keys.Arrows.Y;
        if (!isHomeOrEnd && keys.Arrows.X == 0 && rowCount == 0)
        {
            return;
        }

        if (!isHomeOrEnd && rowCount == 0 && !keys.IsShiftDown && !selection.IsEmpty)
        {
            selection.Cursor = keys.Arrows.X < 0 ? selection.Start : selection.End;
            selection.Anchor = selection.Cursor;
            return;
        }

        selection.Cursor = MoveCursor(
            utf8,
            selection.Cursor,
            keys,
            lineWidth);
        if (rowCount != 0)
        {
            selection.Cursor = MoveCursorByRows(
                utf8,
                lineWidth,
                selection.Cursor,
                rowCount);
        }

        if (!keys.IsShiftDown)
        {
            selection.Anchor = selection.Cursor;
        }
    }

    private static int MoveCursor(
        ReadOnlySpan<byte> utf8,
        int cursor,
        in UiKeys keys,
        float lineWidth)
    {
        if (keys.IsHomePressed)
        {
            return FindLineWithCursor(utf8, lineWidth, cursor).Start;
        }

        if (keys.IsEndPressed)
        {
            return GetLastCursor(utf8, FindLineWithCursor(utf8, lineWidth, cursor));
        }

        for (var i = 0; i < keys.Arrows.X && cursor < utf8.Length; i++)
        {
            cursor = FindNext(utf8, cursor, keys.IsByWord);
        }

        for (var i = 0; i < -keys.Arrows.X && cursor > 0; i++)
        {
            cursor = FindPrevious(utf8, cursor, keys.IsByWord);
        }

        return cursor;
    }

    private static int FindNextCharacter(ReadOnlySpan<byte> utf8, int index)
    {
        var next = index + 1;
        while (next < utf8.Length && IsContinuationByte(utf8[next]))
        {
            next++;
        }

        return Math.Min(next, utf8.Length);
    }

    private static bool IsContinuationByte(byte value)
    {
        return (value & 0xC0) == 0x80;
    }

    private static int FindCursorAt(ReadOnlySpan<byte> utf8, float x)
    {
        var cursor = 0;
        var left = 0f;
        while (cursor < utf8.Length)
        {
            var next = FindNextCharacter(utf8, cursor);
            var right = Ui.MeasureText(utf8[..next]).X;
            if (x < (left + right) / 2)
            {
                return cursor;
            }

            cursor = next;
            left = right;
        }

        return cursor;
    }

    private static float ScrollToCursor(
        ReadOnlySpan<byte> utf8,
        int cursor,
        float scroll,
        float width)
    {
        var caretLeft = Ui.MeasureText(utf8[..cursor]).X;
        var textWidth = Ui.MeasureText(utf8).X;
        if (caretLeft < scroll)
        {
            scroll = caretLeft;
        }
        else if (caretLeft + CaretWidth > scroll + width)
        {
            scroll = caretLeft + CaretWidth - width;
        }

        return Math.Clamp(scroll, 0, Math.Max(0, textWidth + CaretWidth - width));
    }

    private static void DrawTextField(
        in UiRectangle field,
        in UiRectangle textArea,
        ReadOnlySpan<byte> utf8,
        in StudioUiTextFieldOptions options,
        in StudioUiTextSelection selection,
        float lineWidth,
        float scroll,
        bool isFocused,
        bool isHovered)
    {
        AddBorderedRectangle(
            field,
            Sizes.RadiusMedium,
            Ui.Colors.BackgroundViewport,
            isHovered ? Ui.Colors.TextMuted : Ui.Colors.BorderStrong);
        if (isFocused)
        {
            AddFocusOutline(field, Sizes.RadiusMedium, ControlFocusOffset);
        }

        if (options.Icon != UiIcon.None)
        {
            var icon = new UiRectangle
            {
                Position = field.Position + new Vector2(TextFieldPaddingX, IconTop),
                Size = new Vector2(Sizes.Icon)
            };
            Ui.AddIcon(icon, options.Icon, Ui.Colors.TextMuted);
        }

        Ui.PushClip(textArea);
        var isMultiline = IsMultiline(options);
        var lineTextTop = isMultiline ? (TextLineHeight - UiTextStyles.LabelHeight) / 2 : RowTextTop;
        var textPosition = textArea.Position - GetScrollOffset(isMultiline, scroll) + new Vector2(0, lineTextTop);
        if (utf8.IsEmpty)
        {
            Ui.AddText(textPosition, options.Placeholder, Ui.Colors.TextMuted);
        }

        var line = FindLineInRow(utf8, lineWidth, isMultiline ? (int)(scroll / TextLineHeight) : 0);
        DrawLine(
            textPosition,
            utf8,
            line,
            selection);
        for (var i = 1; i < options.RowCount && line.HasNext; i++)
        {
            line = GetNextLine(utf8, lineWidth, line);
            DrawLine(
                textPosition,
                utf8,
                line,
                selection);
        }

        if (isFocused && selection.IsEmpty)
        {
            var cursorLine = FindLineWithCursor(utf8, lineWidth, selection.Cursor);
            var beforeCursor = utf8[cursorLine.Start..selection.Cursor];
            var caret = new UiRectangle
            {
                Position = textPosition + new Vector2(Ui.MeasureText(beforeCursor).X, cursorLine.Row * TextLineHeight),
                Size = new Vector2(CaretWidth, UiTextStyles.LabelHeight)
            };
            Ui.AddRectangle(caret, Ui.Colors.Text);
        }

        Ui.PopClip();
    }

    private static void DrawLine(
        Vector2 textPosition,
        ReadOnlySpan<byte> utf8,
        in StudioUiTextLine line,
        in StudioUiTextSelection selection)
    {
        var position = textPosition + new Vector2(0, line.Row * TextLineHeight);
        var lineText = utf8[line.Start..line.End];
        var isBreakSelected = line.NextStart > line.End && selection.Start <= line.End && selection.End > line.End;
        var selected = new StudioUiTextSelection
        {
            Anchor = Math.Clamp(selection.Start - line.Start, 0, lineText.Length),
            Cursor = Math.Clamp(selection.End - line.Start, 0, lineText.Length)
        };
        if (selected.IsEmpty && !isBreakSelected)
        {
            Ui.AddText(position, lineText, ControlTextColor);
        }
        else
        {
            DrawSelectedText(
                position,
                lineText,
                selected,
                isBreakSelected ? Sizes.Space1 : 0);
        }
    }

    private static void DrawSelectedText(
        Vector2 textPosition,
        ReadOnlySpan<byte> utf8,
        in StudioUiTextSelection selection,
        float breakWidth)
    {
        var startX = Ui.MeasureText(utf8[..selection.Start]).X;
        var endX = Ui.MeasureText(utf8[..selection.End]).X;
        var selected = new UiRectangle
        {
            Position = textPosition + new Vector2(startX, 0),
            Size = new Vector2(endX - startX + breakWidth, UiTextStyles.LabelHeight)
        };
        Ui.AddRectangle(selected, Ui.Colors.ToggleOn);
        Ui.AddText(textPosition, utf8[..selection.Start], Ui.Colors.Text);
        Ui.AddText(selected.Position, utf8[selection.Start..selection.End], Ui.Colors.OnToggle);
        Ui.AddText(textPosition + new Vector2(endX, 0), utf8[selection.End..], Ui.Colors.Text);
    }
}
