// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Menus
{
    private const int TenthsPerSecond = 10;
    private const int TenthsPerMinute = 60 * TenthsPerSecond;

    private GameUiMenus _menus;
    private SettingsTab _tab;
    private bool _isRestartWanted;
    private bool _isQuitWanted;

    public bool IsResultShown { readonly get; private set; }

    public bool IsSessionShown { readonly get; private set; }

    public readonly bool IsPaused => _menus.IsShown;

    public readonly bool IsShown => IsPaused || IsResultShown || IsSessionShown;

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

    public void Update(in Match match, in MultiplayerSession session)
    {
        IsSessionShown = session.IsAlive && session.Status != MultiplayerStatus.Playing;
        IsResultShown = match.IsResultShown;
    }

    public bool TryTakeQuit()
    {
        var isWanted = _isQuitWanted;
        _isQuitWanted = false;
        return isWanted;
    }

    public bool TryTakeRestart()
    {
        var isWanted = _isRestartWanted;
        _isRestartWanted = false;
        return isWanted;
    }

    public void Show(
        World world,
        in MultiplayerSession session,
        Sound volumeSound,
        ref PlayerInput playerInput,
        ref float hudScale)
    {
        var options = new GameUiMenusOptions
        {
            Name = "arenaOS"u8,
            Version = GameBuild.Version,
            QuitText = GetQuitText(session.Role)
        };
        if (GameUi.BeginMenus(ref _menus, options))
        {
            ShowSettings(
                world,
                volumeSound,
                ref playerInput,
                ref hudScale);
            if (GameUi.EndMenus(ref _menus, GetResetLabel(_tab)))
            {
                ResetSettings(ref playerInput, ref hudScale);
            }
        }

        if (_menus.Choice == GameUiMenusChoice.QuitToMainMenu)
        {
            Quit();
        }

        if (IsPaused)
        {
            return;
        }

        if (IsSessionShown)
        {
            ShowSession(session);
        }
        else if (IsResultShown)
        {
            var isGuest = session.Role == MultiplayerRole.Guest;
            ShowResult(world.Get<Match>(), world.Get<StepTime>().Seconds, isGuest);
        }
    }

    private static ReadOnlySpan<byte> GetQuitText(MultiplayerRole role)
    {
        return role switch
        {
            MultiplayerRole.Host => "The match ends for everyone."u8,
            MultiplayerRole.Guest => "The others play on."u8,
            _ => "The arena starts over."u8
        };
    }

    private static ReadOnlySpan<byte> GetResetLabel(SettingsTab tab)
    {
        return tab switch
        {
            SettingsTab.Display => "Reset display to defaults"u8,
            SettingsTab.Audio => "Reset audio to defaults"u8,
            SettingsTab.Accessibility => "Reset accessibility to defaults"u8,
            _ => "Reset gameplay to defaults"u8
        };
    }

    private static void ShowArenaChoice(ArenaName arena, ref PlayerInput playerInput)
    {
        var options = new GameUiMenuRowOptions { Hint = "Where you play."u8 };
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
            Hint = "Makes your health bar larger or smaller."u8
        };
        if (GameUi.MenuSlider("HUD scale"u8, ref hudScale, options))
        {
            HudScale.Write(hudScale);
        }
    }

    private void Quit()
    {
        _isQuitWanted = true;
        _isRestartWanted = true;
    }

    private void ShowSession(in MultiplayerSession session)
    {
        var isEnded = session.Status == MultiplayerStatus.Ended;
        var screenOptions = new GameUiScreenOptions
        {
            Kicker = isEnded ? MultiplayerFunctions.GetMessage(session.End) : "Waiting for the host"u8
        };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        GameUi.BeginScreen(isEnded ? "Match ended"u8 : "Joining"u8, screenOptions);
        GameUi.BeginMenu(menuOptions);
        ShowQuitButton();
        GameUi.EndMenu();
        GameUi.EndScreen();
    }

    private void ShowQuitButton()
    {
        if (GameUi.MenuButton("Quit to main menu"u8))
        {
            _menus.QuitToMainMenu();
            Quit();
        }
    }

    private void ShowResult(
        in Match match,
        float stepSeconds,
        bool isGuest)
    {
        var tenths = (int)(match.StepCount * stepSeconds * TenthsPerSecond);
        var time = default(StringInline);
        _ = time.AppendFormat(
            "Time {0}:{1:00}.{2}"u8,
            tenths / TenthsPerMinute,
            tenths % TenthsPerMinute / TenthsPerSecond,
            tenths % TenthsPerSecond);
        var screenOptions = new GameUiScreenOptions
        {
            Kicker = time.AsUtf8(),
            IsTitleLarge = true
        };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        GameUi.BeginScreen(match.Result == MatchResult.Won ? "You won"u8 : "You lost"u8, screenOptions);
        GameUi.BeginMenu(menuOptions);
        var playOptions = new GameUiMenuRowOptions { IsDisabled = isGuest };
        var playLabel = isGuest ? "Waiting for the host"u8 : "Play again"u8;
        _isRestartWanted |= GameUi.MenuButton(playLabel, playOptions) && match.CanPlayAgain;
        ShowQuitButton();
        GameUi.EndMenu();
        GameUi.EndScreen();
    }

    private void ShowSettings(
        World world,
        Sound volumeSound,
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
        ShowTab("Audio"u8, SettingsTab.Audio);
        ShowTab("Accessibility"u8, SettingsTab.Accessibility);
        GameUi.EndTabs();
        GameUi.BeginMenu();
        switch (_tab)
        {
            case SettingsTab.Gameplay:
                ShowArenaChoice(world.Get<ArenaAssets>().Name, ref playerInput);
                break;
            case SettingsTab.Display:
                ShowHudScale(ref hudScale);
                GameUi.MenuSafeArea();
                GameUi.MenuFrameRate();
                break;
            case SettingsTab.Audio:
                if (GameUi.MenuVolume())
                {
                    world.Get<SoundQueue>().Play(volumeSound);
                }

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
                GameUi.ResetFrameRate();
                break;
            case SettingsTab.Audio:
                GameUi.ResetVolume();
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
