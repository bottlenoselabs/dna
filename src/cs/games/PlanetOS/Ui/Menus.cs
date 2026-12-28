// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Menus
{
    private GameUiMenus _menus;
    private SettingsTab _tab;

    public readonly bool IsShown => _menus.IsShown;

    public readonly bool IsQuitChosen => _menus.Choice == GameUiMenusChoice.QuitToDesktop;

    public static Menus Create()
    {
        return new Menus { _menus = GameUiMenus.Create() };
    }

    public void Pause()
    {
        _menus.Pause();
    }

    public void Show(ref View view, ref GameClock clock)
    {
        var options = new GameUiMenusOptions
        {
            Name = "planetOS"u8,
            Version = GameBuild.Version,
            QuitText = "The planet isn't saved. It starts over the next time."u8,
            QuitsToDesktop = true
        };
        if (GameUi.BeginMenus(ref _menus, options))
        {
            ShowSettings(ref view, ref clock);
            if (GameUi.EndMenus(ref _menus, GetResetLabel(_tab)))
            {
                ResetSettings(ref view, ref clock);
            }
        }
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

    private static void ShowSpeed(ref GameClock clock)
    {
        var options = new GameUiMenuRowOptions { Hint = "How fast time passes on the planet."u8 };
        var change = GameUi.MenuChoice("Speed"u8, Time.GetSpeedName(clock), options);
        if (change != 0)
        {
            Time.ChangeSpeed(ref clock, change);
        }
    }

    private static void ShowDisplay(ref View view)
    {
        ShowDisplayToggle(
            "Temperature"u8,
            "Colors the planet from blue at -30 °C to red at 30 °C."u8,
            ref view.IsTemperatureShown);
        ShowDisplayToggle(
            "Clouds"u8,
            "Shows the clouds over the planet."u8,
            ref view.AreCloudsShown);
        ShowDisplayToggle(
            "Wind"u8,
            "Shows an arrow for each day of wind."u8,
            ref view.IsWindShown);
        ShowDisplayToggle(
            "Animals"u8,
            "Shows the herds of grazers and the packs of hunters."u8,
            ref view.AreGrazersShown);
        GameUi.MenuSafeArea();
    }

    private static void ShowDisplayToggle(
        ReadOnlySpan<byte> label,
        ReadOnlySpan<byte> hint,
        ref bool isOn)
    {
        var options = new GameUiMenuRowOptions
        {
            Hint = hint,
            ChangesPicture = true
        };
        _ = GameUi.MenuToggle(label, ref isOn, options);
    }

    private readonly void ResetSettings(ref View view, ref GameClock clock)
    {
        switch (_tab)
        {
            case SettingsTab.Gameplay:
                Time.ResetSpeed(ref clock);
                break;
            case SettingsTab.Display:
                view = View.CreateDefault();
                GameUi.ResetSafeArea();
                break;
            case SettingsTab.Accessibility:
                GameUi.ResetReduceMotion();
                break;
        }
    }

    private void ShowSettings(ref View view, ref GameClock clock)
    {
        GameUi.BeginTabs();
        ShowTab("Gameplay"u8, SettingsTab.Gameplay);
        ShowTab("Display"u8, SettingsTab.Display);
        ShowTab("Accessibility"u8, SettingsTab.Accessibility);
        GameUi.EndTabs();
        GameUi.BeginMenu();
        switch (_tab)
        {
            case SettingsTab.Gameplay:
                ShowSpeed(ref clock);
                break;
            case SettingsTab.Display:
                ShowDisplay(ref view);
                break;
            case SettingsTab.Accessibility:
                GameUi.MenuReduceMotion();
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
