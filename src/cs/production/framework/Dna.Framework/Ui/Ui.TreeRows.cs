// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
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

    public static bool BeginTreeRow(ReadOnlySpan<byte> label, in UiTreeRowOptions options)
    {
        if (!TryPlaceTreeRow(label, options, out var row))
        {
            return false;
        }

        ref var state = ref State;
        var id = GetId(label);
        var isClicked = Press(
            id,
            row,
            out var isHovered,
            out _);
        isClicked |= Focus(id, row, out var isFocused);
        var isOpen = IsOpen(id);
        var isOpenedOrClosedWithArrows = state.Keys.Id == id && (isOpen ? state.Keys.Arrows.X < 0 : state.Keys.Arrows.X > 0);
        if (isClicked || isOpenedOrClosedWithArrows)
        {
            SetOpen(id, !isOpen);
            isOpen = IsOpen(id);
        }

        ShowTreeRow(
            row,
            GetLabel(label),
            options,
            isHovered,
            isFocused);
        AddTreeRowArrow(row, isOpen ? UiIcon.ChevronDown : UiIcon.ChevronRight, options);
        if (!isOpen)
        {
            return false;
        }

        ref var layout = ref GetLayout(ref state);
        PushHash(id);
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
            Checks.Fail("Ui.EndTreeRow was called without a Ui.BeginTreeRow that returned true."u8);
            return;
        }

        state.Ids.RemoveAt(state.Ids.Count - 1);
        var treeIndent = GetTreeIndent(layout);
        layout.TreeDepth--;
        layout.Indent -= treeIndent - GetTreeIndent(layout);
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y);
    }

    public static bool TreeRow(ReadOnlySpan<byte> label)
    {
        return TreeRow(label, default);
    }

    public static bool TreeRow(ReadOnlySpan<byte> label, in UiTreeRowOptions options)
    {
        if (!TryPlaceTreeRow(label, options, out var row))
        {
            return false;
        }

        var id = GetId(label);
        var isClicked = Press(
            id,
            row,
            out var isHovered,
            out _);
        isClicked |= Focus(id, row, out var isFocused);
        ShowTreeRow(
            row,
            GetLabel(label),
            options,
            isHovered,
            isFocused);
        return isClicked;
    }

    private static bool TryPlaceTreeRow(
        ReadOnlySpan<byte> label,
        in UiTreeRowOptions options,
        out UiRectangle row)
    {
        ref var layout = ref GetLayout(ref State);
        var depthIndent = GetTreeRowIndent(layout);
        var rowIndent = layout.Indent - GetTreeIndent(layout);
        if (!layout.IsSameLine)
        {
            layout.Cursor = new Vector2(layout.ContentTopLeft.X + rowIndent, layout.Cursor.Y);
        }

        var trailingWidth = options.Trailing.IsEmpty ? 0 : TreeRowTrailingSpacing + MeasureText(options.Trailing, UiTextStyle.Value).X;
        var textRight = depthIndent + TreeRowTextLeft + MeasureText(GetLabel(label)).X + trailingWidth + TreeRowPaddingRight;
        var width = Math.Max(layout.ContentWidth - rowIndent, textRight);
        return TryPlaceItem(new Vector2(width, Sizes.RowHeight), out row);
    }

    private static void ShowTreeRow(
        in UiRectangle row,
        ReadOnlySpan<byte> text,
        in UiTreeRowOptions options,
        bool isHovered,
        bool isFocused)
    {
        var depthIndent = GetTreeRowIndent(GetLayout(ref State));
        if (options.IsSelected)
        {
            AddRoundRectangle(row, Sizes.RadiusSmall, UiColors.ToggleOn);
        }
        else if (isHovered)
        {
            AddRoundRectangle(row, Sizes.RadiusSmall, UiColors.BackgroundRaised);
        }

        var textColor = options.IsSelected ? UiColors.OnToggle : UiColors.Text;
        AddText(row.Position + new Vector2(depthIndent + TreeRowTextLeft, RowTextTop), text, textColor);
        if (!options.Trailing.IsEmpty)
        {
            var trailingSize = MeasureText(options.Trailing, UiTextStyle.Value);
            var trailingTop = (Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
            var trailingLeft = row.Size.X - TreeRowPaddingRight - trailingSize.X;
            AddText(
                row.Position + new Vector2(trailingLeft, trailingTop),
                options.Trailing,
                UiTextStyle.Value,
                options.IsSelected ? UiColors.OnToggle : UiColors.TextMuted);
        }

        if (isFocused)
        {
            AddFocusOutline(row, Sizes.RadiusSmall, RowFocusOffset);
        }
    }

    private static void AddTreeRowArrow(
        in UiRectangle row,
        UiIcon icon,
        in UiTreeRowOptions options)
    {
        var depthIndent = GetTreeRowIndent(GetLayout(ref State));
        var arrowInRoom = (TreeRowArrowRoom - TreeRowArrowSize) / 2;
        var arrow = new UiRectangle
        {
            Position = row.Position + new Vector2(depthIndent + TreeRowArrowLeft + arrowInRoom, TreeRowArrowTop),
            Size = new Vector2(TreeRowArrowSize)
        };
        AddIcon(arrow, icon, options.IsSelected ? UiColors.OnToggle : UiColors.TextMuted);
    }

    private static void EndTreeRows(ref UiLayout layout)
    {
        if (layout.TreeDepth == 0)
        {
            return;
        }

        Checks.Fail("Each Ui.BeginTreeRow that returned true needs a Ui.EndTreeRow before Ui.EndWindow."u8);
        ref var ids = ref State.Ids;
        layout.Indent -= GetTreeIndent(layout);
        while (layout.TreeDepth > 0)
        {
            ids.RemoveAt(ids.Count - 1);
            layout.TreeDepth--;
        }
    }

    private static float GetTreeIndent(in UiLayout layout)
    {
        return layout.TreeDepth == 0 ? 0 : GetTreeRowIndent(layout);
    }

    private static float GetTreeRowIndent(in UiLayout layout)
    {
        var levelsBeforeTheTree = layout.PanelCount > 0 ? 1 : 0;
        return (layout.TreeDepth + levelsBeforeTheTree) * IndentWidth;
    }
}
