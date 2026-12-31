// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Menus
{
    private GameUiMenus _menus;
    private SettingsTab _tab;
    private bool _isAskingToStartOver;
    private bool _isStartOverChosen;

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

    public bool TryTakeStartOver()
    {
        var isChosen = _isStartOverChosen;
        _isStartOverChosen = false;
        return isChosen;
    }

    public void Show(
        ref View view,
        ref StepClock clock,
        bool isPlanetKept)
    {
        if (_isAskingToStartOver)
        {
            ShowStartOver();
            return;
        }

        var options = new GameUiMenusOptions
        {
            Name = "planetOS"u8,
            Version = GameBuild.Version,
            QuitText = isPlanetKept ? "The planet is saved, and goes on the next time."u8 : "The planet isn't saved. It starts over the next time."u8,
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

    private static StringSpan GetResetLabel(SettingsTab tab)
    {
        return tab switch
        {
            SettingsTab.Display => "Reset display to defaults"u8,
            SettingsTab.Accessibility => "Reset accessibility to defaults"u8,
            _ => "Reset gameplay to defaults"u8
        };
    }

    private static void ShowSpeed(ref StepClock clock)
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
        GameUi.MenuFullScreen();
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
        StringSpan label,
        StringSpan hint,
        ref bool isOn)
    {
        var options = new GameUiMenuRowOptions { Hint = hint };
        _ = GameUi.MenuToggle(label, ref isOn, options);
    }

    private readonly void ResetSettings(ref View view, ref StepClock clock)
    {
        switch (_tab)
        {
            case SettingsTab.Gameplay:
                Time.ResetSpeed(ref clock);
                break;
            case SettingsTab.Display:
                view = View.CreateDefault();
                GameUi.ResetFullScreen();
                GameUi.ResetSafeArea();
                break;
            case SettingsTab.Accessibility:
                GameUi.ResetReduceMotion();
                break;
        }
    }

    private void ShowSettings(ref View view, ref StepClock clock)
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
                ShowStartOverButton();
                break;
            case SettingsTab.Display:
                ShowDisplay(ref view);
                break;
            case SettingsTab.Accessibility:
                GameUi.MenuReduceMotion();
                break;
        }
    }

    private void ShowStartOverButton()
    {
        var options = new GameUiMenuRowOptions
        {
            Hint = "Starts the planet again from its first day."u8,
            IsDanger = true,
            OpensScreen = true
        };
        _isAskingToStartOver = GameUi.MenuButton("Start over"u8, options);
    }

    private void ShowStartOver()
    {
        var screenOptions = new GameUiScreenOptions { Kicker = "Everything that lives on this planet is lost"u8 };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        var buttonOptions = new GameUiMenuRowOptions { IsDanger = true };
        GameUi.BeginScreen("Start over?"u8, screenOptions);
        GameUi.BeginMenu(menuOptions);
        var isKept = GameUi.MenuButton("Keep this planet"u8);
        _isStartOverChosen = GameUi.MenuButton("Start over"u8, buttonOptions);
        isKept |= GameUi.EndMenu("Back"u8);
        GameUi.EndScreen();
        _isAskingToStartOver = !isKept && !_isStartOverChosen;
        if (_isStartOverChosen)
        {
            _menus = default;
        }
    }

    private void ShowTab(StringSpan label, SettingsTab tab)
    {
        if (GameUi.Tab(label, _tab == tab))
        {
            _tab = tab;
        }
    }
}
