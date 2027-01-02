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
    private GameUiMenusChoice _matchChoice;

    public GameUiMenusChoice FailedChoice { readonly get; set; }

    public readonly NetworkAddress HostToJoin => _menus.HostToJoin;

    public bool IsResultShown { readonly get; private set; }

    public bool IsSessionShown { readonly get; private set; }

    public readonly bool IsPaused => _menus.IsShown || FailedChoice != GameUiMenusChoice.None;

    public readonly bool IsShown => IsPaused || IsResultShown || IsSessionShown;

    public readonly bool IsInMatch => _menus.IsGameStarted;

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

    public void Update(in Match match, MultiplayerSession session)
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

    public bool TryTakeMatchChoice(out GameUiMenusChoice choice)
    {
        choice = _matchChoice;
        _matchChoice = GameUiMenusChoice.None;
        return choice != GameUiMenusChoice.None;
    }

    public bool TryTakeRestart()
    {
        var isWanted = _isRestartWanted;
        _isRestartWanted = false;
        return isWanted;
    }

    public void Show(
        World world,
        MultiplayerSession session,
        Sound volumeSound,
        ref PlayerInput playerInput,
        ref float hudScale)
    {
        var options = new GameUiMenusOptions
        {
            Name = "arenaOS"u8,
            Version = GameBuild.Version,
            QuitText = GetQuitText(session.Role),
            HasMultiplayer = true,
            HostPort = session.Role == MultiplayerRole.Host ? session.Port : (ushort)0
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

        if (_menus.Choice is GameUiMenusChoice.Host or GameUiMenusChoice.Join)
        {
            _matchChoice = _menus.Choice;
        }

        if (_menus.IsShown)
        {
            return;
        }

        if (FailedChoice != GameUiMenusChoice.None)
        {
            ShowFailedMatch();
        }
        else if (IsSessionShown)
        {
            ShowSession(session);
        }
        else if (IsResultShown)
        {
            var isClient = session.Role == MultiplayerRole.Client;
            ShowResult(world.Get<Match>(), world.Get<StepTime>().Seconds, isClient);
        }
    }

    private static StringSpan GetQuitText(MultiplayerRole role)
    {
        return role switch
        {
            MultiplayerRole.Host => "The match ends for everyone."u8,
            MultiplayerRole.Client => "The others play on."u8,
            _ => "The match starts over."u8
        };
    }

    private static StringSpan GetResetLabel(SettingsTab tab)
    {
        return tab switch
        {
            SettingsTab.Display => "Reset display to defaults"u8,
            SettingsTab.Audio => "Reset audio to defaults"u8,
            SettingsTab.Controls => "Reset controls to defaults"u8,
            SettingsTab.Accessibility => "Reset accessibility to defaults"u8,
            _ => "Reset gameplay to defaults"u8
        };
    }

    private static void ShowMapChoice(MapName mapName, ref PlayerInput playerInput)
    {
        var options = new GameUiMenuRowOptions { Hint = "Where you play."u8 };
        var name = mapName == MapName.Towers ? "Towers"u8 : "Hills"u8;
        if (GameUi.MenuChoice("Map"u8, name, options) != 0)
        {
            playerInput.ChooseMap(mapName == MapName.Towers ? MapName.Hills : MapName.Towers);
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

    private static void ShowControls(ref InputActions<PlayerAction> actions)
    {
        var runLeft = new GameUiMenuControlOptions
        {
            Hint = "Runs to the left."u8,
            FixedGamepadControl = "Left stick"u8,
            FixedGamepadHint = "Running is always on the left stick."u8
        };
        var runRight = new GameUiMenuControlOptions
        {
            Hint = "Runs to the right."u8,
            FixedGamepadControl = "Left stick"u8,
            FixedGamepadHint = "Running is always on the left stick."u8
        };
        var jump = new GameUiMenuControlOptions { Hint = "Jumps, when you're on the ground."u8 };
        var shoot = new GameUiMenuControlOptions { Hint = "Shoots where you aim, for as long as you hold it."u8 };
        GameUi.MenuControl(
            "Run left"u8,
            ref actions,
            PlayerAction.RunLeft,
            runLeft);
        GameUi.MenuControl(
            "Run right"u8,
            ref actions,
            PlayerAction.RunRight,
            runRight);
        GameUi.MenuControl(
            "Jump"u8,
            ref actions,
            PlayerAction.Jump,
            jump);
        GameUi.MenuControl(
            "Shoot"u8,
            ref actions,
            PlayerAction.Shoot,
            shoot);
    }

    private void Quit()
    {
        FailedChoice = GameUiMenusChoice.None;
        _isQuitWanted = true;
        _isRestartWanted = true;
    }

    private void ShowSession(MultiplayerSession session)
    {
        var isEnded = session.Status == MultiplayerStatus.Ended;
        var message = Memory.LocalStack.CreateStringBounded(MultiplayerFunctions.MostMessageBytes);
        MultiplayerFunctions.WriteMessage(session, message);
        var screenOptions = new GameUiScreenOptions { Kicker = message };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        GameUi.BeginScreen(isEnded ? "Match ended"u8 : "Joining"u8, screenOptions);
        message.Destroy();
        GameUi.BeginMenu(menuOptions);
        ShowQuitButton();
        GameUi.EndMenu();
        GameUi.EndScreen();
    }

    private void ShowFailedMatch()
    {
        var isHost = FailedChoice == GameUiMenusChoice.Host;
        var screenOptions = new GameUiScreenOptions
        {
            Kicker = isHost ? "Another program may be using its port"u8 : "This computer couldn't open a connection"u8
        };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        GameUi.BeginScreen(isHost ? "The match couldn't be hosted"u8 : "The match couldn't be joined"u8, screenOptions);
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
        bool isClient)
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
            Kicker = time,
            IsTitleLarge = true
        };
        var menuOptions = new GameUiMenuOptions { IsNarrow = true };
        GameUi.BeginScreen(match.Result == MatchResult.Won ? "You won"u8 : "You lost"u8, screenOptions);
        GameUi.BeginMenu(menuOptions);
        var playOptions = new GameUiMenuRowOptions { IsDisabled = isClient };
        var playLabel = isClient ? "Waiting for the host"u8 : "Play again"u8;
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
        ShowTab("Controls"u8, SettingsTab.Controls);
        ShowTab("Accessibility"u8, SettingsTab.Accessibility);
        GameUi.EndTabs();
        GameUi.BeginMenu();
        switch (_tab)
        {
            case SettingsTab.Gameplay:
                ShowMapChoice(world.Get<MapAssets>().Name, ref playerInput);
                break;
            case SettingsTab.Display:
                GameUi.MenuFullScreen();
                ShowHudScale(ref hudScale);
                GameUi.MenuSafeArea();
                GameUi.MenuFrameRate();
                break;
            case SettingsTab.Audio:
                var isVolumeChanged = GameUi.MenuVolume();
                GameUi.MenuMusicVolume();
                isVolumeChanged |= GameUi.MenuEffectsVolume();
                if (isVolumeChanged)
                {
                    world.Get<SoundQueue>().Play(volumeSound);
                }

                break;
            case SettingsTab.Controls:
                ShowControls(ref playerInput.Actions);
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
                playerInput.ChooseMap(MapName.Hills);
                break;
            case SettingsTab.Display:
                hudScale = HudScale.Default;
                HudScale.Write(hudScale);
                GameUi.ResetFullScreen();
                GameUi.ResetSafeArea();
                GameUi.ResetFrameRate();
                break;
            case SettingsTab.Audio:
                GameUi.ResetVolume();
                GameUi.ResetMusicVolume();
                GameUi.ResetEffectsVolume();
                break;
            case SettingsTab.Controls:
                PlayerInput.GetDefaultActions(out var defaults);
                GameUi.ResetControls(ref playerInput.Actions, defaults);
                break;
            case SettingsTab.Accessibility:
                GameUi.ResetReduceMotion();
                break;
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
