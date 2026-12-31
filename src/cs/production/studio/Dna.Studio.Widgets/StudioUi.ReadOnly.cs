// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    public static bool IsReadOnly
    {
        get => State.IsReadOnly;
        set => State.IsReadOnly = value;
    }

    private static ColorSrgb ControlTextColor => IsReadOnly ? Ui.Colors.TextMuted : Ui.Colors.Text;

    private static bool PressControl(
        uint id,
        in UiRectangle rectangle,
        out bool isHovered,
        out bool isHeld)
    {
        if (!IsReadOnly)
        {
            return Ui.Press(
                id,
                rectangle,
                out isHovered,
                out isHeld);
        }

        isHovered = false;
        isHeld = false;
        return false;
    }

    private static bool FocusControl(
        uint id,
        in UiRectangle rectangle,
        out bool isFocused)
    {
        if (!IsReadOnly)
        {
            return Focus(id, rectangle, out isFocused);
        }

        ref var ui = ref Ui.State;
        if (ui.Keys.Id == id)
        {
            ui.Keys = default;
        }

        ref var item = ref GetLayout(ref State).LastItem;
        item.Rectangle = rectangle;
        item.Id = id;
        item.IsFocused = false;
        isFocused = false;
        return false;
    }
}
