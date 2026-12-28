// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct MainMenu
{
    public bool IsShown;
    public bool IsQuitChosen;

    public static MainMenu Create()
    {
        return new MainMenu { IsShown = Game.HasWindow && !Game.IsRecordingOrReplaying };
    }

    public void Show()
    {
        if (!IsShown || !Ui.BeginGameMenu("planetOS"u8))
        {
            return;
        }

        IsShown = !Ui.GameMenuButton("Play"u8);
        IsQuitChosen = Game.CanQuit && Ui.GameMenuButton("Quit"u8);
        Ui.EndGameMenu();
    }
}
