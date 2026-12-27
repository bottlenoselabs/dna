// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiGameMenuTests : IDisposable
{
    private const int Size = 512;
    private const int DialogIndex = 2;

    private static readonly Vector2 Outside = new(500, 500);

    private UiRectangle _play;
    private UiRectangle _quit;
    private bool _isShown = true;
    private bool _isContinueDisabled = true;
    private bool _isContinueClicked;
    private bool _isPlayClicked;
    private bool _isQuitClicked;
    private bool _hasDropdown;
    private bool _isDropdownOpen;

    public UiGameMenuTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAGameMenuOpens_ThenItIsInTheMiddleWithItsButtonsInAColumn()
    {
        InitializeOrSkip();

        Open();

        var centered = (new Vector2(Size) - Menu.Size) / 2;
        Assert.Equal(new Vector2(MathF.Floor(centered.X), MathF.Floor(centered.Y)), Menu.Position);
        Assert.Equal(_play.Position.X, _quit.Position.X);
        Assert.Equal(_play.Size, _quit.Size);
        Assert.True(_quit.Position.Y >= _play.Position.Y + _play.Size.Y);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGameMenuOpens_ThenEnterPressesItsFirstButtonThatIsNotDisabled()
    {
        InitializeOrSkip();
        Open();

        Press(Key.Enter);

        Assert.True(_isPlayClicked);
        Assert.False(_isContinueClicked);
        Assert.False(_isQuitClicked);
    }

    [Theory]
    [InlineData(Key.DownArrow)]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.Tab)]
    public void GivenAGameMenuWithTwoButtonsToPress_WhenFocusMoves_ThenEnterPressesTheOtherOne(Key key)
    {
        InitializeOrSkip();
        Open();

        Press(key);
        Press(Key.Enter);

        Assert.True(_isQuitClicked);
        Assert.False(_isPlayClicked);
    }

    [Fact]
    public void GivenAGameMenuWithThreeButtonsToPress_WhenUpIsPressed_ThenFocusGoesFromTheFirstToTheLast()
    {
        InitializeOrSkip();
        _isContinueDisabled = false;
        Open();

        Press(Key.UpArrow);
        Press(Key.Enter);

        Assert.True(_isQuitClicked);
        Assert.False(_isPlayClicked);
    }

    [Fact]
    public void GivenAGameMenuWithoutFocus_WhenDownIsPressed_ThenItsFirstButtonHasFocus()
    {
        InitializeOrSkip();
        Open();
        Press(Key.Escape);
        Click(Outside);
        Show();

        Press(Key.DownArrow);
        Press(Key.Enter);

        Assert.True(_isPlayClicked);
    }

    [Fact]
    public void GivenAGameMenu_WhenEscapeIsPressed_ThenItStaysAndTheGameGetsNoKey()
    {
        InitializeOrSkip();
        Open();

        Assert.True(Down(Key.Escape));
        Show();
        Show();

        Assert.False(Menu.IsHidden);
        Assert.True(Down(Key.Escape));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGameMenu_WhenOneOfItsButtonsIsClicked_ThenOnlyThatOneSaysSo()
    {
        InitializeOrSkip();
        Open();

        Click(_quit.Position + (_quit.Size / 2));
        Show();

        Assert.True(_isQuitClicked);
        Assert.False(_isPlayClicked);
    }

    [Fact]
    public void WhenAGameMenuOpensAndCloses_ThenTheUiTakesTheMouseAndTheKeysOnlyWhileItIsShown()
    {
        InitializeOrSkip();
        Open();

        Assert.True(Move(Outside));
        Assert.True(Down(Key.A));
        _isShown = false;
        Show();
        Show();
        Assert.False(Move(Outside));
        Assert.False(Down(Key.A));
        Assert.False(Down(Key.DownArrow));
    }

    [Fact]
    public void GivenAGameMenuInAFrame_WhenADialogBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        Show();
        var isOpen = true;

        Assert.False(Ui.BeginDialog("Dialog"u8, ref isOpen));

        Assert.Contains("show one at a time", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameMenuInAFrame_WhenAClosedDialogBegins_ThenItIsNotShown()
    {
        InitializeOrSkip();
        Show();
        var isOpen = false;

        Assert.False(Ui.BeginDialog("Dialog"u8, ref isOpen));

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGameMenuWithAFocusedDropdown_WhenDownIsPressed_ThenItOpens()
    {
        InitializeOrSkip();
        _hasDropdown = true;
        Open();
        Press(Key.UpArrow);
        Assert.False(_isDropdownOpen);

        Press(Key.DownArrow);
        Show();

        Assert.True(_isDropdownOpen);
    }

    [Fact]
    public void GivenAGameMenuInAFrame_WhenASecondOneBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        Show();

        Assert.False(Ui.BeginGameMenu("Second"u8));

        Assert.Contains("show one at a time", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAGameMenusButtonIsAddedOutsideOne_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Assert.False(Ui.GameMenuButton("Play"u8));

        Assert.Contains("Ui.GameMenuButton goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAGameMenuEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.EndGameMenu();

        Assert.Contains("Ui.EndGameMenu was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static ref UiWindow Menu => ref Ui.State.Windows[DialogIndex];

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }

    private static void Click(Vector2 position)
    {
        _ = Move(position);
        _ = Send(InputEventType.MouseButtonDown, position);
        _ = Send(InputEventType.MouseButtonUp, position);
    }

    private static bool Move(Vector2 position)
    {
        return Send(InputEventType.MouseMove, position);
    }

    private static bool Send(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private void Press(Key key)
    {
        Assert.True(Down(key));
        Show();
    }

    private void Open()
    {
        Show();
        Assert.True(Menu.IsHidden);
        Show();
        Assert.False(Menu.IsHidden);
    }

    private void Show()
    {
        UiTestFrame.Begin(Size, Size, 1);
        if (!_isShown)
        {
            return;
        }

        Assert.True(Ui.BeginGameMenu("Game"u8));
        var continueOptions = new UiButtonOptions { IsDisabled = _isContinueDisabled };
        _isContinueClicked = Ui.GameMenuButton("Continue"u8, continueOptions);
        _isPlayClicked = Ui.GameMenuButton("Play"u8);
        _play = Ui.State.WindowLayout.LastItem.Rectangle;
        _isQuitClicked = Ui.GameMenuButton("Quit"u8);
        _quit = Ui.State.WindowLayout.LastItem.Rectangle;
        if (_hasDropdown)
        {
            _isDropdownOpen = Ui.BeginDropdown("Size"u8, "Small"u8);
            if (_isDropdownOpen)
            {
                _ = Ui.DropdownOption("Small"u8, true);
                Ui.EndDropdown();
            }
        }

        Ui.EndGameMenu();
    }
}
