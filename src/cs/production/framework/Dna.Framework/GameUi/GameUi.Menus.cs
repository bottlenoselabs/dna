// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float VersionTextScale = 20f / 24;

    public static bool BeginMenus(ref GameUiMenus menus, in GameUiMenusOptions options)
    {
        menus.Choice = GameUiMenusChoice.None;
        switch (menus.Screen)
        {
            case GameUiMenusScreen.Title:
                ShowTitle(ref menus, options);
                return false;
            case GameUiMenusScreen.Pause:
                ShowPause(ref menus, options);
                return false;
            case GameUiMenusScreen.Settings:
                BeginScreen("Settings"u8);
                AddVersion(options.Version);
                return true;
            default:
                ShowVersion(options.Version);
                return false;
        }
    }

    public static void EndMenus(ref GameUiMenus menus)
    {
        _ = EndMenus(ref menus, default);
    }

    public static bool EndMenus(ref GameUiMenus menus, ReadOnlySpan<byte> resetLabel)
    {
        if (!resetLabel.IsEmpty)
        {
            var options = new GameUiMenuRowOptions { Hint = "Puts every setting on this page back to how it started."u8 };
            menus.IsAskingToReset |= MenuButton(resetLabel, options);
        }

        if (EndMenu("Back"u8))
        {
            menus.Screen = menus.IsGameStarted ? GameUiMenusScreen.Pause : GameUiMenusScreen.Title;
        }

        var isReset = Dialog(
            "Reset these settings?"u8,
            "Every setting on this page goes back to how it started."u8,
            "Reset"u8,
            ref menus.IsAskingToReset);
        EndScreen();
        return isReset;
    }

    private static void ShowTitle(ref GameUiMenus menus, in GameUiMenusOptions options)
    {
        var screenOptions = new GameUiScreenOptions { IsTitleLarge = true };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        BeginScreen(options.Name, screenOptions);
        AddVersion(options.Version);
        BeginMenu(menuOptions);
        if (MenuButton("Play"u8))
        {
            menus.Screen = GameUiMenusScreen.None;
            menus.IsGameStarted = true;
        }

        ShowSettingsButton(ref menus);
        if (Game.CanQuit && MenuButton("Quit to desktop"u8))
        {
            menus.Choice = GameUiMenusChoice.QuitToDesktop;
        }

        EndMenu();
        EndScreen();
    }

    private static void ShowVersion(ReadOnlySpan<byte> version)
    {
        if (version.IsEmpty)
        {
            return;
        }

        ref var state = ref Ui.State;
        if (state.WindowIndex >= 0 || !state.Clips.IsEmpty)
        {
            Checks.Fail("GameUi.BeginMenus goes outside any window, menu, game screen or Ui.PushClip."u8);
            return;
        }

        var uiScale = state.Scale;
        state.Scale = GetScale(ref state);
        var screenSize = state.ScreenSize / state.Scale;
        var bottomRight = screenSize - GetMargin(ref state, screenSize);
        var size = GetVersionSize(version);
        AddPlate(bottomRight - size, size);
        AddVersion(bottomRight, version);
        state.Scale = uiScale;
    }

    private static void AddVersion(ReadOnlySpan<byte> version)
    {
        ref readonly var screen = ref Ui.State.GameScreen;
        AddVersion(screen.Size - screen.Margin, version);
    }

    private static void AddVersion(Vector2 bottomRight, ReadOnlySpan<byte> version)
    {
        Ui.AddText(
            bottomRight - GetVersionSize(version),
            version,
            UiTextStyle.GameValue,
            VersionTextScale,
            Ui.Colors.TextMuted);
    }

    private static Vector2 GetVersionSize(ReadOnlySpan<byte> version)
    {
        return Ui.MeasureText(version, UiTextStyle.GameValue) * VersionTextScale;
    }

    private static void ShowPause(ref GameUiMenus menus, in GameUiMenusOptions options)
    {
        var screenOptions = new GameUiScreenOptions { Kicker = options.Name };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        BeginScreen("Paused"u8, screenOptions);
        AddVersion(options.Version);
        BeginMenu(menuOptions);
        var isResumed = MenuButton("Resume"u8);
        ShowSettingsButton(ref menus);
        var quitOptions = new GameUiMenuRowOptions { IsDanger = true };
        var isQuitShown = !options.QuitsToDesktop || Game.CanQuit;
        var quitLabel = options.QuitsToDesktop ? "Quit to desktop"u8 : "Quit to title"u8;
        menus.IsAskingToQuit |= isQuitShown && MenuButton(quitLabel, quitOptions);
        isResumed |= EndMenu("Resume"u8);
        if (isResumed)
        {
            menus.Screen = GameUiMenusScreen.None;
        }

        var dialogOptions = new GameUiDialogOptions { IsDanger = true };
        var isQuitConfirmed = Dialog(
            options.QuitsToDesktop ? "Quit to desktop?"u8 : "Quit to the title screen?"u8,
            options.QuitText,
            "Quit"u8,
            ref menus.IsAskingToQuit,
            dialogOptions);
        if (isQuitConfirmed)
        {
            Ui.SetWidgetNumbers(Ui.State.GameScreen.ListId, Vector2.Zero);
        }

        EndScreen();
        if (!isQuitConfirmed)
        {
            return;
        }

        if (options.QuitsToDesktop)
        {
            menus.Choice = GameUiMenusChoice.QuitToDesktop;
            return;
        }

        menus.Choice = GameUiMenusChoice.QuitToTitle;
        menus.Screen = GameUiMenusScreen.Title;
        menus.IsGameStarted = false;
    }

    private static void ShowSettingsButton(ref GameUiMenus menus)
    {
        var options = new GameUiMenuRowOptions { OpensScreen = true };
        if (MenuButton("Settings"u8, options))
        {
            menus.Screen = GameUiMenusScreen.Settings;
        }
    }
}
