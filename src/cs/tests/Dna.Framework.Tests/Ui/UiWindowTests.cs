// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiWindowTests : IDisposable
{
    private const int Size = 512;
    private const int FirstWindowIndex = 4;
    private const float ButtonInset = 14;
    private const float ButtonRoom = 24;
    private const string LongTitle = "A window with quite a long title";

    private static readonly UiWindowOptions FixedOptions = new()
    {
        Position = new Vector2(10, 40),
        Size = new Vector2(200, 200)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private bool _isOpen = true;
    private bool _isShown;

    public UiWindowTests()
    {
        LogMessages.Capture();
    }

    private static ref UiWindow Window => ref Ui.State.Windows[FirstWindowIndex];

    private static Vector2 CloseButton => Window.Position + new Vector2(Window.Size.X - ButtonInset, ButtonInset);

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAWindow_WhenItsCloseButtonIsClicked_ThenItCloses()
    {
        InitializeOrSkip();
        Show();

        Press(CloseButton);
        Show();
        Assert.True(_isOpen);
        Release(CloseButton);
        Show();

        Assert.False(_isOpen);
        Show();
        Assert.False(_isShown);
        Assert.False(Move(CloseButton));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACollapsedWindow_WhenItsCloseButtonIsClicked_ThenItClosesAndStaysCollapsed()
    {
        InitializeOrSkip();
        Show();
        Window.IsCollapsed = true;
        Show();
        Assert.False(_isShown);

        Click(CloseButton);

        Assert.False(_isOpen);
        Assert.True(Window.IsCollapsed);
    }

    [Fact]
    public void GivenAWindow_WhenItsCloseButtonIsDragged_ThenItStaysOpenAndDoesNotMove()
    {
        InitializeOrSkip();
        Show();
        var position = Window.Position;

        Press(CloseButton);
        Show();
        _ = Move(Outside);
        Show();
        Release(Outside);
        Show();

        Assert.True(_isOpen);
        Assert.Equal(position, Window.Position);
    }

    [Fact]
    public void GivenAWindow_WhenTabGoesPastItsTitleAndEnterIsPressed_ThenItCloses()
    {
        InitializeOrSkip();
        Show();

        Down(Key.Tab);
        Show();
        Down(Key.Tab);
        Show();
        Down(Key.Enter);
        Show();

        Assert.False(_isOpen);
    }

    [Fact]
    public void GivenAWindowWithoutACloseButton_WhenTheButtonsPlaceIsClicked_ThenItStaysOpen()
    {
        InitializeOrSkip();
        ShowWithoutACloseButton();

        Press(CloseButton);
        ShowWithoutACloseButton();
        Release(CloseButton);
        ShowWithoutACloseButton();

        Assert.True(_isShown);
    }

    [Fact]
    public void GivenAWindowWithoutACloseButton_WhenTabGoesPastItsTitleAndEnterIsPressed_ThenItCollapses()
    {
        InitializeOrSkip();
        ShowWithoutACloseButton();

        Down(Key.Tab);
        ShowWithoutACloseButton();
        Down(Key.Tab);
        ShowWithoutACloseButton();
        Down(Key.Enter);
        ShowWithoutACloseButton();

        Assert.True(Window.IsCollapsed);
    }

    [Fact]
    public void GivenAClosedWindow_WhenItIsOpenedAgain_ThenItIsWhereItWasAndOnTop()
    {
        InitializeOrSkip();
        Show();
        Window.WantedPosition = new Vector2(60, 70);
        ShowWithAnother();
        _isOpen = false;
        ShowWithAnother();
        Assert.True(Window.Order < Ui.State.Windows[FirstWindowIndex + 1].Order);

        _isOpen = true;
        ShowWithAnother();

        Assert.True(_isShown);
        Assert.Equal(new Vector2(60, 70), Window.Position);
        Assert.True(Window.Order > Ui.State.Windows[FirstWindowIndex + 1].Order);
    }

    [Fact]
    public void GivenAWindowThatFitsItsTitle_WhenItHasACloseButton_ThenItHasRoomForTheButton()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        ShowFitted(true);
        var closable = Window.TitleWidth;
        UiTestFrame.Begin(Size, Size, 1);
        ShowFitted(false);

        Assert.Equal(Window.TitleWidth + ButtonRoom, closable);
    }

    [Fact]
    public void GivenAWindow_WhenANewOneIsShown_ThenTheTitleOfTheOneBeforeStaysInView()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("First"u8, default));
        Ui.EndWindow();

        Assert.True(Ui.BeginWindow("Second"u8, default));
        Ui.EndWindow();

        var step = Ui.State.Windows[FirstWindowIndex + 1].Position - Window.Position;
        Assert.Equal(new Vector2(UiSizes.HeaderHeight), step);
    }

    [Fact]
    public void GivenAsManyWindowsAsTheUiHolds_WhenOneMoreIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        for (var i = 0; i < Ui.MaximumWindowCount; i++)
        {
            Assert.True(Ui.BeginWindow([(byte)('A' + i)], FixedOptions));
            Ui.EndWindow();
        }

        Assert.Empty(LogMessages.Messages);

        Assert.False(Ui.BeginWindow("One more"u8, FixedOptions));

        Assert.Contains("as many as it can hold", LogMessages.Messages[^1], StringComparison.Ordinal);
    }

    private static void ShowFitted(bool isClosable)
    {
        var title = System.Text.Encoding.UTF8.GetBytes(LongTitle);
        var isOpen = true;
        var isShown = isClosable ? Ui.BeginWindow(title, ref isOpen, default) : Ui.BeginWindow(title, default);
        Assert.True(isShown);
        Ui.EndWindow();
    }

    private void Show()
    {
        UiTestFrame.Begin(Size, Size, 1);
        ShowClosable();
    }

    private void ShowWithAnother()
    {
        UiTestFrame.Begin(Size, Size, 1);
        ShowClosable();
        Assert.True(Ui.BeginWindow("Another"u8, FixedOptions));
        Ui.EndWindow();
    }

    private void ShowClosable()
    {
        _isShown = Ui.BeginWindow(
            "Test"u8,
            ref _isOpen,
            FixedOptions);
        if (_isShown)
        {
            Ui.EndWindow();
        }
    }

    private void ShowWithoutACloseButton()
    {
        UiTestFrame.Begin(Size, Size, 1);
        _isShown = Ui.BeginWindow("Test"u8, FixedOptions);
        if (_isShown)
        {
            Ui.EndWindow();
        }
    }

    private void Click(Vector2 position)
    {
        Press(position);
        Show();
        Release(position);
        Show();
    }

    private static bool Move(Vector2 position)
    {
        return Handle(InputEventType.MouseMove, position);
    }

    private static void Press(Vector2 position)
    {
        _ = Move(position);
        _ = Handle(InputEventType.MouseButtonDown, position);
    }

    private static void Release(Vector2 position)
    {
        _ = Handle(InputEventType.MouseButtonUp, position);
    }

    private static bool Handle(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static void Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = Outside
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
