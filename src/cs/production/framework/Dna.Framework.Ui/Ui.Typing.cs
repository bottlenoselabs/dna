// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int TypedCapacity = 256;
    private const int MaximumBytesPerCharacter = 4;

    internal static bool IsTyping(ref UiState state)
    {
        return state.TextFieldId != 0 && state.FocusedId == state.TextFieldId;
    }

    private static bool Type(ref UiState state, int character)
    {
        if (!IsTyping(ref state))
        {
            return false;
        }

        if (character == '\n' && !IsMultilineFocused(ref state))
        {
            return true;
        }

        Span<byte> bytes = stackalloc byte[MaximumBytesPerCharacter];
        var length = Utf8.Write(character, bytes, out _);
        if (length <= state.TypedSoon.Capacity - state.TypedSoon.AsUtf8().Length)
        {
            _ = state.TypedSoon.Append(bytes[..length]);
        }

        return true;
    }

    private static bool CommandText(ref UiState state, InputTextCommand command)
    {
        if (!IsTyping(ref state))
        {
            return false;
        }

        ref var keys = ref GetKeysOfFocused(ref state);
        keys.IsSelectAllPressed |= command == InputTextCommand.SelectAll;
        keys.IsCopyPressed |= command == InputTextCommand.Copy;
        keys.IsCutPressed |= command == InputTextCommand.Cut;
        return true;
    }

    private static bool IsTabForCommand(ref UiState state)
    {
        var isCommandFocused = state.CommandFieldId != 0 && state.FocusedId == state.CommandFieldId;
        var hasText = state.HasCommandText || !state.TypedSoon.AsUtf8().IsEmpty;
        return isCommandFocused && hasText && !state.IsLeftShiftDown && !state.IsRightShiftDown;
    }

    private static bool IsMultilineFocused(ref UiState state)
    {
        return state.MultilineFieldId != 0 && state.FocusedId == state.MultilineFieldId;
    }

    private static bool IsEnterForNewLine(ref UiState state)
    {
        var isControlDown = state.IsLeftControlDown || state.IsRightControlDown;
        var isSuperDown = state.IsLeftSuperDown || state.IsRightSuperDown;
        return IsMultilineFocused(ref state) && !isControlDown && !isSuperDown;
    }

    private static void BeginTyping(ref UiState state)
    {
        Input.IsTextWanted = IsTyping(ref state);
        state.TextFieldId = 0;
        state.CommandFieldId = 0;
        state.MultilineFieldId = 0;
        state.Typed.Clear();
        _ = state.Typed.Append(state.TypedSoon);
        state.TypedSoon.Clear();
    }
}
