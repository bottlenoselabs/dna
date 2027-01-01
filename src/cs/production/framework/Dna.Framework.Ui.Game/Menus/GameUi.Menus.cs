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
            case GameUiMenusScreen.MainMenu:
                ShowMainMenu(ref menus, options);
                return false;
            case GameUiMenusScreen.Pause:
                ShowPause(ref menus, options);
                return false;
            case GameUiMenusScreen.Settings:
                BeginScreen("Settings"u8);
                AddVersion(options.Version);
                return true;
            case GameUiMenusScreen.Join:
                ShowJoin(ref menus, options);
                return false;
            default:
                ShowVersion(options.Version);
                return false;
        }
    }

    public static void EndMenus(ref GameUiMenus menus)
    {
        _ = EndMenus(ref menus, default);
    }

    public static bool EndMenus(ref GameUiMenus menus, StringSpan resetLabel)
    {
        if (!resetLabel.IsEmpty)
        {
            var options = new GameUiMenuRowOptions { Hint = "Puts every setting on this page back to how it started."u8 };
            menus.IsAskingToReset |= MenuButton(resetLabel, options);
        }

        if (EndMenu("Back"u8))
        {
            menus.Screen = menus.IsGameStarted ? GameUiMenusScreen.Pause : GameUiMenusScreen.MainMenu;
        }

        var isReset = Dialog(
            "Reset these settings?"u8,
            "Every setting on this page goes back to how it started."u8,
            "Reset"u8,
            ref menus.IsAskingToReset);
        EndScreen();
        return isReset;
    }

    private static void ShowMainMenu(ref GameUiMenus menus, in GameUiMenusOptions options)
    {
        var screenOptions = new GameUiScreenOptions { IsTitleLarge = true };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        BeginScreen(options.Name, screenOptions);
        AddVersion(options.Version);
        BeginMenu(menuOptions);
        if (MenuButton("Play"u8))
        {
            menus.StartGame();
        }

        if (options.HasMultiplayer && !TargetPlatform.IsBrowser)
        {
            ShowMultiplayerButtons(ref menus);
        }

        ShowSettingsButton(ref menus);
        if (!TargetPlatform.IsBrowser && MenuButton("Quit to desktop"u8))
        {
            menus.Choice = GameUiMenusChoice.QuitToDesktop;
        }

        EndMenu();
        EndScreen();
    }

    private static void ShowVersion(StringSpan version)
    {
        if (version.IsEmpty)
        {
            return;
        }

        ref var state = ref Ui.State;
        if (Ui.IsInLayer || !state.Clips.IsEmpty)
        {
            Checks.Fail("GameUi.BeginMenus goes outside any window, menu, game screen or Ui.PushClip."u8);
            return;
        }

        var uiScale = state.Scale;
        state.Scale = GetScale(ref state);
        var screenSize = state.ScreenSize / state.Scale;
        var bottomRight = screenSize - Ui.GetSafeAreaMargin(screenSize);
        var size = GetVersionSize(version);
        AddPlate(bottomRight - size, size);
        AddVersion(bottomRight, version);
        state.Scale = uiScale;
    }

    private static void AddVersion(StringSpan version)
    {
        ref readonly var screen = ref Screen;
        AddVersion(screen.Size - screen.Margin, version);
    }

    private static void AddVersion(Vector2 bottomRight, StringSpan version)
    {
        Ui.AddText(
            bottomRight - GetVersionSize(version),
            version,
            UiTextStyle.GameValue,
            VersionTextScale,
            Ui.Colors.TextMuted);
    }

    private static Vector2 GetVersionSize(StringSpan version)
    {
        return Ui.MeasureText(version, UiTextStyle.GameValue) * VersionTextScale;
    }

    private static void ShowPause(ref GameUiMenus menus, in GameUiMenusOptions options)
    {
        var hosting = default(StringInline);
        _ = hosting.AppendFormat("Hosting on port {0}"u8, options.HostPort);
        var screenOptions = new GameUiScreenOptions { Kicker = options.HostPort == 0 ? options.Name : hosting };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        BeginScreen(Multiplayer.IsInMatch ? "Menu"u8 : "Paused"u8, screenOptions);
        AddVersion(options.Version);
        BeginMenu(menuOptions);
        var isResumed = MenuButton("Resume"u8);
        ShowSettingsButton(ref menus);
        var quitOptions = new GameUiMenuRowOptions { IsDanger = true };
        var isQuitShown = !options.QuitsToDesktop || !TargetPlatform.IsBrowser;
        var quitLabel = options.QuitsToDesktop ? "Quit to desktop"u8 : "Quit to main menu"u8;
        menus.IsAskingToQuit |= isQuitShown && MenuButton(quitLabel, quitOptions);
        isResumed |= EndMenu("Resume"u8);
        if (isResumed)
        {
            menus.Screen = GameUiMenusScreen.None;
        }

        var dialogOptions = new GameUiDialogOptions { IsDanger = true };
        var isQuitConfirmed = Dialog(
            options.QuitsToDesktop ? "Quit to desktop?"u8 : "Quit to the main menu?"u8,
            options.QuitText,
            "Quit"u8,
            ref menus.IsAskingToQuit,
            dialogOptions);
        if (isQuitConfirmed)
        {
            Ui.SetWidgetNumbers(Screen.ListId, Vector2.Zero);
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

        menus.Choice = GameUiMenusChoice.QuitToMainMenu;
        menus.QuitToMainMenu();
    }

    private static void ShowMultiplayerButtons(ref GameUiMenus menus)
    {
        var hostOptions = new GameUiMenuRowOptions { IsDisabled = Multiplayer.IsRecordingOrReplaying };
        if (MenuButton("Host a match"u8, hostOptions))
        {
            menus.StartGame();
            menus.Choice = GameUiMenusChoice.Host;
        }

        var joinOptions = new GameUiMenuRowOptions
        {
            IsDisabled = Multiplayer.IsRecordingOrReplaying,
            OpensScreen = true
        };
        if (MenuButton("Join a match"u8, joinOptions))
        {
            menus.Screen = GameUiMenusScreen.Join;
        }
    }

    private static void ShowJoin(ref GameUiMenus menus, in GameUiMenusOptions options)
    {
        BeginScreen("Join a match"u8);
        AddVersion(options.Version);
        BeginMenu();
        var addressOptions = new GameUiMenuRowOptions { Hint = "The host's address, such as 192.168.1.20 or 192.168.1.20:4000."u8 };
        var isEntered = MenuTextField("Address"u8, ref menus.Address, addressOptions);
        var address = menus.Address.AsUtf8().Trim((byte)' ');
        var isAddress = NetworkAddress.TryParse(address, MultiplayerSession.DefaultPort, out var host);
        var joinOptions = new GameUiMenuRowOptions { IsDisabled = !isAddress };
        var isJoined = MenuButton("Join"u8, joinOptions) || (isEntered && isAddress);
        if (EndMenu("Back"u8))
        {
            menus.Screen = GameUiMenusScreen.MainMenu;
        }

        EndScreen();
        if (isJoined)
        {
            menus.StartGame();
            menus.HostToJoin = host;
            menus.Choice = GameUiMenusChoice.Join;
        }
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
