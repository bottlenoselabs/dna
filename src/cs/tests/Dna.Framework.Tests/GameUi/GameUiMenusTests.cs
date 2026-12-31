// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GameUiMenusTests : IDisposable
{
    private const int Width = 1920;
    private const int Height = 1080;

    private GameUiMenus _menus;
    private bool _quitsToDesktop;
    private bool _hasMultiplayer;
    private ushort _hostPort;
    private bool _isReset;

    public GameUiMenusTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        var messages = LogMessages.Messages.ToArray();
        App.SharedState.IsRecordingOrReplaying = false;
        GameUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
        Assert.Empty(messages);
    }

    [Fact]
    public void WhenTheMenusAreTheDefault_ThenTheGameIsPlayed()
    {
        InitializeOrSkip();

        Show();

        Assert.False(_menus.IsShown);
        Assert.False(Down(Key.Enter));
    }

    [Fact]
    public void GivenTheMainMenu_WhenPlayIsPressed_ThenTheGameStarts()
    {
        InitializeOrSkip();
        ShowMainMenu();

        Press(Key.Enter);

        Assert.False(_menus.IsShown);
        Assert.True(_menus.IsGameStarted);
        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
    }

    [Theory]
    [InlineData(GameUiMenusScreen.None)]
    [InlineData(GameUiMenusScreen.MainMenu)]
    [InlineData(GameUiMenusScreen.Pause)]
    [InlineData(GameUiMenusScreen.Settings)]
    [InlineData(GameUiMenusScreen.Join)]
    public void WhenAnyScreenIsShown_ThenTheVersionEndsAtTheSafeAreasCorner(GameUiMenusScreen screen)
    {
        InitializeOrSkip();
        _menus.Screen = screen;

        Show();

        Assert.True(IsDrawnUpTo(new Vector2(Width - 96, Height - 54)));
    }

    [Fact]
    public void GivenASmallerSafeArea_WhenTheMainMenuIsShown_ThenTheVersionEndsAtItsCorner()
    {
        InitializeOrSkip();
        GameUi.SafeAreaPercent = 80;

        ShowMainMenu();

        Assert.True(IsDrawnUpTo(new Vector2(Width - 192, Height - 108)));
        Assert.False(IsDrawnUpTo(new Vector2(Width - 96, Height - 54)));
    }

    [Fact]
    public void GivenTheMainMenu_WhenTheGameIsPaused_ThenTheMainMenuStays()
    {
        InitializeOrSkip();
        ShowMainMenu();

        _menus.Pause();

        Assert.Equal(GameUiMenusScreen.MainMenu, _menus.Screen);
    }

    [Fact]
    public void GivenTheMainMenu_WhenQuitIsPressed_ThenItQuitsAtOnce()
    {
        InitializeOrSkip();
        ShowMainMenu();
        Press(Key.UpArrow);

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.QuitToDesktop, _menus.Choice);
    }

    [Theory]
    [InlineData(false, GameUiMenusScreen.MainMenu)]
    [InlineData(true, GameUiMenusScreen.Pause)]
    public void GivenTheSettings_WhenThePlayerGoesBack_ThenTheScreenBeforeThemIsShown(bool isStarted, GameUiMenusScreen screen)
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(isStarted);
        Press(Key.DownArrow);
        Press(Key.Enter);
        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
        Show();

        Press(Key.Escape);

        Assert.Equal(screen, _menus.Screen);
    }

    [Fact]
    public void GivenTheSettings_WhenAResetIsConfirmed_ThenItLastsAFrame()
    {
        InitializeOrSkip();
        ShowSettings();
        AskToReset();
        Press(Key.RightArrow);

        Press(Key.Enter);

        Assert.True(_isReset);
        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
        Show();
        Assert.False(_isReset);
    }

    [Fact]
    public void GivenTheSettings_WhenAResetIsCancelled_ThenNothingIsReset()
    {
        InitializeOrSkip();
        ShowSettings();
        AskToReset();

        Press(Key.Enter);

        Assert.False(_isReset);
        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
    }

    [Fact]
    public void GivenTheSettings_WhenThePlayerAsksToResetAndGoesBackInOneFrame_ThenOnlyTheQuestionIsShown()
    {
        InitializeOrSkip();
        ShowSettings();
        Press(Key.UpArrow);
        Assert.True(Down(Key.Enter));

        Press(Key.Escape);

        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
        Assert.True(_menus.IsAskingToReset);
        Show();
        Assert.True(_menus.IsAskingToReset);
    }

    [Fact]
    public void GivenThePause_WhenThePlayerAsksToQuitAndGoesBackInOneFrame_ThenOnlyTheQuestionIsShown()
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(true);
        Press(Key.UpArrow);
        Assert.True(Down(Key.Enter));

        Press(Key.Escape);

        Assert.Equal(GameUiMenusScreen.Pause, _menus.Screen);
        Assert.True(_menus.IsAskingToQuit);
    }

    [Fact]
    public void GivenThePause_WhenSettingsAndEscapeArePressedInOneFrame_ThenTheSettingsAreShown()
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(true);
        Press(Key.DownArrow);
        Assert.True(Down(Key.Enter));

        Press(Key.Escape);

        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
        Show();
        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
    }

    [Fact]
    public void GivenTheQuitQuestion_WhenItIsConfirmedAndCancelledInOneFrame_ThenItIsCancelledAndThePauseStays()
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(true);
        AskToQuit();
        Press(Key.RightArrow);
        Assert.True(Down(Key.Enter));

        Press(Key.Escape);

        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
        Assert.Equal(GameUiMenusScreen.Pause, _menus.Screen);
        Assert.False(_menus.IsAskingToQuit);
        Show();
        Assert.Equal(GameUiMenusScreen.Pause, _menus.Screen);
    }

    [Fact]
    public void GivenAScreenThatWasNotDrawnYet_WhenEscapeIsPressed_ThenItStays()
    {
        InitializeOrSkip();
        ShowMainMenu();
        Press(Key.DownArrow);
        Press(Key.Enter);

        Press(Key.Escape);

        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
    }

    [Fact]
    public void GivenDefaultMenus_WhenThePlayerGoesBackFromTheSettings_ThenTheGameIsPaused()
    {
        InitializeOrSkip();
        _menus.Pause();
        Show();
        Press(Key.DownArrow);
        Press(Key.Enter);
        Show();

        Press(Key.Escape);

        Assert.Equal(GameUiMenusScreen.Pause, _menus.Screen);
    }

    [Fact]
    public void GivenAGameThatWasQuit_WhenTheNextOneIsPaused_ThenResumeHasFocus()
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(true);
        AskToQuit();
        Press(Key.RightArrow);
        Press(Key.Enter);
        Assert.False(_menus.IsGameStarted);
        Show();
        Press(Key.Enter);
        _menus.Pause();
        Show();

        Press(Key.Enter);

        Assert.False(_menus.IsShown);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Escape)]
    public void GivenThePause_WhenItIsResumed_ThenTheGameIsPlayed(Key key)
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(true);

        Press(key);

        Assert.False(_menus.IsShown);
        Assert.True(_menus.IsGameStarted);
    }

    [Theory]
    [InlineData(false, GameUiMenusChoice.QuitToMainMenu, GameUiMenusScreen.MainMenu)]
    [InlineData(true, GameUiMenusChoice.QuitToDesktop, GameUiMenusScreen.Pause)]
    public void GivenThePause_WhenQuitIsConfirmed_ThenTheChoiceLastsAFrame(
        bool quitsToDesktop,
        GameUiMenusChoice choice,
        GameUiMenusScreen screen)
    {
        InitializeOrSkip();
        _quitsToDesktop = quitsToDesktop;
        ShowMainMenuOrPause(true);
        AskToQuit();
        Press(Key.RightArrow);

        Press(Key.Enter);

        Assert.Equal(choice, _menus.Choice);
        Assert.Equal(screen, _menus.Screen);
        Show();
        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
    }

    [Fact]
    public void GivenThePause_WhenQuitIsCancelled_ThenItStaysPaused()
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(true);
        AskToQuit();

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
        Assert.Equal(GameUiMenusScreen.Pause, _menus.Screen);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void GivenAGameWithoutAWindow_WhenItStarts_ThenOnlyDnaStudioShowsItsMainMenu(
        bool isShownInStudio,
        bool isReplaying,
        bool isMainMenuShown)
    {
        Display.Settings.IsShownInStudio = isShownInStudio;
        App.SharedState.IsRecordingOrReplaying = isReplaying;

        var menus = GameUiMenus.Create();
        var isPlayerDataKept = App.IsPlayerDataKept;

        Display.Settings.IsShownInStudio = false;
        App.SharedState.IsRecordingOrReplaying = false;
        Assert.Equal(isMainMenuShown, menus.IsShown);
        Assert.Equal(isMainMenuShown, isPlayerDataKept);
    }

    [Fact]
    public void GivenAGameThatIsPlayed_WhenItQuitsToTheMainMenu_ThenTheMainMenuIsShownAndNoGameIsStarted()
    {
        var menus = GameUiMenus.Create();
        Assert.True(menus.IsGameStarted);

        menus.QuitToMainMenu();

        Assert.Equal(GameUiMenusScreen.MainMenu, menus.Screen);
        Assert.False(menus.IsGameStarted);
    }

    [Fact]
    public void GivenAGameWithMultiplayer_WhenHostAMatchIsPressed_ThenTheGameStartsAndTheChoiceLastsAFrame()
    {
        InitializeOrSkip();
        _hasMultiplayer = true;
        ShowMainMenu();
        Press(Key.DownArrow);

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.Host, _menus.Choice);
        Assert.False(_menus.IsShown);
        Assert.True(_menus.IsGameStarted);
        Show();
        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
    }

    [Fact]
    public void GivenAGameWithMultiplayer_WhenPlayIsPressed_ThenNoMatchIsHosted()
    {
        InitializeOrSkip();
        _hasMultiplayer = true;
        ShowMainMenu();

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
        Assert.True(_menus.IsGameStarted);
    }

    [Fact]
    public void GivenARecording_WhenThePlayerMovesDownFromPlay_ThenHostingAndJoiningAreSkipped()
    {
        InitializeOrSkip();
        _hasMultiplayer = true;
        App.SharedState.IsRecordingOrReplaying = true;
        ShowMainMenu();
        Press(Key.DownArrow);

        Press(Key.Enter);

        Assert.Equal(GameUiMenusScreen.Settings, _menus.Screen);
        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
    }

    [Theory]
    [InlineData("192.168.1.20", 36210)]
    [InlineData("192.168.1.20:4000", 4000)]
    [InlineData(" 192.168.1.20 ", 36210)]
    public void GivenAnAddress_WhenEnterIsPressed_ThenTheGameStartsAndTheChoiceLastsAFrame(string address, int port)
    {
        InitializeOrSkip();
        ShowJoin();
        Type(address);

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.Join, _menus.Choice);
        Assert.Equal(GetHost(port), _menus.HostToJoin);
        Assert.False(_menus.IsShown);
        Assert.True(_menus.IsGameStarted);
        Show();
        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
    }

    [Fact]
    public void GivenAnAddress_WhenJoinIsPressed_ThenTheChoiceIsToJoinItsHost()
    {
        InitializeOrSkip();
        ShowJoin();
        Type("192.168.1.20");
        Press(Key.DownArrow);

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.Join, _menus.Choice);
        Assert.Equal(GetHost(MultiplayerSession.DefaultPort), _menus.HostToJoin);
    }

    [Theory]
    [InlineData("")]
    [InlineData("192.168.1")]
    [InlineData("192.168.1.20:")]
    public void GivenTextThatIsNotAnAddress_WhenEnterAndJoinArePressed_ThenNothingIsChosen(string text)
    {
        InitializeOrSkip();
        ShowJoin();
        Type(text);
        Press(Key.Enter);
        Press(Key.DownArrow);

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
        Assert.Equal(GameUiMenusScreen.Join, _menus.Screen);
    }

    [Fact]
    public void GivenAnAddress_WhenThePlayerGoesBackAndReturns_ThenItIsKept()
    {
        InitializeOrSkip();
        ShowJoin();
        Type("192.168.1.20");
        Press(Key.Escape);
        Assert.Equal(GameUiMenusScreen.MainMenu, _menus.Screen);
        Show();
        Press(Key.Enter);
        Show();

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.Join, _menus.Choice);
    }

    [Fact]
    public void GivenAHost_WhenTheGameIsPaused_ThenThePortIsShown()
    {
        InitializeOrSkip();
        ShowMainMenuOrPause(true);
        var quadCount = Ui.State.Shapes.Count;
        _hostPort = 36210;

        Show();

        Assert.Equal(quadCount + "Hostingonport36210".Length - "Game".Length, Ui.State.Shapes.Count);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static NetworkAddress GetHost(int port)
    {
        Assert.True(NetworkAddress.TryParse("192.168.1.20"u8, (ushort)port, out var host));
        return host;
    }

    private static bool IsDrawnUpTo(Vector2 corner)
    {
        foreach (ref readonly var quad in Ui.State.Shapes.Items)
        {
            var fromCorner = corner - quad.BottomRight;
            if (fromCorner.X is >= -2 and <= 4 && fromCorner.Y is >= -2 and <= 16)
            {
                return true;
            }
        }

        return false;
    }

    private void ShowMainMenu()
    {
        _menus.Screen = GameUiMenusScreen.MainMenu;
        Show();
    }

    private void ShowMainMenuOrPause(bool isStarted)
    {
        ShowMainMenu();
        if (!isStarted)
        {
            return;
        }

        Press(Key.Enter);
        _menus.Pause();
        Show();
    }

    private void ShowSettings()
    {
        ShowMainMenu();
        Press(Key.DownArrow);
        Press(Key.Enter);
        Show();
    }

    private void ShowJoin()
    {
        _hasMultiplayer = true;
        ShowMainMenu();
        Press(Key.DownArrow);
        Press(Key.DownArrow);
        Press(Key.Enter);
        Show();
        Assert.Equal(GameUiMenusScreen.Join, _menus.Screen);
    }

    private void Type(string text)
    {
        UiTestFrame.Type(text);
        Show();
    }

    private void AskToReset()
    {
        Press(Key.UpArrow);
        Press(Key.Enter);
        Show();
    }

    private void AskToQuit()
    {
        Press(Key.UpArrow);
        Press(Key.Enter);
        Show();
    }

    private void Press(Key key)
    {
        Assert.True(Down(key));
        Show();
    }

    private void Show()
    {
        UiTestFrame.Begin(Width, Height, 1);
        var options = new GameUiMenusOptions
        {
            Name = "Game"u8,
            Version = "0.1.0"u8,
            QuitText = "It starts over."u8,
            QuitsToDesktop = _quitsToDesktop,
            HasMultiplayer = _hasMultiplayer,
            HostPort = _hostPort
        };
        if (!GameUi.BeginMenus(ref _menus, options))
        {
            return;
        }

        GameUi.BeginMenu();
        _ = GameUi.MenuButton("Setting"u8);
        _isReset = GameUi.EndMenus(ref _menus, "Reset"u8);
    }
}
