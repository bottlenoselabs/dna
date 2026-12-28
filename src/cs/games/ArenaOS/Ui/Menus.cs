// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Menus
{
    private GameUiMenus _menus;
    private SettingsTab _tab;
    private bool _isRestartWanted;

    public readonly bool IsShown => _menus.IsShown;

    public readonly bool IsHudShown => !IsShown || IsHudPreviewed;

    public readonly bool IsHudPreviewed => _menus.Screen == GameUiMenusScreen.Settings && _tab == SettingsTab.Display;

    public readonly bool IsQuitChosen => _menus.Choice == GameUiMenusChoice.QuitToDesktop;

    public static Menus Create()
    {
        return new Menus { _menus = GameUiMenus.Create() };
    }

    public void Pause()
    {
        _menus.Pause();
    }

    public bool TryTakeRestart()
    {
        var isWanted = _isRestartWanted;
        _isRestartWanted = false;
        return isWanted;
    }

    public void Show(
        ArenaName arena,
        ref PlayerInput playerInput,
        ref float hudScale)
    {
        var options = new GameUiMenusOptions
        {
            Name = "arenaOS"u8,
            Version = GameBuild.Version,
            QuitText = "The arena starts over."u8
        };
        if (GameUi.BeginMenus(ref _menus, options))
        {
            ShowSettings(
                arena,
                ref playerInput,
                ref hudScale);
            if (GameUi.EndMenus(ref _menus, GetResetLabel(_tab)))
            {
                ResetSettings(ref playerInput, ref hudScale);
            }
        }

        _isRestartWanted |= _menus.Choice == GameUiMenusChoice.QuitToTitle;
    }

    private static ReadOnlySpan<byte> GetResetLabel(SettingsTab tab)
    {
        return tab switch
        {
            SettingsTab.Display => "Reset display to defaults"u8,
            SettingsTab.Accessibility => "Reset accessibility to defaults"u8,
            _ => "Reset gameplay to defaults"u8
        };
    }

    private static void ShowArenaChoice(ArenaName arena, ref PlayerInput playerInput)
    {
        var options = new GameUiMenuRowOptions
        {
            Hint = "Where you play."u8,
            ChangesPicture = true
        };
        var name = arena == ArenaName.Towers ? "Towers"u8 : "Hills"u8;
        if (GameUi.MenuChoice("Arena"u8, name, options) != 0)
        {
            playerInput.ChooseArena(arena == ArenaName.Towers ? ArenaName.Hills : ArenaName.Towers);
        }
    }

    private static void ShowHudScale(ref float hudScale)
    {
        var options = new GameUiMenuSliderOptions
        {
            Minimum = HudScale.Smallest,
            Maximum = HudScale.Largest,
            Step = HudScale.Step,
            Unit = "%"u8,
            Hint = "Makes your health bar larger or smaller."u8,
            ChangesPicture = true
        };
        if (GameUi.MenuSlider("HUD scale"u8, ref hudScale, options))
        {
            HudScale.Write(hudScale);
        }
    }

    private void ShowSettings(
        ArenaName arena,
        ref PlayerInput playerInput,
        ref float hudScale)
    {
        if (_menus.IsGameStarted && _tab == SettingsTab.Gameplay)
        {
            _tab = SettingsTab.Display;
        }

        GameUi.BeginTabs();
        if (!_menus.IsGameStarted)
        {
            ShowTab("Gameplay"u8, SettingsTab.Gameplay);
        }

        ShowTab("Display"u8, SettingsTab.Display);
        ShowTab("Accessibility"u8, SettingsTab.Accessibility);
        GameUi.EndTabs();
        GameUi.BeginMenu();
        switch (_tab)
        {
            case SettingsTab.Gameplay:
                ShowArenaChoice(arena, ref playerInput);
                break;
            case SettingsTab.Display:
                ShowHudScale(ref hudScale);
                GameUi.MenuSafeArea();
                break;
            case SettingsTab.Accessibility:
                GameUi.MenuReduceMotion();
                break;
        }
    }

    private readonly void ResetSettings(ref PlayerInput playerInput, ref float hudScale)
    {
        switch (_tab)
        {
            case SettingsTab.Gameplay:
                playerInput.ChooseArena(ArenaName.Hills);
                break;
            case SettingsTab.Display:
                hudScale = HudScale.Default;
                HudScale.Write(hudScale);
                GameUi.ResetSafeArea();
                break;
            case SettingsTab.Accessibility:
                GameUi.ResetReduceMotion();
                break;
        }
    }

    private void ShowTab(ReadOnlySpan<byte> label, SettingsTab tab)
    {
        if (GameUi.Tab(label, _tab == tab))
        {
            _tab = tab;
        }
    }
}
