// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private static float PopoverPadding => Sizes.Space3;

    public static bool BeginPopover(ReadOnlySpan<byte> name, UiIcon icon)
    {
        ref var state = ref State;
        if (!CanBeginPopover(ref state))
        {
            return false;
        }

        var id = Ui.GetId(name);
        var isPressed = ShowButton(
            name,
            icon,
            default,
            state.OpenPopupId == id,
            false);
        return OpenPopover(id, isPressed);
    }

    public static bool BeginPopover(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> status,
        UiIcon icon,
        Vector4 iconColor)
    {
        ref var state = ref State;
        if (!CanBeginPopover(ref state))
        {
            return false;
        }

        var id = Ui.GetId(name);
        var isPressed = ShowStatusButton(
            id,
            status,
            icon,
            iconColor);
        return OpenPopover(id, isPressed);
    }

    public static void EndPopover()
    {
        ref var state = ref State;
        if (!state.IsInPopover)
        {
            Checks.Fail("EditorUi.EndPopover was called without an EditorUi.BeginPopover that returned true."u8);
            return;
        }

        EndPopup();
    }

    private static bool CanBeginPopover(ref EditorUiState state)
    {
        if (state.WindowIndex >= 0 && !IsInPopup(ref state))
        {
            return true;
        }

        Checks.Fail("EditorUi.BeginPopover goes in a window, and not in a popover, a menu or a dropdown's list."u8);
        return false;
    }

    private static bool ShowStatusButton(
        uint id,
        ReadOnlySpan<byte> status,
        UiIcon icon,
        Vector4 iconColor)
    {
        var textLeft = ButtonPaddingX + Sizes.Icon + Sizes.Space1;
        var width = textLeft + MathF.Ceiling(Ui.MeasureText(status).X) + ButtonPaddingX;
        if (!TryPlaceItem(new Vector2(width, Sizes.RowHeight), out var item))
        {
            return false;
        }

        var isClicked = Ui.Press(
            id,
            item,
            out var isHovered,
            out _);
        var isKeyPressed = Focus(id, item, out var isFocused);
        if (isHovered || State.OpenPopupId == id)
        {
            Ui.AddRectangle(item, Ui.Colors.BackgroundRaised);
        }

        var iconRectangle = new UiRectangle
        {
            Position = item.Position + new Vector2(ButtonPaddingX, MathF.Floor((item.Size.Y - Sizes.Icon) / 2)),
            Size = new Vector2(Sizes.Icon)
        };
        Ui.AddIcon(iconRectangle, icon, iconColor);
        Ui.AddText(item.Position + new Vector2(textLeft, RowTextTop), status, Ui.Colors.Text);
        if (isFocused)
        {
            AddFocusOutline(item, Sizes.RadiusMedium, RowFocusOffset);
        }

        return isClicked || isKeyPressed;
    }

    private static bool OpenPopover(uint id, bool isPressed)
    {
        ref readonly var keys = ref Ui.State.Keys;
        return OpenPopover(
            id,
            GetLayout(ref State).LastItem.Rectangle,
            isPressed,
            keys.Id == id && keys.IsPressed);
    }

    private static bool OpenPopover(
        uint id,
        in UiRectangle trigger,
        bool isPressed,
        bool isKeyPressed)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        var isOpen = state.OpenPopupId == id;
        if (!HandlePopup(
            id,
            isPressed,
            Ui.IsHovered(trigger)))
        {
            return false;
        }

        state.PopoverId = id;
        ui.FocusLayerId = id;
        BeginPopup(
            id,
            trigger,
            PopoverPadding,
            ItemSpacingY);
        state.IsInPopover = true;
        ui.IsNextFocused = !isOpen && isKeyPressed;
        return true;
    }

    private static bool IsPopoverOpen(ref EditorUiState state)
    {
        return state.OpenPopupId != 0 && state.OpenPopupId == state.PopoverId;
    }
}
