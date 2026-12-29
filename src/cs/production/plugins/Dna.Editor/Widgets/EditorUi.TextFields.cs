// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float SmallestTextFieldWidth = 120;
    private const float CaretWidth = 1;

    private static float TextFieldPaddingX => Sizes.Space2;

    private static float TextFieldIconGap => Sizes.Space1;

    private static float IconTop => (Sizes.RowHeight - Sizes.Icon) / 2;

    public static bool TextField(ReadOnlySpan<byte> label, [EndsRef] ref StringBounded text)
    {
        return TextField(
            label,
            ref text,
            default);
    }

    public static bool TextField(
        ReadOnlySpan<byte> label,
        [EndsRef] ref StringBounded text,
        in EditorUiTextFieldOptions options)
    {
        ref var state = ref State;
        if (!text.IsAlive)
        {
            Checks.Fail("EditorUi.TextField was given a StringBounded that isn't alive."u8);
            return false;
        }

        if (!TryPlaceTextField(Ui.GetLabel(label), out var field))
        {
            return false;
        }

        return EditTextBox(
            Ui.GetId(label),
            field,
            GetTextArea(field, options.Icon),
            ref text,
            options,
            out _);
    }

    private static bool EditTextBox(
        uint id,
        in UiRectangle field,
        in UiRectangle textArea,
        ref StringBounded text,
        in EditorUiTextFieldOptions options,
        out bool isFocused)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        var isKept = Ui.TryGetWidgetNumbers(id, out var kept);
        var cursor = Utf8.FindCharacterStart(text.AsUtf8(), (int)kept.X);
        var anchor = state.SelectionId == id ? Utf8.FindCharacterStart(text.AsUtf8(), state.SelectionAnchor) : cursor;
        var scroll = kept.Y;
        _ = Ui.Press(
            id,
            field,
            out var isHovered,
            out var isHeld);
        var mouseX = ui.MousePosition.X - textArea.Position.X + scroll;
        if (isHeld && ui.IsPressed)
        {
            ui.FocusedId = id;
            state.IsWordSelected = ui.IsDoublePressed && !text.AsUtf8().IsEmpty;
            cursor = FindCursorAt(text.AsUtf8(), mouseX);
            anchor = cursor;
        }
        else if (isHeld && ui.IsMouseDown && !state.IsWordSelected)
        {
            cursor = FindCursorAt(text.AsUtf8(), mouseX);
        }

        if (isHeld && ui.IsPressed && state.IsWordSelected)
        {
            var word = FindWordAt(text.AsUtf8(), FindCharacterUnder(text.AsUtf8(), mouseX));
            cursor = word.Cursor;
            anchor = word.Anchor;
        }

        _ = Focus(id, field, out isFocused);
        var isChanged = false;
        var selection = new EditorUiTextSelection
        {
            Cursor = cursor,
            Anchor = anchor
        };
        if (isFocused)
        {
            ui.TextFieldId = id;
            isChanged = EditText(
                ref state,
                id,
                ref text,
                ref selection);
            state.SelectionId = id;
            state.SelectionAnchor = selection.Anchor;
        }
        else
        {
            selection.Anchor = selection.Cursor;
        }

        scroll = ScrollToCursor(text.AsUtf8(), selection.Cursor, scroll, textArea.Size.X);
        DrawTextField(
            field,
            textArea,
            text.AsUtf8(),
            options,
            selection,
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
        ref EditorUiState state,
        uint id,
        int length)
    {
        state.SelectionId = id;
        state.SelectionAnchor = 0;
        Ui.SetWidgetNumbers(id, new Vector2(length, 0));
    }

    private static bool TryPlaceTextField(ReadOnlySpan<byte> label, out UiRectangle field)
    {
        if (GetLayout(ref State).IsInForm)
        {
            return TryPlaceField(label, out field);
        }

        var labelWidth = label.IsEmpty ? 0 : Sizes.LabelGap + Ui.MeasureText(label).X;
        if (!TryPlaceItem(new Vector2(SmallestTextFieldWidth + labelWidth, Sizes.RowHeight), out var item))
        {
            field = default;
            return false;
        }

        var row = FillRow(item);
        field = new UiRectangle
        {
            Position = row.Position,
            Size = new Vector2(row.Size.X - labelWidth, Sizes.RowHeight)
        };
        if (!label.IsEmpty)
        {
            Ui.AddText(row.Position + new Vector2(field.Size.X + Sizes.LabelGap, RowTextTop), label, Ui.Colors.Text);
        }

        return true;
    }

    private static UiRectangle GetTextArea(in UiRectangle field, UiIcon icon)
    {
        var left = TextFieldPaddingX + (icon == UiIcon.None ? 0 : Sizes.Icon + TextFieldIconGap);
        return new UiRectangle
        {
            Position = field.Position + new Vector2(left, 0),
            Size = new Vector2(Math.Max(field.Size.X - left - TextFieldPaddingX, 0), Sizes.RowHeight)
        };
    }

    private static bool EditText(
        ref EditorUiState state,
        uint id,
        ref StringBounded text,
        ref EditorUiTextSelection selection)
    {
        ref var ui = ref Ui.State;
        var isChanged = false;
        ref readonly var keys = ref ui.Keys;
        if (keys.Id == id)
        {
            isChanged |= UseKeys(
                ref text,
                ref selection,
                keys);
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
        ref EditorUiTextSelection selection,
        in UiKeys keys)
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
            keys);
        return isChanged;
    }

    private static bool DeleteSelected(ref StringBounded text, ref EditorUiTextSelection selection)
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
        ref EditorUiTextSelection selection,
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
        ref EditorUiTextSelection selection,
        in UiKeys keys)
    {
        var isHomeOrEnd = keys.IsHomePressed || keys.IsEndPressed;
        if (!isHomeOrEnd && keys.Arrows.X == 0)
        {
            return;
        }

        if (!isHomeOrEnd && !keys.IsShiftDown && !selection.IsEmpty)
        {
            selection.Cursor = keys.Arrows.X < 0 ? selection.Start : selection.End;
            selection.Anchor = selection.Cursor;
            return;
        }

        selection.Cursor = MoveCursor(utf8, selection.Cursor, keys);
        if (!keys.IsShiftDown)
        {
            selection.Anchor = selection.Cursor;
        }
    }

    private static int MoveCursor(
        ReadOnlySpan<byte> utf8,
        int cursor,
        in UiKeys keys)
    {
        if (keys.IsHomePressed)
        {
            return 0;
        }

        if (keys.IsEndPressed)
        {
            return utf8.Length;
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
        in EditorUiTextFieldOptions options,
        in EditorUiTextSelection selection,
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
        var textPosition = textArea.Position + new Vector2(-scroll, RowTextTop);
        if (utf8.IsEmpty)
        {
            Ui.AddText(textPosition, options.Placeholder, Ui.Colors.TextMuted);
        }
        else if (selection.IsEmpty)
        {
            Ui.AddText(textPosition, utf8, Ui.Colors.Text);
        }
        else
        {
            DrawSelectedText(textPosition, utf8, selection);
        }

        if (isFocused && selection.IsEmpty)
        {
            var caret = new UiRectangle
            {
                Position = textPosition + new Vector2(Ui.MeasureText(utf8[..selection.Cursor]).X, 0),
                Size = new Vector2(CaretWidth, UiTextStyles.LabelHeight)
            };
            Ui.AddRectangle(caret, Ui.Colors.Text);
        }

        Ui.PopClip();
    }

    private static void DrawSelectedText(
        Vector2 textPosition,
        ReadOnlySpan<byte> utf8,
        in EditorUiTextSelection selection)
    {
        var startX = Ui.MeasureText(utf8[..selection.Start]).X;
        var endX = Ui.MeasureText(utf8[..selection.End]).X;
        var selected = new UiRectangle
        {
            Position = textPosition + new Vector2(startX, 0),
            Size = new Vector2(endX - startX, UiTextStyles.LabelHeight)
        };
        Ui.AddRectangle(selected, Ui.Colors.ToggleOn);
        Ui.AddText(textPosition, utf8[..selection.Start], Ui.Colors.Text);
        Ui.AddText(selected.Position, utf8[selection.Start..selection.End], Ui.Colors.OnToggle);
        Ui.AddText(textPosition + new Vector2(endX, 0), utf8[selection.End..], Ui.Colors.Text);
    }
}
