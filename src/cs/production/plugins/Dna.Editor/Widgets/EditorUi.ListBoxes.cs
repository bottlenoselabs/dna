// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int DefaultListBoxRowCount = 8;
    private const float SmallestListBoxWidth = 160;

    private static float ListBoxInset => Sizes.Space1 + Sizes.BorderWidth;

    private static float ListBoxRowPaddingX => Sizes.Space2;

    public static bool BeginListBox(ReadOnlySpan<byte> label)
    {
        return BeginListBox(label, default);
    }

    public static bool BeginListBox(ReadOnlySpan<byte> label, in EditorUiListBoxOptions options)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (state.ListBox.Id != 0)
        {
            Checks.Fail("EditorUi.BeginListBox was called again before EditorUi.EndListBox: a list box can't be inside a list box."u8);
            return false;
        }

        var id = Ui.GetId(label);
        var isKept = Ui.TryGetWidgetNumbers(id, out var kept);
        var height = (GetShownRowCount(kept, isKept, options) * Sizes.RowHeight) + (ListBoxInset * 2);
        if (!TryPlaceListBox(Ui.GetLabel(label), height, out var box))
        {
            return false;
        }

        _ = Focus(id, box, out var isFocused);
        var visibleHeight = box.Size.Y - (ListBoxInset * 2);
        var isScrolling = kept.Y > visibleHeight;
        var scroll = kept.X;
        if (state.WheelListBoxId == id)
        {
            scroll -= ui.Wheel * LinesPerWheelNotch * UiTextStyles.LabelLineHeight;
        }

        scroll = Math.Clamp(scroll, 0, Math.Max(0, kept.Y - visibleHeight));

        AddBorderedRectangle(
            box,
            Sizes.RadiusMedium,
            Ui.Colors.BackgroundViewport,
            Ui.Colors.BorderStrong);
        if (isFocused)
        {
            AddFocusOutline(box, Sizes.RadiusMedium, ControlFocusOffset);
        }

        var scrollbarWidth = isScrolling ? ScrollbarWidth : 0;
        var rows = new UiRectangle
        {
            Position = box.Position + new Vector2(ListBoxInset),
            Size = box.Size - new Vector2((ListBoxInset * 2) + scrollbarWidth, ListBoxInset * 2)
        };
        state.ListBox = new EditorUiListBox
        {
            Id = id,
            Rows = rows,
            Scroll = scroll,
            NextScroll = scroll,
            IsScrolling = isScrolling,
            IsFocused = isFocused,
            ChosenId = GetChosenRowId(ref state, id)
        };
        if (isFocused)
        {
            state.ListBoxSelected = default;
        }

        Ui.PushHash(id);
        Ui.PushClip(rows);
        return true;
    }

    public static bool ListBoxRow(ReadOnlySpan<byte> label, bool isSelected)
    {
        return ListBoxRow(
            label,
            isSelected,
            default);
    }

    public static bool ListBoxRow(
        ReadOnlySpan<byte> label,
        bool isSelected,
        in EditorUiListBoxRowOptions options)
    {
        ref var state = ref State;
        ref var list = ref state.ListBox;
        if (list.Id == 0)
        {
            Checks.Fail("EditorUi.ListBoxRow goes between an EditorUi.BeginListBox that returned true and EditorUi.EndListBox."u8);
            return false;
        }

        var contentTop = list.RowCount * Sizes.RowHeight;
        list.RowCount++;
        var id = Ui.GetId(label);
        var isChosen = false;
        if (!options.IsDisabled && list.IsFocused)
        {
            Ui.NoteNeighbor(
                ref state.ListBoxSelected,
                id,
                isSelected);
            isChosen = id == list.ChosenId;
        }

        if (isChosen)
        {
            ScrollListBoxTo(ref list, contentTop);
        }

        var top = contentTop - list.Scroll;
        if (top + Sizes.RowHeight <= 0 || top >= list.Rows.Size.Y)
        {
            return isChosen;
        }

        var row = new UiRectangle
        {
            Position = list.Rows.Position + new Vector2(0, top),
            Size = new Vector2(list.Rows.Size.X, Sizes.RowHeight)
        };
        var isHovered = false;
        if (!options.IsDisabled)
        {
            isChosen |= Ui.Press(
                id,
                row,
                out isHovered,
                out _);
        }

        DrawListBoxRow(
            row,
            Ui.GetLabel(label),
            options,
            isSelected,
            isHovered);
        return isChosen;
    }

    public static void EndListBox()
    {
        ref var state = ref State;
        ref var list = ref state.ListBox;
        if (list.Id == 0)
        {
            Checks.Fail("EditorUi.EndListBox was called without an EditorUi.BeginListBox that returned true."u8);
            return;
        }

        Ui.PopClip();
        Ui.PopId();
        var contentHeight = list.RowCount * Sizes.RowHeight;
        var visibleHeight = list.Rows.Size.Y;
        if (list.IsScrolling)
        {
            DrawListBoxScrollbar(list, contentHeight);
        }

        if (contentHeight > visibleHeight && Ui.IsHovered(list.Rows))
        {
            state.WheelListBoxIdSoon = list.Id;
        }

        Ui.SetWidgetNumbers(list.Id, new Vector2(list.NextScroll, contentHeight));
        list = default;
    }

    private static bool TryPlaceListBox(
        ReadOnlySpan<byte> label,
        float height,
        out UiRectangle box)
    {
        ref var layout = ref GetLayout(ref State);
        if (layout.IsInForm)
        {
            var controlLeft = layout.FormLabelWidth + Sizes.LabelGap;
            if (!TryPlaceItem(new Vector2(controlLeft + SmallestListBoxWidth, height), out var row))
            {
                box = default;
                return false;
            }

            AddFormLabel(row.Position + new Vector2(0, ListBoxInset), label);
            var left = row.Position.X + controlLeft;
            var formRight = layout.ContentTopLeft.X + layout.ContentWidth;
            box = new UiRectangle
            {
                Position = new Vector2(left, row.Position.Y),
                Size = new Vector2(Math.Max(SmallestListBoxWidth, formRight - left), height)
            };
            layout.IsRowFull = true;
            return true;
        }

        var lineHeight = UiTextStyles.LabelLineHeight;
        if (!TryPlaceItem(new Vector2(Ui.MeasureText(label).X, lineHeight), out var labelLine))
        {
            box = default;
            return false;
        }

        var labelTop = MathF.Floor((lineHeight - UiTextStyles.LabelHeight) / 2);
        Ui.AddText(labelLine.Position + new Vector2(0, labelTop), label, Ui.Colors.Text);
        if (!TryPlaceItem(new Vector2(SmallestListBoxWidth, height), out var item))
        {
            box = default;
            return false;
        }

        box = FillRow(item);
        return true;
    }

    private static int GetShownRowCount(
        Vector2 kept,
        bool isKept,
        in EditorUiListBoxOptions options)
    {
        var mostRowCount = options.RowCount > 0 ? options.RowCount : DefaultListBoxRowCount;
        if (!isKept)
        {
            return mostRowCount;
        }

        var rowCount = (int)(kept.Y / Sizes.RowHeight);
        return Math.Clamp(rowCount, 1, mostRowCount);
    }

    private static uint GetChosenRowId(ref EditorUiState state, uint id)
    {
        ref var ui = ref Ui.State;
        ref readonly var keys = ref ui.Keys;
        ref readonly var rows = ref state.ListBoxSelected;
        if (keys.Id != id)
        {
            return 0;
        }

        if (keys.IsHomePressed)
        {
            return rows.FirstId;
        }

        if (keys.IsEndPressed)
        {
            return rows.LastId;
        }

        if (keys.Arrows.Y > 0)
        {
            return rows.IsShown ? rows.AfterId : rows.FirstId;
        }

        if (keys.Arrows.Y < 0)
        {
            return rows.IsShown ? rows.BeforeId : rows.LastId;
        }

        return 0;
    }

    private static void ScrollListBoxTo(ref EditorUiListBox list, float rowTop)
    {
        var visibleHeight = list.Rows.Size.Y;
        if (rowTop < list.NextScroll)
        {
            list.NextScroll = rowTop;
        }
        else if (rowTop + Sizes.RowHeight > list.NextScroll + visibleHeight)
        {
            list.NextScroll = rowTop + Sizes.RowHeight - visibleHeight;
        }
    }

    private static void DrawListBoxRow(
        in UiRectangle row,
        ReadOnlySpan<byte> text,
        in EditorUiListBoxRowOptions options,
        bool isSelected,
        bool isHovered)
    {
        if (isSelected)
        {
            AddRoundRectangle(row, Sizes.RadiusSmall, Ui.Colors.ToggleOn);
        }
        else if (isHovered)
        {
            AddRoundRectangle(row, Sizes.RadiusSmall, Ui.Colors.BackgroundRaised);
        }

        var textColor = isSelected ? Ui.Colors.OnToggle : options.IsDisabled ? Ui.Colors.TextMuted : Ui.Colors.Text;
        Ui.AddText(row.Position + new Vector2(ListBoxRowPaddingX, RowTextTop), text, textColor);
        if (options.Trailing.IsEmpty)
        {
            return;
        }

        var trailingSize = Ui.MeasureText(options.Trailing, UiTextStyle.Value);
        var trailingTop = (Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
        Ui.AddText(
            row.Position + new Vector2(row.Size.X - ListBoxRowPaddingX - trailingSize.X, trailingTop),
            options.Trailing,
            UiTextStyle.Value,
            isSelected ? Ui.Colors.OnToggle : Ui.Colors.TextMuted);
    }

    private static void DrawListBoxScrollbar(in EditorUiListBox list, float contentHeight)
    {
        var visibleHeight = list.Rows.Size.Y;
        var hiddenHeight = Math.Max(contentHeight - visibleHeight, 1);
        var thumbHeight = Math.Max(visibleHeight * visibleHeight / contentHeight, MinimumScrollbarThumbHeight);
        var thumbTravel = Math.Max(visibleHeight - thumbHeight, 0);
        var scroll = Math.Clamp(list.Scroll, 0, hiddenHeight);
        var thumb = new UiRectangle
        {
            Position = new Vector2(
                list.Rows.Position.X + list.Rows.Size.X + ScrollbarThumbInset,
                list.Rows.Position.Y + (scroll / hiddenHeight * thumbTravel)),
            Size = new Vector2(ScrollbarThumbWidth, thumbHeight)
        };
        AddRoundRectangle(thumb, ScrollbarThumbWidth / 2, Ui.Colors.BorderStrong);
    }
}
