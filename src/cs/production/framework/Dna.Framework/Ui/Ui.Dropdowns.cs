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
        isClicked |= Focus(id, item, out var isFocused);
        DrawDropdownButton(button, value, isHovered || isHeld);
        AddText(item.Position + new Vector2(DropdownWidth + LabelSpacing, RowTextTop), text, UiColors.Text);
        if (isFocused)
        {
            AddFocusOutline(button, UiSizes.RadiusMedium, ControlFocusOffset);
        }

        if (!HandlePopup(
            id,
            isClicked,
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

        var isClicked = Press(
            GetId(label),
            item,
            out var isHovered,
            out _);
        var color = isHovered ? UiColors.OnAccent : UiColors.Text;
        if (isHovered)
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
