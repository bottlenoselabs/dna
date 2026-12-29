// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct GameUiMenus
{
    internal bool IsAskingToQuit;
    internal bool IsAskingToReset;
    internal StringInline Address;

    public GameUiMenusScreen Screen { get; internal set; }

    public GameUiMenusChoice Choice { get; internal set; }

    public NetworkAddress HostToJoin { get; internal set; }

    public bool IsGameStarted { get; internal set; }

    public readonly bool IsShown => Screen != GameUiMenusScreen.None;

    public static GameUiMenus Create()
    {
        var isMainMenuShown = App.HasWindow && !App.IsRecordingOrReplaying && !App.IsMultiplayer;
        return new GameUiMenus
        {
            Screen = isMainMenuShown ? GameUiMenusScreen.MainMenu : GameUiMenusScreen.None,
            IsGameStarted = !isMainMenuShown
        };
    }

    public void Pause()
    {
        if (IsShown)
        {
            return;
        }

        Screen = GameUiMenusScreen.Pause;
        IsGameStarted = true;
        IsAskingToQuit = false;
    }

    public void QuitToMainMenu()
    {
        Screen = GameUiMenusScreen.MainMenu;
        IsGameStarted = false;
    }

    internal void StartGame()
    {
        Screen = GameUiMenusScreen.None;
        IsGameStarted = true;
    }
}
