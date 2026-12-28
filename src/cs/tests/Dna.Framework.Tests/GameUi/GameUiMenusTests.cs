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
    private bool _isReset;

    public GameUiMenusTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        var messages = LogMessages.Messages.ToArray();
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
    public void GivenTheTitle_WhenPlayIsPressed_ThenTheGameStarts()
    {
        InitializeOrSkip();
        ShowTitle();

        Press(Key.Enter);

        Assert.False(_menus.IsShown);
        Assert.True(_menus.IsGameStarted);
        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
    }

    [Theory]
    [InlineData(GameUiMenusScreen.None)]
    [InlineData(GameUiMenusScreen.Title)]
    [InlineData(GameUiMenusScreen.Pause)]
    [InlineData(GameUiMenusScreen.Settings)]
    public void WhenAnyScreenIsShown_ThenTheVersionEndsAtTheSafeAreasCorner(GameUiMenusScreen screen)
    {
        InitializeOrSkip();
        _menus.Screen = screen;

        Show();

        Assert.True(IsDrawnUpTo(new Vector2(Width - 96, Height - 54)));
    }

    [Fact]
    public void GivenASmallerSafeArea_WhenTheTitleIsShown_ThenTheVersionEndsAtItsCorner()
    {
        InitializeOrSkip();
        GameUi.SafeAreaPercent = 80;

        ShowTitle();

        Assert.True(IsDrawnUpTo(new Vector2(Width - 192, Height - 108)));
        Assert.False(IsDrawnUpTo(new Vector2(Width - 96, Height - 54)));
    }

    [Fact]
    public void GivenTheTitle_WhenTheGameIsPaused_ThenTheTitleStays()
    {
        InitializeOrSkip();
        ShowTitle();

        _menus.Pause();

        Assert.Equal(GameUiMenusScreen.Title, _menus.Screen);
    }

    [Fact]
    public void GivenTheTitle_WhenQuitIsPressed_ThenItQuitsAtOnce()
    {
        InitializeOrSkip();
        ShowTitle();
        Press(Key.UpArrow);

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.QuitToDesktop, _menus.Choice);
    }

    [Theory]
    [InlineData(false, GameUiMenusScreen.Title)]
    [InlineData(true, GameUiMenusScreen.Pause)]
    public void GivenTheSettings_WhenThePlayerGoesBack_ThenTheScreenBeforeThemIsShown(bool isStarted, GameUiMenusScreen screen)
    {
        InitializeOrSkip();
        ShowTitleOrPause(isStarted);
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
        ShowTitleOrPause(true);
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
        ShowTitleOrPause(true);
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
        ShowTitleOrPause(true);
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
        ShowTitle();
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
        ShowTitleOrPause(true);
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
        ShowTitleOrPause(true);

        Press(key);

        Assert.False(_menus.IsShown);
        Assert.True(_menus.IsGameStarted);
    }

    [Theory]
    [InlineData(false, GameUiMenusChoice.QuitToTitle, GameUiMenusScreen.Title)]
    [InlineData(true, GameUiMenusChoice.QuitToDesktop, GameUiMenusScreen.Pause)]
    public void GivenThePause_WhenQuitIsConfirmed_ThenTheChoiceLastsAFrame(
        bool quitsToDesktop,
        GameUiMenusChoice choice,
        GameUiMenusScreen screen)
    {
        InitializeOrSkip();
        _quitsToDesktop = quitsToDesktop;
        ShowTitleOrPause(true);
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
        ShowTitleOrPause(true);
        AskToQuit();

        Press(Key.Enter);

        Assert.Equal(GameUiMenusChoice.None, _menus.Choice);
        Assert.Equal(GameUiMenusScreen.Pause, _menus.Screen);
    }

    [Fact]
    public void GivenAGameThatIsPlayed_WhenItQuitsToTheTitle_ThenTheTitleIsShownAndNoGameIsStarted()
    {
        var menus = GameUiMenus.Create();
        Assert.True(menus.IsGameStarted);

        menus.QuitToTitle();

        Assert.Equal(GameUiMenusScreen.Title, menus.Screen);
        Assert.False(menus.IsGameStarted);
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

    private static bool IsDrawnUpTo(Vector2 corner)
    {
        foreach (ref readonly var quad in Ui.State.Quads)
        {
            var fromCorner = corner - quad.BottomRight;
            if (fromCorner.X is >= -2 and <= 4 && fromCorner.Y is >= -2 and <= 16)
            {
                return true;
            }
        }

        return false;
    }

    private void ShowTitle()
    {
        _menus.Screen = GameUiMenusScreen.Title;
        Show();
    }

    private void ShowTitleOrPause(bool isStarted)
    {
        ShowTitle();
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
        ShowTitle();
        Press(Key.DownArrow);
        Press(Key.Enter);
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
            QuitsToDesktop = _quitsToDesktop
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
