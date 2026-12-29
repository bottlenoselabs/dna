// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float OneLineWidth = 0;
    private const float TextLineHeight = UiTextStyles.LabelLineHeight;

    private static bool IsMultiline(in EditorUiTextFieldOptions options)
    {
        return options.RowCount > 1;
    }

    private static float GetTextFieldHeight(in EditorUiTextFieldOptions options)
    {
        return IsMultiline(options) ? (options.RowCount * TextLineHeight) + (Sizes.Space1 * 2) : Sizes.RowHeight;
    }

    private static EditorUiTextLine GetLine(
        ReadOnlySpan<byte> utf8,
        float lineWidth,
        int start,
        int row)
    {
        if (lineWidth == OneLineWidth)
        {
            return new EditorUiTextLine { End = utf8.Length };
        }

        var remaining = utf8[start..];
        var text = TakeNextLine(
            ref remaining,
            UiTextStyle.Label,
            lineWidth);
        var end = start + text.Length;
        var nextStart = utf8.Length - remaining.Length;
        var isInsideAWord = nextStart == end && !remaining.IsEmpty;
        return new EditorUiTextLine
        {
            Row = row,
            Start = start,
            End = end,
            NextStart = nextStart > end || isInsideAWord ? nextStart : 0
        };
    }

    private static EditorUiTextLine GetNextLine(
        ReadOnlySpan<byte> utf8,
        float lineWidth,
        in EditorUiTextLine line)
    {
        return GetLine(
            utf8,
            lineWidth,
            line.NextStart,
            line.Row + 1);
    }

    private static EditorUiTextLine FindLineWithCursor(
        ReadOnlySpan<byte> utf8,
        float lineWidth,
        int cursor)
    {
        var line = GetLine(
            utf8,
            lineWidth,
            0,
            0);
        while (line.HasNext && line.NextStart <= cursor)
        {
            line = GetNextLine(utf8, lineWidth, line);
        }

        return line;
    }

    private static EditorUiTextLine FindLineInRow(
        ReadOnlySpan<byte> utf8,
        float lineWidth,
        int row)
    {
        var line = GetLine(
            utf8,
            lineWidth,
            0,
            0);
        while (line.HasNext && line.Row < row)
        {
            line = GetNextLine(utf8, lineWidth, line);
        }

        return line;
    }

    private static EditorUiTextLine FindLineUnderMouse(
        ReadOnlySpan<byte> utf8,
        float lineWidth,
        in UiRectangle textArea,
        float scroll)
    {
        ref var ui = ref Ui.State;
        var rowCount = (int)(textArea.Size.Y / TextLineHeight);
        var firstRow = (int)(scroll / TextLineHeight);
        var visibleRow = (int)MathF.Floor((ui.MousePosition.Y - textArea.Position.Y) / TextLineHeight);
        var isScrolling = !ui.IsPressed && ui.MouseMovement != Vector2.Zero;
        var rowsOutside = isScrolling ? 1 : 0;
        visibleRow = Math.Clamp(visibleRow, -rowsOutside, rowCount - 1 + rowsOutside);
        return FindLineInRow(utf8, lineWidth, firstRow + visibleRow);
    }

    private static int GetLastCursor(ReadOnlySpan<byte> utf8, in EditorUiTextLine line)
    {
        return line.EndsInsideAWord ? Utf8.FindCharacterStart(utf8, line.End - 1) : line.End;
    }

    private static int FindCursorInLine(
        ReadOnlySpan<byte> utf8,
        in EditorUiTextLine line,
        float x)
    {
        return Math.Min(line.Start + FindCursorAt(utf8[line.Start..line.End], x), GetLastCursor(utf8, line));
    }

    private static int MoveCursorByRows(
        ReadOnlySpan<byte> utf8,
        float lineWidth,
        int cursor,
        int rowCount)
    {
        var line = FindLineWithCursor(utf8, lineWidth, cursor);
        var row = line.Row + rowCount;
        if (row < 0)
        {
            return 0;
        }

        var target = FindLineInRow(utf8, lineWidth, row);
        if (target.Row < row)
        {
            return utf8.Length;
        }

        var x = Ui.MeasureText(utf8[line.Start..cursor]).X;
        return FindCursorInLine(utf8, target, x);
    }

    private static float ScrollToRow(
        ReadOnlySpan<byte> utf8,
        float lineWidth,
        int cursor,
        float scroll,
        float height)
    {
        var top = FindLineWithCursor(utf8, lineWidth, cursor).Row * TextLineHeight;
        var bottom = top + TextLineHeight;
        var textHeight = (FindLineInRow(utf8, lineWidth, int.MaxValue).Row + 1) * TextLineHeight;
        if (top < scroll)
        {
            scroll = top;
        }
        else if (bottom > scroll + height)
        {
            scroll = bottom - height;
        }

        return Math.Clamp(scroll, 0, Math.Max(0, textHeight - height));
    }
}
