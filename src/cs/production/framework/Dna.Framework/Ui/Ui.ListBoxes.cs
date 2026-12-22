// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int DefaultListBoxRowCount = 8;
    private const float ListBoxInset = UiSizes.Space1 + UiSizes.BorderWidth;
    private const float ListBoxRowPaddingX = UiSizes.Space2;
    private const float SmallestListBoxWidth = 160;

    public static bool BeginListBox(ReadOnlySpan<byte> label)
    {
        return BeginListBox(label, default);
    }

    public static bool BeginListBox(ReadOnlySpan<byte> label, in UiListBoxOptions options)
    {
        ref var state = ref State;
        if (state.ListBox.Id != 0)
        {
            Checks.Fail("Ui.BeginListBox was called again before Ui.EndListBox: a list box can't be inside a list box."u8);
            return false;
        }

        var id = GetId(label);
        var isKept = state.WidgetStates.TryGetValue(id, out var kept);
        var height = (GetShownRowCount(kept, isKept, options) * UiSizes.RowHeight) + (ListBoxInset * 2);
        if (!TryPlaceListBox(GetLabel(label), height, out var box))
        {
            return false;
        }

        _ = Focus(id, box, out var isFocused);
        var visibleHeight = box.Size.Y - (ListBoxInset * 2);
        var isScrolling = kept.Y > visibleHeight;
        var scroll = kept.X;
        if (state.WheelListBoxId == id)
        {
            scroll -= state.Wheel * LinesPerWheelNotch * UiTextStyles.LabelLineHeight;
        }

        scroll = Math.Clamp(scroll, 0, Math.Max(0, kept.Y - visibleHeight));

        AddBorderedRectangle(
            box,
            UiSizes.RadiusMedium,
            UiColors.BackgroundViewport,
            UiColors.BorderStrong);
        if (isFocused)
        {
            AddFocusOutline(box, UiSizes.RadiusMedium, ControlFocusOffset);
        }

        var scrollbarWidth = isScrolling ? ScrollbarWidth : 0;
        var rows = new UiRectangle
        {
            Position = box.Position + new Vector2(ListBoxInset),
            Size = box.Size - new Vector2((ListBoxInset * 2) + scrollbarWidth, ListBoxInset * 2)
        };
        state.ListBox = new UiListBox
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

        PushHash(id);
        PushClip(rows);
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
        in UiListBoxRowOptions options)
    {
        ref var state = ref State;
        ref var list = ref state.ListBox;
        if (list.Id == 0)
        {
            Checks.Fail("Ui.ListBoxRow goes between a Ui.BeginListBox that returned true and Ui.EndListBox."u8);
            return false;
        }

        var contentTop = list.RowCount * UiSizes.RowHeight;
        list.RowCount++;
        var id = GetId(label);
        var isChosen = false;
        if (!options.IsDisabled && list.IsFocused)
        {
            NoteNeighbor(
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
        if (top + UiSizes.RowHeight <= 0 || top >= list.Rows.Size.Y)
        {
            return isChosen;
        }

        var row = new UiRectangle
        {
            Position = list.Rows.Position + new Vector2(0, top),
            Size = new Vector2(list.Rows.Size.X, UiSizes.RowHeight)
        };
        var isHovered = false;
        if (!options.IsDisabled)
        {
            isChosen |= Press(
                id,
                row,
                out isHovered,
                out _);
        }

        DrawListBoxRow(
            row,
            GetLabel(label),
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
            Checks.Fail("Ui.EndListBox was called without a Ui.BeginListBox that returned true."u8);
            return;
        }

        PopClip();
        state.Ids.RemoveAt(state.Ids.Count - 1);
        var contentHeight = list.RowCount * UiSizes.RowHeight;
        var visibleHeight = list.Rows.Size.Y;
        if (list.IsScrolling)
        {
            DrawListBoxScrollbar(list, contentHeight);
        }

        if (contentHeight > visibleHeight && IsHovered(list.Rows))
        {
            state.WheelListBoxIdSoon = list.Id;
        }

        SetWidgetNumbers(list.Id, new Vector2(list.NextScroll, contentHeight));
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
            var controlLeft = layout.FormLabelWidth + UiSizes.LabelGap;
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
        if (!TryPlaceItem(new Vector2(MeasureText(label).X, lineHeight), out var labelLine))
        {
            box = default;
            return false;
        }

        var labelTop = MathF.Floor((lineHeight - UiTextStyles.LabelHeight) / 2);
        AddText(labelLine.Position + new Vector2(0, labelTop), label, UiColors.Text);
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
        in UiListBoxOptions options)
    {
        var mostRowCount = options.RowCount > 0 ? options.RowCount : DefaultListBoxRowCount;
        if (!isKept)
        {
            return mostRowCount;
        }

        var rowCount = (int)(kept.Y / UiSizes.RowHeight);
        return Math.Clamp(rowCount, 1, mostRowCount);
    }

    private static uint GetChosenRowId(ref UiState state, uint id)
    {
        ref readonly var keys = ref state.Keys;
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

    private static void ScrollListBoxTo(ref UiListBox list, float rowTop)
    {
        var visibleHeight = list.Rows.Size.Y;
        if (rowTop < list.NextScroll)
        {
            list.NextScroll = rowTop;
        }
        else if (rowTop + UiSizes.RowHeight > list.NextScroll + visibleHeight)
        {
            list.NextScroll = rowTop + UiSizes.RowHeight - visibleHeight;
        }
    }

    private static void DrawListBoxRow(
        in UiRectangle row,
        ReadOnlySpan<byte> text,
        in UiListBoxRowOptions options,
        bool isSelected,
        bool isHovered)
    {
        if (isSelected)
        {
            AddRoundRectangle(row, UiSizes.RadiusSmall, UiColors.ToggleOn);
        }
        else if (isHovered)
        {
            AddRoundRectangle(row, UiSizes.RadiusSmall, UiColors.BackgroundRaised);
        }

        var textColor = isSelected ? UiColors.OnToggle : options.IsDisabled ? UiColors.TextMuted : UiColors.Text;
        AddText(row.Position + new Vector2(ListBoxRowPaddingX, RowTextTop), text, textColor);
        if (options.Trailing.IsEmpty)
        {
            return;
        }

        var trailingSize = MeasureText(options.Trailing, UiTextStyle.Value);
        var trailingTop = (UiSizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
        AddText(
            row.Position + new Vector2(row.Size.X - ListBoxRowPaddingX - trailingSize.X, trailingTop),
            options.Trailing,
            UiTextStyle.Value,
            isSelected ? UiColors.OnToggle : UiColors.TextMuted);
    }

    private static void DrawListBoxScrollbar(in UiListBox list, float contentHeight)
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
        AddRoundRectangle(thumb, ScrollbarThumbWidth / 2, UiColors.BorderStrong);
    }
}
