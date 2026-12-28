// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private static float TreeRowArrowLeft => Sizes.Space1;

    private static float TreeRowArrowSize => Sizes.Chevron;

    private static float TreeRowArrowRoom => Sizes.Icon;

    private static float TreeRowArrowTop => (Sizes.RowHeight - TreeRowArrowSize) / 2;

    private static float TreeRowTextLeft => TreeRowArrowLeft + TreeRowArrowRoom + Sizes.Space1;

    private static float TreeRowPaddingRight => Sizes.Space2;

    private static float TreeRowTrailingSpacing => Sizes.Space2;

    public static bool BeginTreeRow(ReadOnlySpan<byte> label)
    {
        return BeginTreeRow(label, default);
    }

    public static bool BeginTreeRow(ReadOnlySpan<byte> label, in EditorUiTreeRowOptions options)
    {
        if (!TryPlaceTreeRow(label, options, out var row))
        {
            return false;
        }

        ref var state = ref State;
        ref var ui = ref Ui.State;
        var id = Ui.GetId(label);
        var isClicked = Ui.Press(
            id,
            row,
            out var isHovered,
            out _);
        isClicked |= Focus(id, row, out var isFocused);
        var isOpen = IsOpen(id);
        var isOpenedOrClosedWithArrows = ui.Keys.Id == id && (isOpen ? ui.Keys.Arrows.X < 0 : ui.Keys.Arrows.X > 0);
        if (isClicked || isOpenedOrClosedWithArrows)
        {
            SetOpen(id, !isOpen);
            isOpen = IsOpen(id);
        }

        ShowTreeRow(
            row,
            Ui.GetLabel(label),
            options,
            isHovered,
            isFocused);
        AddTreeRowArrow(row, isOpen ? UiIcon.ChevronDown : UiIcon.ChevronRight, options);
        if (!isOpen)
        {
            return false;
        }

        ref var layout = ref GetLayout(ref state);
        Ui.PushHash(id);
        var treeIndent = GetTreeIndent(layout);
        layout.TreeDepth++;
        layout.Indent += GetTreeIndent(layout) - treeIndent;
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y);
        return true;
    }

    public static void EndTreeRow()
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        if (layout.TreeDepth == 0)
        {
            Checks.Fail("EditorUi.EndTreeRow was called without an EditorUi.BeginTreeRow that returned true."u8);
            return;
        }

        Ui.PopId();
        var treeIndent = GetTreeIndent(layout);
        layout.TreeDepth--;
        layout.Indent -= treeIndent - GetTreeIndent(layout);
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y);
    }

    public static bool TreeRow(ReadOnlySpan<byte> label)
    {
        return TreeRow(label, default);
    }

    public static bool TreeRow(ReadOnlySpan<byte> label, in EditorUiTreeRowOptions options)
    {
        if (!TryPlaceTreeRow(label, options, out var row))
        {
            return false;
        }

        var id = Ui.GetId(label);
        var isClicked = Ui.Press(
            id,
            row,
            out var isHovered,
            out _);
        isClicked |= Focus(id, row, out var isFocused);
        ShowTreeRow(
            row,
            Ui.GetLabel(label),
            options,
            isHovered,
            isFocused);
        return isClicked;
    }

    private static bool TryPlaceTreeRow(
        ReadOnlySpan<byte> label,
        in EditorUiTreeRowOptions options,
        out UiRectangle row)
    {
        ref var layout = ref GetLayout(ref State);
        var depthIndent = GetTreeRowIndent(layout);
        var rowIndent = layout.Indent - GetTreeIndent(layout);
        if (!layout.IsSameLine)
        {
            layout.Cursor = new Vector2(layout.ContentTopLeft.X + rowIndent, layout.Cursor.Y);
        }

        var trailingWidth = options.Trailing.IsEmpty ? 0 : TreeRowTrailingSpacing + Ui.MeasureText(options.Trailing, UiTextStyle.Value).X;
        var textRight = depthIndent + TreeRowTextLeft + Ui.MeasureText(Ui.GetLabel(label)).X + trailingWidth + TreeRowPaddingRight;
        var width = Math.Max(layout.ContentWidth - rowIndent, textRight);
        return TryPlaceItem(new Vector2(width, Sizes.RowHeight), out row);
    }

    private static void ShowTreeRow(
        in UiRectangle row,
        ReadOnlySpan<byte> text,
        in EditorUiTreeRowOptions options,
        bool isHovered,
        bool isFocused)
    {
        var depthIndent = GetTreeRowIndent(GetLayout(ref State));
        if (options.IsSelected)
        {
            AddRoundRectangle(row, Sizes.RadiusSmall, Ui.Colors.ToggleOn);
        }
        else if (isHovered)
        {
            AddRoundRectangle(row, Sizes.RadiusSmall, Ui.Colors.BackgroundRaised);
        }

        var textColor = options.IsSelected ? Ui.Colors.OnToggle : Ui.Colors.Text;
        Ui.AddText(row.Position + new Vector2(depthIndent + TreeRowTextLeft, RowTextTop), text, textColor);
        if (!options.Trailing.IsEmpty)
        {
            var trailingSize = Ui.MeasureText(options.Trailing, UiTextStyle.Value);
            var trailingTop = (Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
            var trailingLeft = row.Size.X - TreeRowPaddingRight - trailingSize.X;
            Ui.AddText(
                row.Position + new Vector2(trailingLeft, trailingTop),
                options.Trailing,
                UiTextStyle.Value,
                options.IsSelected ? Ui.Colors.OnToggle : Ui.Colors.TextMuted);
        }

        if (isFocused)
        {
            AddFocusOutline(row, Sizes.RadiusSmall, RowFocusOffset);
        }
    }

    private static void AddTreeRowArrow(
        in UiRectangle row,
        UiIcon icon,
        in EditorUiTreeRowOptions options)
    {
        var depthIndent = GetTreeRowIndent(GetLayout(ref State));
        var arrowInRoom = (TreeRowArrowRoom - TreeRowArrowSize) / 2;
        var arrow = new UiRectangle
        {
            Position = row.Position + new Vector2(depthIndent + TreeRowArrowLeft + arrowInRoom, TreeRowArrowTop),
            Size = new Vector2(TreeRowArrowSize)
        };
        Ui.AddIcon(arrow, icon, options.IsSelected ? Ui.Colors.OnToggle : Ui.Colors.TextMuted);
    }

    private static void EndTreeRows(ref EditorUiLayout layout)
    {
        if (layout.TreeDepth == 0)
        {
            return;
        }

        Checks.Fail("Each EditorUi.BeginTreeRow that returned true needs an EditorUi.EndTreeRow before EditorUi.EndWindow."u8);
        layout.Indent -= GetTreeIndent(layout);
        while (layout.TreeDepth > 0)
        {
            Ui.PopId();
            layout.TreeDepth--;
        }
    }

    private static float GetTreeIndent(in EditorUiLayout layout)
    {
        return layout.TreeDepth == 0 ? 0 : GetTreeRowIndent(layout);
    }

    private static float GetTreeRowIndent(in EditorUiLayout layout)
    {
        var levelsBeforeTheTree = layout.PanelCount > 0 ? 1 : 0;
        return (layout.TreeDepth + levelsBeforeTheTree) * IndentWidth;
    }
}
