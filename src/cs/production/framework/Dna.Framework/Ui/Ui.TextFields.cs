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

        var id = GetId(label);
        var isKept = state.WidgetStates.TryGetValue(id, out var kept);
        var textArea = GetTextArea(field, options.Icon);
        var cursor = FindCharacterStart(text.AsUtf8(), (int)kept.X);
        var scroll = kept.Y;
        if (Press(
            id,
            field,
            out var isHovered,
            out _))
        {
            state.FocusedId = id;
            cursor = FindCursorAt(text.AsUtf8(), state.MousePosition.X - textArea.Position.X + scroll);
        }

        _ = Focus(id, field, out var isFocused);
        var isChanged = false;
        if (isFocused)
        {
            state.TextFieldId = id;
            isChanged = EditText(
                ref state,
                id,
                ref text,
                ref cursor);
        }

        scroll = ScrollToCursor(text.AsUtf8(), cursor, scroll, textArea.Size.X);
        DrawTextField(
            field,
            textArea,
            text.AsUtf8(),
            options,
            cursor,
            scroll,
            isFocused,
            isHovered);
        if (isKept || isFocused)
        {
            SetWidgetNumbers(id, new Vector2(cursor, scroll));
        }

        return isChanged;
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

    private static void BeginTyping(ref UiState state)
    {
        Input.IsTextWanted = IsTyping(ref state);
        state.TextFieldId = 0;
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

        var labelWidth = label.IsEmpty ? 0 : LabelSpacing + MeasureText(label).X;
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
            AddText(row.Position + new Vector2(field.Size.X + LabelSpacing, RowTextTop), label, UiColors.Text);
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
        ref int cursor)
    {
        var isChanged = false;
        ref readonly var keys = ref state.Keys;
        if (keys.Id == id)
        {
            isChanged |= DeleteCharacters(ref text, ref cursor, keys.BackspaceCount, keys.DeleteCount);
            cursor = MoveCursor(text.AsUtf8(), cursor, keys);
        }

        var typed = state.Typed.AsUtf8();
        var free = text.Capacity - text.AsUtf8().Length;
        var fitting = FindCharacterStart(typed, Math.Min(typed.Length, free));
        if (fitting > 0)
        {
            _ = text.Insert(cursor, typed[..fitting]);
            cursor += fitting;
            isChanged = true;
        }

        return isChanged;
    }

    private static bool DeleteCharacters(
        ref StringFixed text,
        ref int cursor,
        int backspaceCount,
        int deleteCount)
    {
        var isChanged = false;
        for (var i = 0; i < backspaceCount && cursor > 0; i++)
        {
            var start = FindCharacterStart(text.AsUtf8(), cursor - 1);
            text.Remove(start, cursor - start);
            cursor = start;
            isChanged = true;
        }

        for (var i = 0; i < deleteCount && cursor < text.AsUtf8().Length; i++)
        {
            var end = FindNextCharacter(text.AsUtf8(), cursor);
            text.Remove(cursor, end - cursor);
            isChanged = true;
        }

        return isChanged;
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
            cursor = FindNextCharacter(utf8, cursor);
        }

        for (var i = 0; i < -keys.Arrows.X && cursor > 0; i++)
        {
            cursor = FindCharacterStart(utf8, cursor - 1);
        }

        return cursor;
    }

    private static int FindCharacterStart(ReadOnlySpan<byte> utf8, int index)
    {
        var start = Math.Clamp(index, 0, utf8.Length);
        while (start > 0 && start < utf8.Length && IsContinuationByte(utf8[start]))
        {
            start--;
        }

        return start;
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
        int cursor,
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
        else
        {
            AddText(textPosition, utf8, UiColors.Text);
        }

        if (isFocused)
        {
            var caret = new UiRectangle
            {
                Position = textPosition + new Vector2(MeasureText(utf8[..cursor]).X, 0),
                Size = new Vector2(CaretWidth, UiTextStyles.LabelHeight)
            };
            AddRectangle(caret, UiColors.Text);
        }

        PopClip();
    }
}
