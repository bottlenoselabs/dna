// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float SmallestTextFieldWidth = 120;
    private const float TextFieldPaddingX = UiSizes.Space2;
    private const float TextFieldIconGap = UiSizes.Space1;
    private const float CaretWidth = 1;
    private const float IconTop = (UiSizes.RowHeight - UiSizes.Icon) / 2;
    private const int MaximumBytesPerCharacter = 4;

    public static bool TextField(ReadOnlySpan<byte> label, ref StringFixed text)
    {
        return TextField(
            label,
            ref text,
            default);
    }

    public static bool TextField(
        ReadOnlySpan<byte> label,
        ref StringFixed text,
        in UiTextFieldOptions options)
    {
        ref var state = ref State;
        if (!text.IsAlive)
        {
            Checks.Fail("Ui.TextField was given a StringFixed that isn't alive."u8);
            return false;
        }

        if (!TryPlaceTextField(GetLabel(label), out var field))
        {
            return false;
        }

        return EditTextBox(
            GetId(label),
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
        ref StringFixed text,
        in UiTextFieldOptions options,
        out bool isFocused)
    {
        ref var state = ref State;
        var isKept = state.WidgetStates.TryGetValue(id, out var kept);
        var cursor = StringUtf8.FindCharacterStart(text.AsUtf8(), (int)kept.X);
        var anchor = state.SelectionId == id ? StringUtf8.FindCharacterStart(text.AsUtf8(), state.SelectionAnchor) : cursor;
        var scroll = kept.Y;
        _ = Press(
            id,
            field,
            out var isHovered,
            out var isHeld);
        var mouseX = state.MousePosition.X - textArea.Position.X + scroll;
        if (isHeld && state.IsPressed)
        {
            state.FocusedId = id;
            state.IsWordSelected = state.IsDoublePressed && !text.AsUtf8().IsEmpty;
            cursor = FindCursorAt(text.AsUtf8(), mouseX);
            anchor = cursor;
        }
        else if (isHeld && state.IsMouseDown && !state.IsWordSelected)
        {
            cursor = FindCursorAt(text.AsUtf8(), mouseX);
        }

        if (isHeld && state.IsPressed && state.IsWordSelected)
        {
            var word = FindWordAt(text.AsUtf8(), FindCharacterUnder(text.AsUtf8(), mouseX));
            cursor = word.Cursor;
            anchor = word.Anchor;
        }

        _ = Focus(id, field, out isFocused);
        var isChanged = false;
        var selection = new UiTextSelection
        {
            Cursor = cursor,
            Anchor = anchor
        };
        if (isFocused)
        {
            state.TextFieldId = id;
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
            SetWidgetNumbers(id, new Vector2(selection.Cursor, scroll));
        }

        return isChanged;
    }

    private static void SelectAllText(
        ref UiState state,
        uint id,
        int length)
    {
        state.SelectionId = id;
        state.SelectionAnchor = 0;
        SetWidgetNumbers(id, new Vector2(length, 0));
    }

    private static bool IsTyping(ref UiState state)
    {
        return state.TextFieldId != 0 && state.FocusedId == state.TextFieldId;
    }

    private static bool Type(ref UiState state, int character)
    {
        if (!IsTyping(ref state))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[MaximumBytesPerCharacter];
        var length = StringUtf8.Write(character, bytes, out _);
        if (length <= state.TypedSoon.Capacity - state.TypedSoon.AsUtf8().Length)
        {
            _ = state.TypedSoon.Append(bytes[..length]);
        }

        return true;
    }

    private static bool CommandText(ref UiState state, InputTextCommand command)
    {
        if (!IsTyping(ref state))
        {
            return false;
        }

        ref var keys = ref GetKeysOfFocused(ref state);
        keys.IsSelectAllPressed |= command == InputTextCommand.SelectAll;
        keys.IsCopyPressed |= command == InputTextCommand.Copy;
        keys.IsCutPressed |= command == InputTextCommand.Cut;
        return true;
    }

    private static void BeginTyping(ref UiState state)
    {
        Input.IsTextWanted = IsTyping(ref state);
        state.TextFieldId = 0;
        state.CommandFieldId = 0;
        state.NumberTextId = state.IsNumberTextShown ? state.NumberTextId : 0;
        state.IsNumberTextShown = false;
        state.Typed.Clear();
        _ = state.Typed.Append(state.TypedSoon.AsUtf8());
        state.TypedSoon.Clear();
    }

    private static bool TryPlaceTextField(ReadOnlySpan<byte> label, out UiRectangle field)
    {
        if (GetLayout(ref State).IsInForm)
        {
            return TryPlaceField(label, out field);
        }

        var labelWidth = label.IsEmpty ? 0 : UiSizes.LabelGap + MeasureText(label).X;
        if (!TryPlaceItem(new Vector2(SmallestTextFieldWidth + labelWidth, UiSizes.RowHeight), out var item))
        {
            field = default;
            return false;
        }

        var row = FillRow(item);
        field = new UiRectangle
        {
            Position = row.Position,
            Size = new Vector2(row.Size.X - labelWidth, UiSizes.RowHeight)
        };
        if (!label.IsEmpty)
        {
            AddText(row.Position + new Vector2(field.Size.X + UiSizes.LabelGap, RowTextTop), label, UiColors.Text);
        }

        return true;
    }

    private static UiRectangle GetTextArea(in UiRectangle field, UiIcon icon)
    {
        var left = TextFieldPaddingX + (icon == UiIcon.None ? 0 : UiSizes.Icon + TextFieldIconGap);
        return new UiRectangle
        {
            Position = field.Position + new Vector2(left, 0),
            Size = new Vector2(Math.Max(field.Size.X - left - TextFieldPaddingX, 0), UiSizes.RowHeight)
        };
    }

    private static bool EditText(
        ref UiState state,
        uint id,
        ref StringFixed text,
        ref UiTextSelection selection)
    {
        var isChanged = false;
        ref readonly var keys = ref state.Keys;
        if (keys.Id == id)
        {
            isChanged |= UseKeys(
                ref text,
                ref selection,
                keys);
        }

        var typed = state.Typed.AsUtf8();
        if (typed.IsEmpty)
        {
            return isChanged;
        }

        isChanged |= DeleteSelected(ref text, ref selection);
        var free = text.Capacity - text.AsUtf8().Length;
        var fitting = StringUtf8.FindCharacterStart(typed, Math.Min(typed.Length, free));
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
        ref StringFixed text,
        ref UiTextSelection selection,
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

    private static bool DeleteSelected(ref StringFixed text, ref UiTextSelection selection)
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
        ref StringFixed text,
        ref UiTextSelection selection,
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
        ref UiTextSelection selection,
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
            var right = MeasureText(utf8[..next]).X;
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
        var caretLeft = MeasureText(utf8[..cursor]).X;
        var textWidth = MeasureText(utf8).X;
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
        in UiTextFieldOptions options,
        in UiTextSelection selection,
        float scroll,
        bool isFocused,
        bool isHovered)
    {
        AddBorderedRectangle(
            field,
            UiSizes.RadiusMedium,
            UiColors.BackgroundViewport,
            isHovered ? UiColors.TextMuted : UiColors.BorderStrong);
        if (isFocused)
        {
            AddFocusOutline(field, UiSizes.RadiusMedium, ControlFocusOffset);
        }

        if (options.Icon != UiIcon.None)
        {
            var icon = new UiRectangle
            {
                Position = field.Position + new Vector2(TextFieldPaddingX, IconTop),
                Size = new Vector2(UiSizes.Icon)
            };
            AddIcon(icon, options.Icon, UiColors.TextMuted);
        }

        PushClip(textArea);
        var textPosition = textArea.Position + new Vector2(-scroll, RowTextTop);
        if (utf8.IsEmpty)
        {
            AddText(textPosition, options.Placeholder, UiColors.TextMuted);
        }
        else if (selection.IsEmpty)
        {
            AddText(textPosition, utf8, UiColors.Text);
        }
        else
        {
            DrawSelectedText(textPosition, utf8, selection);
        }

        if (isFocused && selection.IsEmpty)
        {
            var caret = new UiRectangle
            {
                Position = textPosition + new Vector2(MeasureText(utf8[..selection.Cursor]).X, 0),
                Size = new Vector2(CaretWidth, UiTextStyles.LabelHeight)
            };
            AddRectangle(caret, UiColors.Text);
        }

        PopClip();
    }

    private static void DrawSelectedText(
        Vector2 textPosition,
        ReadOnlySpan<byte> utf8,
        in UiTextSelection selection)
    {
        var startX = MeasureText(utf8[..selection.Start]).X;
        var endX = MeasureText(utf8[..selection.End]).X;
        var selected = new UiRectangle
        {
            Position = textPosition + new Vector2(startX, 0),
            Size = new Vector2(endX - startX, UiTextStyles.LabelHeight)
        };
        AddRectangle(selected, UiColors.ToggleOn);
        AddText(textPosition, utf8[..selection.Start], UiColors.Text);
        AddText(selected.Position, utf8[selection.Start..selection.End], UiColors.OnToggle);
        AddText(textPosition + new Vector2(endX, 0), utf8[selection.End..], UiColors.Text);
    }
}
