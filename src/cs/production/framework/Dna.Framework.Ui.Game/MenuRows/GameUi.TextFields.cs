// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float TextFieldWidth = 520;
    private const float TextFieldPaddingX = 16;
    private const float CaretWidth = 2;
    private const float CaretHeight = 28;

    public static bool MenuTextField(StringSpan label, ref StringInline text)
    {
        return MenuTextField(label, ref text, default);
    }

    public static bool MenuTextField(
        StringSpan label,
        ref StringInline text,
        in GameUiMenuRowOptions options)
    {
        if (!TryAddRow(
            label,
            options,
            GameUiMenuRowKind.Button,
            out var row,
            out var id,
            out var isFocused,
            out _))
        {
            return false;
        }

        ref var state = ref Ui.State;
        var isTyping = isFocused && !IsUnderDialog(ref state);
        var isEntered = false;
        if (isTyping)
        {
            state.TextFieldId = id;
            var keys = state.Keys.Id == id ? state.Keys : default;
            isEntered = keys.IsEnterPressed;
            RemoveLast(ref text, keys.BackspaceCount);
            AppendFitting(ref text, state.Typed.AsUtf8());
        }

        var box = new UiRectangle
        {
            Position = new Vector2(row.Position.X + row.Size.X - RowValueRight - TextFieldWidth, row.Position.Y + ((RowHeight - SegmentHeight) / 2)),
            Size = new Vector2(TextFieldWidth, SegmentHeight)
        };
        var boxOptions = new UiRectangleOptions { Corners = UiCorners.CreateRound(Radius) };
        Ui.AddRectangle(box, Ui.Colors.BackgroundViewport, boxOptions);
        var textLeft = box.Position.X + TextFieldPaddingX;
        AddLine(
            new Vector2(textLeft, GetLineTop(row)),
            text,
            UiTextStyle.GameValue,
            GetValueColor(isFocused, options.IsDisabled));
        if (isTyping)
        {
            var caret = new UiRectangle
            {
                Position = new Vector2(textLeft + Ui.MeasureText(text, UiTextStyle.GameValue).X, row.Position.Y + ((RowHeight - CaretHeight) / 2)),
                Size = new Vector2(CaretWidth, CaretHeight)
            };
            Ui.AddRectangle(caret, Ui.Colors.Text);
        }

        if (isEntered)
        {
            TakeInput(ref state);
        }

        return isEntered;
    }

    private static void RemoveLast(ref StringInline text, int characterCount)
    {
        for (var i = 0; i < characterCount && !text.IsEmpty; i++)
        {
            var utf8 = text.AsUtf8();
            text = new StringInline(utf8[..Utf8.FindCharacterStart(utf8, utf8.Length - 1)]);
        }
    }

    private static void AppendFitting(ref StringInline text, ReadOnlySpan<byte> typed)
    {
        var free = text.Capacity - text.Length;
        var fitting = Utf8.FindCharacterStart(typed, Math.Min(typed.Length, free));
        _ = text.Append(typed[..fitting]);
    }
}
