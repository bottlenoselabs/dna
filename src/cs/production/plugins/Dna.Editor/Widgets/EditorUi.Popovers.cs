// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private static float PopoverPadding => Sizes.Space3;

    public static bool BeginPopover(ReadOnlySpan<byte> name, UiIcon icon)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (state.WindowIndex < 0 || IsInPopup(ref state))
        {
            Checks.Fail("EditorUi.BeginPopover goes in a window, and not in a popover, a menu or a dropdown's list."u8);
            return false;
        }

        var id = Ui.GetId(name);
        var isOpen = state.OpenPopupId == id;
        var isPressed = ShowButton(
            name,
            icon,
            default,
            isOpen,
            false);
        var trigger = GetLayout(ref state).LastItem.Rectangle;
        var isKeyPressed = ui.Keys.Id == id && ui.Keys.IsPressed;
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
            Checks.Fail("EditorUi.EndPopover was called without an EditorUi.BeginPopover that returned true."u8);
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
