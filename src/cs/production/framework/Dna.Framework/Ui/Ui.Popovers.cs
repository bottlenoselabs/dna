// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private static float PopoverPadding => Sizes.Space3;

    public static bool BeginPopover(ReadOnlySpan<byte> name, UiIcon icon)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0 || IsInPopup(ref state))
        {
            Checks.Fail("Ui.BeginPopover goes in a window, and not in a popover, a menu or a dropdown's list."u8);
            return false;
        }

        var id = GetId(name);
        var isOpen = state.OpenPopupId == id;
        var isPressed = ShowButton(
            name,
            icon,
            default,
            isOpen,
            false,
            false);
        var trigger = GetLayout(ref state).LastItem.Rectangle;
        var isKeyPressed = state.Keys.Id == id && state.Keys.IsPressed;
        return OpenPopover(
            id,
            trigger,
            isPressed,
            isKeyPressed);
    }

    public static void EndPopover()
    {
        ref var state = ref State;
        if (!state.IsInPopover)
        {
            Checks.Fail("Ui.EndPopover was called without a Ui.BeginPopover that returned true."u8);
            return;
        }

        EndPopup();
    }

    private static bool OpenPopover(
        uint id,
        in UiRectangle trigger,
        bool isPressed,
        bool isKeyPressed)
    {
        ref var state = ref State;
        var isOpen = state.OpenPopupId == id;
        if (!HandlePopup(
            id,
            isPressed,
            IsHovered(trigger)))
        {
            return false;
        }

        if (!isOpen && isKeyPressed)
        {
            state.IsFocusMovingIntoPopover = true;
        }

        state.PopoverId = id;
        BeginPopup(
            id,
            trigger,
            PopoverPadding,
            ItemSpacingY);
        state.IsInPopover = true;
        return true;
    }

    private static bool IsPopoverOpen(ref UiState state)
    {
        return state.OpenPopupId != 0 && state.OpenPopupId == state.PopoverId;
    }

    private static bool IsBlockedByPopover(ref UiState state)
    {
        return IsPopoverOpen(ref state) && !IsInPopup(ref state);
    }
}
