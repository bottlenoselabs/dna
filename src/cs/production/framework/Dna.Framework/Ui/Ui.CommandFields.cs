// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    public static UiCommandKey CommandField(
        ReadOnlySpan<byte> label,
        ref StringFixed text,
        in UiTextFieldOptions options)
    {
        ref var state = ref State;
        if (!text.IsAlive)
        {
            Checks.Fail("Ui.CommandField was given a StringFixed that isn't alive."u8);
            return UiCommandKey.None;
        }

        if (!TryPlaceTextField(GetLabel(label), out var field))
        {
            return UiCommandKey.None;
        }

        var id = GetId(label);
        _ = EditTextBox(
            id,
            field,
            GetTextArea(field, options.Icon),
            ref text,
            options,
            out var isFocused);
        if (!isFocused)
        {
            return UiCommandKey.None;
        }

        state.CommandFieldId = id;
        state.HasCommandText = !text.AsUtf8().IsEmpty;
        var key = GetCommandKey(ref state, id);
        if (key != UiCommandKey.None)
        {
            state.SelectionId = 0;
            SetWidgetNumbers(id, new Vector2(text.Capacity, 0));
        }

        return key;
    }

    private static UiCommandKey GetCommandKey(ref UiState state, uint id)
    {
        ref readonly var keys = ref state.Keys;
        if (keys.Id != id)
        {
            return UiCommandKey.None;
        }

        if (keys.IsEnterPressed)
        {
            return UiCommandKey.Enter;
        }

        if (keys.IsTabPressed)
        {
            return UiCommandKey.Tab;
        }

        if (keys.Arrows.Y != 0)
        {
            return keys.Arrows.Y < 0 ? UiCommandKey.Up : UiCommandKey.Down;
        }

        return UiCommandKey.None;
    }

    private static bool IsTabForCommand(ref UiState state)
    {
        var isCommandFocused = state.CommandFieldId != 0 && state.FocusedId == state.CommandFieldId;
        var hasText = state.HasCommandText || !state.TypedSoon.AsUtf8().IsEmpty;
        return isCommandFocused && hasText && !state.IsLeftShiftDown && !state.IsRightShiftDown;
    }
}
