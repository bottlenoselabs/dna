// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private static float GameMenuButtonHeight => Sizes.RowHeight * 1.5f;

    public static bool BeginGameMenu(ReadOnlySpan<byte> title)
    {
        ref var state = ref State;
        if (state.WindowIndex >= 0)
        {
            Checks.Fail("Ui.BeginGameMenu goes outside any window, menu or dropdown."u8);
            return false;
        }

        if (IsDialogShown(ref state))
        {
            Checks.Fail("Ui.BeginGameMenu was called after another game menu or dialog in the same frame: show one at a time."u8);
            return false;
        }

        ShowDialog(
            ref state,
            GetId(title),
            GetLabel(title),
            true);
        if (state.IsDialogNew)
        {
            state.FocusedId = 0;
        }

        return true;
    }

    public static bool GameMenuButton(ReadOnlySpan<byte> label)
    {
        return GameMenuButton(label, default);
    }

    public static bool GameMenuButton(ReadOnlySpan<byte> label, in UiButtonOptions options)
    {
        ref var state = ref State;
        if (state.WindowIndex != DialogIndex || !state.Windows[DialogIndex].IsGameMenu)
        {
            Checks.Fail("Ui.GameMenuButton goes between a Ui.BeginGameMenu that returned true and Ui.EndGameMenu."u8);
            return false;
        }

        var id = GetId(label);
        if (state.IsDialogNew && state.FocusedId == 0 && !options.IsDisabled)
        {
            state.FocusedId = id;
        }

        if (state.FocusedId == id)
        {
            state.FocusedGameMenuButtonId = id;
        }

        return ShowButton(
            label,
            UiIcon.None,
            options,
            false,
            true,
            true);
    }

    public static void EndGameMenu()
    {
        ref var state = ref State;
        if (state.WindowIndex != DialogIndex || !state.Windows[DialogIndex].IsGameMenu)
        {
            Checks.Fail("Ui.EndGameMenu was called without a Ui.BeginGameMenu that returned true."u8);
            return;
        }

        EndShownDialog(ref state);
    }

    private static bool IsGameMenuKey(ref UiState state, Key key)
    {
        var isUpOrDown = key is Key.UpArrow or Key.DownArrow;
        var isOnButton = state.FocusedId == 0 || state.FocusedId == state.FocusedGameMenuButtonId;
        return isUpOrDown && isOnButton && IsDialogShown(ref state) && state.Windows[DialogIndex].IsGameMenu;
    }
}
