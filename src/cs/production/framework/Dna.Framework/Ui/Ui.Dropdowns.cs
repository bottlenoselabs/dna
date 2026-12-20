// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float DropdownWidth = 120;
    private const float DropdownValueLeft = UiSizes.Space2;
    private const float DropdownArrowLeft = DropdownWidth - UiSizes.Space1 - UiSizes.Chevron;
    private const float DropdownArrowTop = (UiSizes.RowHeight - UiSizes.Chevron) / 2;
    private const float DropdownValueWidth = DropdownArrowLeft - UiSizes.Space1;
    private const float OptionPaddingX = UiSizes.Space2;
    private const float OptionMarkTop = (UiSizes.RowHeight - UiSizes.Icon) / 2;
    private const float OptionLabelLeft = OptionPaddingX + UiSizes.Icon + UiSizes.Space2;

    public static bool BeginDropdown(ReadOnlySpan<byte> label, ReadOnlySpan<byte> value)
    {
        ref var state = ref State;
        if (IsInPopup(ref state))
        {
            Checks.Fail("Ui.BeginDropdown was called before Ui.EndDropdown: a dropdown can't be inside a dropdown's list."u8);
            return false;
        }

        var text = GetLabel(label);
        if (!TryPlaceItem(new Vector2(DropdownWidth + LabelSpacing + MeasureText(text).X, UiSizes.RowHeight), out var item))
        {
            return false;
        }

        var button = new UiRectangle
        {
            Position = item.Position,
            Size = new Vector2(DropdownWidth, UiSizes.RowHeight)
        };
        var id = GetId(label);
        var isClicked = Press(
            id,
            button,
            out var isHovered,
            out var isHeld);
        var isKeyPressed = Focus(id, item, out var isFocused);
        DrawDropdownButton(button, value, isHovered || isHeld);
        AddText(item.Position + new Vector2(DropdownWidth + LabelSpacing, RowTextTop), text, UiColors.Text);
        if (isFocused)
        {
            AddFocusOutline(button, UiSizes.RadiusMedium, ControlFocusOffset);
        }

        var isOpenedOrClosed = isClicked || HandleListKeys(id, isKeyPressed);
        if (!HandlePopup(
            id,
            isOpenedOrClosed,
            isHovered))
        {
            return false;
        }

        BeginPopup(id, button);
        return true;
    }

    public static bool DropdownOption(ReadOnlySpan<byte> label, bool isCurrent)
    {
        ref var state = ref State;
        if (!IsInPopup(ref state))
        {
            Checks.Fail("Ui.DropdownOption goes between a Ui.BeginDropdown that returned true and Ui.EndDropdown."u8);
            return false;
        }

        var text = GetLabel(label);
        var width = Math.Max(state.PopupLayout.ContentWidth, OptionLabelLeft + MeasureText(text).X + OptionPaddingX);
        if (!TryPlaceItem(new Vector2(width, UiSizes.RowHeight), out var item))
        {
            return false;
        }

        var id = GetId(label);
        var isClicked = Press(
            id,
            item,
            out var isLit,
            out _);
        if (state.FocusedId == state.OpenPopupId)
        {
            isLit = Highlight(id, item, isCurrent);
            isClicked |= isLit && state.IsHighlightedChosen;
        }

        var color = isLit ? UiColors.OnAccent : UiColors.Text;
        if (isLit)
        {
            AddRoundRectangle(item, UiSizes.RadiusMedium, UiColors.Accent);
        }

        if (isCurrent)
        {
            var mark = new UiRectangle
            {
                Position = item.Position + new Vector2(OptionPaddingX, OptionMarkTop),
                Size = new Vector2(UiSizes.Icon)
            };
            AddIcon(mark, UiIcon.Check, color);
        }

        AddText(item.Position + new Vector2(OptionLabelLeft, RowTextTop), text, color);
        if (isClicked)
        {
            ClosePopup();
        }

        return isClicked;
    }

    public static void EndDropdown()
    {
        if (!IsInPopup(ref State))
        {
            Checks.Fail("Ui.EndDropdown was called without a Ui.BeginDropdown that returned true."u8);
            return;
        }

        EndPopup();
    }

    private static bool HandleListKeys(uint id, bool isKeyPressed)
    {
        ref var state = ref State;
        ref readonly var keys = ref state.Keys;
        if (keys.Id != id)
        {
            return false;
        }

        if (state.OpenPopupId != id)
        {
            return isKeyPressed || keys.Arrows.Y > 0;
        }

        if (!state.Options.IsShown)
        {
            state.HighlightedId = 0;
        }

        state.HighlightedId = GetHighlightedIdAfterKeys(ref state);
        state.IsScrollingToHighlighted = true;
        state.IsHighlightedChosen = isKeyPressed;
        return isKeyPressed && state.HighlightedId == 0;
    }

    private static uint GetHighlightedIdAfterKeys(ref UiState state)
    {
        ref readonly var keys = ref state.Keys;
        ref readonly var options = ref state.Options;
        var isDown = keys.Arrows.Y > 0;
        var isUp = keys.Arrows.Y < 0;
        var isNoneHighlighted = state.HighlightedId == 0;
        if (keys.IsEndPressed || (isUp && isNoneHighlighted))
        {
            return options.LastId;
        }

        if (keys.IsHomePressed || (isDown && isNoneHighlighted))
        {
            return options.FirstId;
        }

        if (isDown && options.AfterId != 0)
        {
            return options.AfterId;
        }

        if (isUp && options.BeforeId != 0)
        {
            return options.BeforeId;
        }

        return state.HighlightedId;
    }

    private static bool Highlight(
        uint id,
        in UiRectangle item,
        bool isCurrent)
    {
        ref var state = ref State;
        if (state.HighlightedId == 0 && isCurrent)
        {
            state.HighlightedId = id;
            state.IsScrollingToHighlighted = true;
        }

        var isHighlighted = state.HighlightedId == id;
        NoteNeighbor(
            ref state.Options,
            id,
            isHighlighted);
        ref var list = ref state.Windows[PopupIndex];
        if (isHighlighted && state.IsScrollingToHighlighted && !list.IsHidden)
        {
            ScrollTo(ref list, item);
            state.IsScrollingToHighlighted = false;
        }

        return isHighlighted;
    }

    private static void DrawDropdownButton(
        in UiRectangle button,
        ReadOnlySpan<byte> value,
        bool isLit)
    {
        var valueArea = new UiRectangle
        {
            Position = button.Position,
            Size = new Vector2(DropdownValueWidth, UiSizes.RowHeight)
        };
        var arrow = new UiRectangle
        {
            Position = button.Position + new Vector2(DropdownArrowLeft, DropdownArrowTop),
            Size = new Vector2(UiSizes.Chevron)
        };
        AddBorderedRectangle(
            button,
            UiSizes.RadiusMedium,
            isLit ? UiColors.Divider : UiColors.BackgroundRaised,
            UiColors.BorderStrong);
        PushClip(valueArea);
        AddText(button.Position + new Vector2(DropdownValueLeft, RowTextTop), value, UiColors.Text);
        PopClip();
        AddIcon(arrow, UiIcon.ChevronDown, UiColors.Text);
    }
}
