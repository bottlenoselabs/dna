// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    internal const int MaximumTableColumnCount = 16;

    private const int TableLabelsCapacity = 256;
    private const int FewestColumnsWithShadedRows = 3;

    private static float TableCellPaddingX => Sizes.Space2;

    private static float TableBorders => Sizes.BorderWidth * 2;

    private static float TableArrowRoom => Sizes.Icon + Sizes.Space1;

    private static float TableDetailPadding => Sizes.Space2;

    public static void BeginTable()
    {
        ref var state = ref State;
        if (state.WindowIndex < 0)
        {
            Checks.Fail("EditorUi.BeginTable goes between an EditorUi.BeginWindow that returned true and EditorUi.EndWindow."u8);
            return;
        }

        if (IsInPopup(ref state))
        {
            Checks.Fail("EditorUi.BeginTable was called before EditorUi.EndDropdown: a table can't be inside a dropdown's list."u8);
            return;
        }

        ref var layout = ref state.WindowLayout;
        if (layout.IsInForm)
        {
            Checks.Fail("EditorUi.BeginTable was called before EditorUi.EndForm: a table can't be inside a form."u8);
            return;
        }

        ref var table = ref state.Table;
        if (table.IsOpen)
        {
            Checks.Fail("EditorUi.BeginTable was called again before EditorUi.EndTable: a table can't be inside a table."u8);
            return;
        }

        if (layout.IsSameLine)
        {
            Checks.Fail("EditorUi.SameLine was called before EditorUi.BeginTable: a table starts a row of its own."u8);
            layout.IsSameLine = false;
        }

        table = default;
        table.IsOpen = true;
        table.TopLeft = layout.Cursor;
        state.TableColumns.Clear();
        state.TableLabels.Clear();
        layout.LastItem = default;
    }

    public static void TableColumn(ReadOnlySpan<byte> label)
    {
        AddTableColumn(label, 0, false);
    }

    public static void TableColumn(ReadOnlySpan<byte> label, float width)
    {
        AddTableColumn(label, width, false);
    }

    public static void TableColumnNumber(ReadOnlySpan<byte> label, float width)
    {
        AddTableColumn(label, width, true);
    }

    public static void TableRow()
    {
        _ = TryAddTableRow();
    }

    public static void TableRow(ReadOnlySpan<byte> label, ref bool isOpen)
    {
        if (!TryAddTableRow())
        {
            return;
        }

        ref var state = ref State;
        ref var ui = ref Ui.State;
        ref var table = ref state.Table;
        var row = GetTableLine(table);
        var id = Ui.GetId(label);
        var isClicked = Ui.Press(
            id,
            row,
            out _,
            out _);
        isClicked |= Focus(id, row, out var isFocused);
        var isOpenedOrClosedWithArrows = ui.Keys.Id == id && (isOpen ? ui.Keys.Arrows.X < 0 : ui.Keys.Arrows.X > 0);
        if (isClicked || isOpenedOrClosedWithArrows)
        {
            isOpen = !isOpen;
        }

        table.RowId = id;
        table.CanRowOpen = true;
        table.IsRowOpen = isOpen;
        if (isFocused)
        {
            AddFocusOutline(row, Sizes.RadiusSmall, RowFocusOffset);
        }
    }

    public static void BeginTableDetail()
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        if (!table.IsOpen || !table.IsRowOpen || table.IsInDetail || table.CellCount != state.TableColumns.Count)
        {
            Checks.Fail("EditorUi.BeginTableDetail goes once after the cells of an EditorUi.TableRow that is open."u8);
            return;
        }

        ref var layout = ref state.WindowLayout;
        table.IsInDetail = true;
        table.DetailOuterIndent = layout.Indent;
        table.DetailOuterWidth = layout.ContentWidth;
        var left = table.TopLeft.X + Sizes.BorderWidth + TableDetailPadding + TableArrowRoom;
        var right = table.TopLeft.X + table.Width - Sizes.BorderWidth - TableDetailPadding;
        layout.Indent = left - layout.ContentTopLeft.X;
        layout.ContentWidth = right - layout.ContentTopLeft.X;
        layout.Cursor = new Vector2(left, table.TopLeft.Y + table.Height + Sizes.Space1);
        layout.LastItem = default;
        Ui.PushHash(table.RowId);
    }

    public static void EndTableDetail()
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        if (!table.IsInDetail)
        {
            Checks.Fail("EditorUi.EndTableDetail was called without an EditorUi.BeginTableDetail."u8);
            return;
        }

        ref var layout = ref state.WindowLayout;
        Ui.PopId();
        table.IsInDetail = false;
        table.IsRowOpen = false;
        table.Height = layout.Cursor.Y - layout.ItemSpacingY + TableDetailPadding - table.TopLeft.Y;
        layout.Indent = table.DetailOuterIndent;
        layout.ContentWidth = table.DetailOuterWidth;
        layout.Cursor = table.TopLeft;
        layout.IsSameLine = false;
        layout.IsRowFull = false;
        layout.LastItem = default;
    }

    public static void TableCell(ReadOnlySpan<byte> text)
    {
        TableCell(text, UiIcon.None);
    }

    public static void TableCell(ReadOnlySpan<byte> text, UiIcon icon)
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        if (!table.IsOpen || table.IsInDetail || table.RowCount == 0)
        {
            Checks.Fail("EditorUi.TableCell goes after an EditorUi.TableRow, between EditorUi.BeginTable and EditorUi.EndTable."u8);
            return;
        }

        if (table.CellCount >= state.TableColumns.Count)
        {
            Checks.Fail("EditorUi.TableCell was called more times in a row than its table has columns, {0}: start the next row with EditorUi.TableRow."u8, state.TableColumns.Count);
            return;
        }

        var arrowWidth = table.CanRowOpen && table.CellCount == 0 ? TableArrowRoom : 0;
        ref readonly var column = ref state.TableColumns[table.CellCount];
        table.CellCount++;
        var isWidthNeeded = column.IsShared && state.Windows[state.WindowIndex].IsFitted;
        if (!table.IsRowInSight && !isWidthNeeded)
        {
            return;
        }

        var style = column.IsNumber ? UiTextStyle.Value : UiTextStyle.Label;
        var textWidth = Ui.MeasureText(text, style).X;
        var iconWidth = arrowWidth + (icon == UiIcon.None ? 0 : Sizes.Icon + Sizes.Space1);
        if (column.IsShared)
        {
            table.WidestTextOfSharedColumns = Math.Max(table.WidestTextOfSharedColumns, iconWidth + textWidth);
        }

        if (!table.IsRowInSight)
        {
            return;
        }

        var row = GetTableLine(table);
        var cell = new UiRectangle
        {
            Position = row.Position + new Vector2(column.Left, 0),
            Size = new Vector2(column.Width, Sizes.RowHeight)
        };
        var iconRectangle = new UiRectangle
        {
            Position = cell.Position + new Vector2(TableCellPaddingX + arrowWidth, (Sizes.RowHeight - Sizes.Icon) / 2),
            Size = new Vector2(Sizes.Icon)
        };
        if (arrowWidth > 0)
        {
            var arrowBox = iconRectangle with { Position = iconRectangle.Position - new Vector2(arrowWidth, 0) };
            Ui.AddCenteredIcon(
                arrowBox,
                table.IsRowOpen ? UiIcon.ChevronDown : UiIcon.ChevronRight,
                Sizes.Chevron,
                Ui.Colors.TextMuted);
        }

        Ui.AddIcon(iconRectangle, icon, GetTableIconColor(icon));
        var room = column.Width - (TableCellPaddingX * 2) - iconWidth;
        var leftOfText = cell.Position + new Vector2(TableCellPaddingX + iconWidth, RowTextTop);
        if (textWidth <= room)
        {
            var spaceBeforeNumber = column.IsNumber ? room - textWidth : 0;
            Ui.AddText(
                leftOfText + new Vector2(spaceBeforeNumber, 0),
                text,
                style,
                Ui.Colors.Text);
            return;
        }

        var startLength = Ui.CountBytesThatFit(
            text,
            style,
            room - Ui.MeasureText(Ellipsis, style).X,
            out var startWidth);
        Ui.AddText(
            leftOfText,
            text[..startLength],
            style,
            Ui.Colors.Text);
        Ui.AddText(
            leftOfText + new Vector2(startWidth, 0),
            Ellipsis,
            style,
            Ui.Colors.Text);
        ShowTooltip(
            Ui.GetId(text),
            cell,
            text,
            Ui.IsHovered(cell),
            false);
    }

    public static void TableCell(ReadOnlySpan<byte> template, in StringFormatValue value0)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0);
        TableCell(state.Text.AsUtf8());
    }

    public static void EndTable()
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        if (!table.IsOpen)
        {
            Checks.Fail("EditorUi.EndTable was called without an EditorUi.BeginTable."u8);
            return;
        }

        if (table.IsInDetail)
        {
            Checks.Fail("EditorUi.BeginTableDetail needs an EditorUi.EndTableDetail before EditorUi.EndTable."u8);
            EndTableDetail();
        }

        table.IsOpen = false;
        if (!TryEndTableHeaderOrRow())
        {
            return;
        }

        var sharedColumnWidth = table.WidestTextOfSharedColumns + (TableCellPaddingX * 2);
        var widthThatFitsEveryText = TableBorders + table.WidthOfColumnsWithOne + (table.SharedColumnCount * sharedColumnWidth);
        var height = table.Height + Sizes.BorderWidth;
        _ = TryPlaceItem(new Vector2(widthThatFitsEveryText, height), out _);
        var frame = new UiRectangle
        {
            Position = table.TopLeft,
            Size = new Vector2(table.Width, height)
        };
        AddBorderedRectangle(
            frame,
            Sizes.RadiusSmall,
            default,
            Ui.Colors.Divider);
        ref var layout = ref state.WindowLayout;
        layout.IsRowFull = true;
        layout.LastItem = default;
    }

    private static bool TryAddTableRow()
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        if (!table.IsOpen || table.IsInDetail)
        {
            Checks.Fail("EditorUi.TableRow goes between EditorUi.BeginTable and EditorUi.EndTable, and after a detail's EditorUi.EndTableDetail."u8);
            return false;
        }

        if (!TryEndTableHeaderOrRow())
        {
            return false;
        }

        table.RowTop = table.Height;
        table.Height += Sizes.RowHeight;
        table.CanRowOpen = false;
        table.IsRowOpen = false;
        var row = GetTableLine(table);
        table.IsRowInSight = IsInSight(row);
        var isShaded = state.TableColumns.Count >= FewestColumnsWithShadedRows && table.RowCount % 2 == 1;
        if (Ui.IsHovered(row))
        {
            Ui.AddRectangle(row, Ui.Colors.Divider);
        }
        else if (isShaded)
        {
            Ui.AddRectangle(row, Ui.Colors.BackgroundRaised);
        }

        table.RowCount++;
        table.CellCount = 0;
        return true;
    }

    private static bool IsInSight(in UiRectangle row)
    {
        return Ui.IsInClip(row);
    }

    private static Vector4 GetTableIconColor(UiIcon icon)
    {
        return icon switch
        {
            UiIcon.Error => Ui.Colors.Error,
            UiIcon.Warning => Ui.Colors.Warning,
            UiIcon.Success => Ui.Colors.Success,
            _ => Ui.Colors.TextMuted
        };
    }

    private static void AddTableColumn(
        ReadOnlySpan<byte> label,
        float width,
        bool isNumber)
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        if (!table.IsOpen || table.HasHeader)
        {
            Checks.Fail("A table's columns go between EditorUi.BeginTable and its first EditorUi.TableRow."u8);
            return;
        }

        if (state.TableColumns.Count >= MaximumTableColumnCount || state.TableLabels.Length + label.Length > TableLabelsCapacity)
        {
            Checks.Fail("A table can have {0} columns, with labels of {1} bytes together."u8, MaximumTableColumnCount, TableLabelsCapacity);
            return;
        }

        var labelWidth = Ui.MeasureText(label, UiTextStyle.PanelTitle).X;
        var isShared = width <= 0;
        var column = new EditorUiTableColumn
        {
            Width = isShared ? 0 : Math.Max(width, labelWidth + (TableCellPaddingX * 2)),
            LabelWidth = labelWidth,
            LabelStart = state.TableLabels.Length,
            LabelLength = label.Length,
            IsNumber = isNumber,
            IsShared = isShared
        };
        _ = state.TableLabels.Append(label);
        _ = state.TableColumns.Add(column);
        if (isShared)
        {
            table.SharedColumnCount++;
            table.WidestTextOfSharedColumns = Math.Max(table.WidestTextOfSharedColumns, labelWidth);
        }
        else
        {
            table.WidthOfColumnsWithOne += column.Width;
        }
    }

    private static bool TryEndTableHeaderOrRow()
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        var columnCount = state.TableColumns.Count;
        if (columnCount == 0)
        {
            Checks.Fail("A table needs a column: call EditorUi.TableColumn after EditorUi.BeginTable."u8);
            return false;
        }

        if (!table.HasHeader)
        {
            PlaceTableColumns();
            ShowTableHeader();
            return true;
        }

        if (table.CellCount != columnCount)
        {
            Checks.Fail("A table's row has {0} cells, and its table has {1} columns: call EditorUi.TableCell once for each column."u8, table.CellCount, columnCount);
        }

        return true;
    }

    private static void PlaceTableColumns()
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        ref var layout = ref state.WindowLayout;
        var hasSharedColumns = table.SharedColumnCount > 0;
        var narrowestSharedColumn = table.WidestTextOfSharedColumns + (TableCellPaddingX * 2);
        var narrowest = TableBorders + table.WidthOfColumnsWithOne + (table.SharedColumnCount * narrowestSharedColumn);
        var roomInTheWindow = layout.ContentTopLeft.X + layout.ContentWidth - table.TopLeft.X;
        table.Width = hasSharedColumns ? Math.Max(roomInTheWindow, narrowest) : narrowest;
        var sharedRoom = table.Width - TableBorders - table.WidthOfColumnsWithOne;
        var sharedWidth = hasSharedColumns ? MathF.Floor(sharedRoom / table.SharedColumnCount) : 0;
        var firstSharedWidth = sharedRoom - (sharedWidth * (table.SharedColumnCount - 1));
        var left = 0f;
        var isFirstShared = true;
        foreach (ref var column in state.TableColumns.AsSpan())
        {
            if (column.IsShared)
            {
                column.Width = isFirstShared ? firstSharedWidth : sharedWidth;
                isFirstShared = false;
            }

            column.Left = left;
            left += column.Width;
        }
    }

    private static void ShowTableHeader()
    {
        ref var state = ref State;
        ref var table = ref state.Table;
        table.RowTop = Sizes.BorderWidth;
        table.Height = Sizes.BorderWidth + Sizes.RowHeight;
        var header = GetTableLine(table);
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRoundTop(Sizes.RadiusSmall - Sizes.BorderWidth)
        };
        Ui.AddRectangle(header, Ui.Colors.BackgroundRaised, options);
        var line = new UiRectangle
        {
            Position = header.Position + new Vector2(0, Sizes.RowHeight - Sizes.BorderWidth),
            Size = new Vector2(header.Size.X, Sizes.BorderWidth)
        };
        Ui.AddRectangle(line, Ui.Colors.BorderStrong);
        var labels = state.TableLabels.AsUtf8();
        foreach (ref readonly var column in state.TableColumns.AsSpan())
        {
            var room = column.Width - (TableCellPaddingX * 2);
            var spaceBeforeLabel = column.IsNumber ? room - column.LabelWidth : 0;
            Ui.AddText(
                header.Position + new Vector2(column.Left + TableCellPaddingX + spaceBeforeLabel, RowTextTop),
                labels.Slice(column.LabelStart, column.LabelLength),
                UiTextStyle.PanelTitle,
                Ui.Colors.TextMuted);
        }

        table.HasHeader = true;
    }

    private static UiRectangle GetTableLine(in EditorUiTable table)
    {
        return new UiRectangle
        {
            Position = table.TopLeft + new Vector2(Sizes.BorderWidth, table.RowTop),
            Size = new Vector2(table.Width - TableBorders, Sizes.RowHeight)
        };
    }
}
