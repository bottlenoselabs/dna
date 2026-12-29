// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GameUiQuitDialogTests : IDisposable
{
    private const float ButtonY = 568;

    private int _width = 1920;
    private int _height = 1080;
    private bool _isEditorDialogShown;
    private GameUiMenus _menus;

    public GameUiQuitDialogTests()
    {
        LogMessages.Capture();
        ForgetQuit();
    }

    private static bool IsAsking => Ui.State.GameScreen.DialogId != 0 && Ui.State.GameScreen.IsQuitDialog;

    public void Dispose()
    {
        ForgetQuit();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void WhenAGameIsShown_ThenItAsksOnlyIfItIsAskedToQuitWithUnsavedWork(
        bool hasUnsavedWork,
        bool isAsked,
        bool isShown)
    {
        InitializeOrSkip();
        App.HasUnsavedWork = hasUnsavedWork;
        App.SharedState.IsQuitAsked = isAsked;

        Show();

        Assert.Equal(isShown, IsAsking);
        Assert.Equal(isShown, GameUi.IsScreenShown(ref Ui.State));
    }

    [Theory]
    [InlineData(GameUiMenusScreen.None, Key.Enter)]
    [InlineData(GameUiMenusScreen.None, Key.Escape)]
    [InlineData(GameUiMenusScreen.MainMenu, Key.Enter)]
    [InlineData(GameUiMenusScreen.Pause, Key.Enter)]
    [InlineData(GameUiMenusScreen.Pause, Key.Escape)]
    [InlineData(GameUiMenusScreen.Settings, Key.Escape)]
    public void GivenTheQuestion_WhenItIsCancelled_ThenTheGameGoesOnWhereItWas(GameUiMenusScreen screen, Key key)
    {
        InitializeOrSkip();
        Ask(screen);

        Press(key);
        Show();

        Assert.False(App.IsQuitAsked);
        Assert.False(App.SharedState.IsQuitting);
        Assert.False(IsAsking);
        Assert.Equal(screen, _menus.Screen);
    }

    [Theory]
    [InlineData(GameUiMenusScreen.None)]
    [InlineData(GameUiMenusScreen.MainMenu)]
    [InlineData(GameUiMenusScreen.Pause)]
    [InlineData(GameUiMenusScreen.Settings)]
    public void GivenTheQuestion_WhenQuitWithoutSavingIsChosen_ThenTheGameQuits(GameUiMenusScreen screen)
    {
        InitializeOrSkip();
        Ask(screen);

        Press(Key.RightArrow);
        Press(Key.Enter);

        Assert.True(App.SharedState.IsQuitting);
    }

    [Theory]
    [InlineData(GameUiMenusScreen.None, 1, 766, false)]
    [InlineData(GameUiMenusScreen.None, 2, 1154, true)]
    [InlineData(GameUiMenusScreen.Pause, 1, 766, false)]
    [InlineData(GameUiMenusScreen.Pause, 1, 1154, true)]
    [InlineData(GameUiMenusScreen.Pause, 2, 766, false)]
    [InlineData(GameUiMenusScreen.Pause, 2, 1154, true)]
    public void GivenTheQuestion_WhenAButtonIsClicked_ThenItIsAnswered(
        GameUiMenusScreen screen,
        int timesSmaller,
        float x,
        bool isQuitting)
    {
        InitializeOrSkip();
        _width /= timesSmaller;
        _height /= timesSmaller;
        Ask(screen);

        Click(new Vector2(x, ButtonY) / timesSmaller);

        Assert.False(IsAsking);
        Assert.Equal(isQuitting, App.SharedState.IsQuitting);
        Assert.Equal(isQuitting, App.IsQuitAsked);
    }

    [Fact]
    public void GivenAnotherGameDialog_WhenTheQuestionIsCancelled_ThenThatDialogIsBack()
    {
        InitializeOrSkip();
        _menus.IsAskingToQuit = true;
        Ask(GameUiMenusScreen.Pause);

        Press(Key.Escape);
        Show();

        Assert.False(App.IsQuitAsked);
        Assert.True(_menus.IsAskingToQuit);
        Assert.NotEqual(0U, Ui.State.GameScreen.DialogId);
        Assert.False(IsAsking);
    }

    [Fact]
    public void GivenAQuestionThatWasCancelledOnItsOtherButton_WhenItIsAskedAgain_ThenEnterCancels()
    {
        InitializeOrSkip();
        Ask(GameUiMenusScreen.None);
        Press(Key.RightArrow);
        Press(Key.Escape);

        Ask(GameUiMenusScreen.None);
        Press(Key.Enter);

        Assert.False(App.SharedState.IsQuitting);
        Assert.False(App.IsQuitAsked);
    }

    [Fact]
    public void GivenAnEditorsDialog_WhenItIsClosed_ThenTheQuestionIsAsked()
    {
        InitializeOrSkip();
        _isEditorDialogShown = true;
        Show();
        App.HasUnsavedWork = true;
        App.AskToQuit();
        Show();
        var wasAsking = IsAsking;

        _isEditorDialogShown = false;
        Show();
        Show();

        Assert.False(wasAsking);
        Assert.True(IsAsking);
    }

    [Fact]
    public void WhenTheQuestionIsShownInsideAGameScreen_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(_width, _height, 1);
        GameUi.BeginScreen("Game"u8);

        GameUi.QuitDialog("It's lost."u8);

        Assert.Contains("GameUi.QuitDialog goes outside", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static void ForgetQuit()
    {
        App.HasUnsavedWork = false;
        App.SharedState.IsQuitAsked = false;
        App.SharedState.IsQuitting = false;
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }

    private static void SendMouse(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private void Ask(GameUiMenusScreen screen)
    {
        _menus.Screen = screen;
        Show();
        App.HasUnsavedWork = true;
        App.AskToQuit();
        Show();
        Show();
        Assert.True(IsAsking);
    }

    private void Press(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        Assert.True(Ui.HandleEvent(inputEvent));
        Show();
    }

    private void Click(Vector2 position)
    {
        SendMouse(InputEventType.MouseMove, position);
        SendMouse(InputEventType.MouseButtonDown, position);
        SendMouse(InputEventType.MouseButtonUp, position);
        Show();
    }

    private void Show()
    {
        UiTestFrame.Begin(_width, _height, 1);
        if (_isEditorDialogShown)
        {
            var dialogOptions = new UiLayerOptions
            {
                Level = UiLayerLevel.Dialog,
                IsModal = true
            };
            Ui.BeginLayer(1, dialogOptions);
            Ui.EndLayer(new UiRectangle { Size = Ui.Size });
        }

        var options = new GameUiMenusOptions
        {
            Name = "Game"u8,
            QuitText = "It starts over."u8
        };
        if (GameUi.BeginMenus(ref _menus, options))
        {
            GameUi.BeginMenu();
            _ = GameUi.MenuButton("Setting"u8);
            _ = GameUi.EndMenus(ref _menus, "Reset"u8);
        }

        GameUi.QuitDialog("It's lost."u8);
    }
}
