// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[CollectionDefinition(nameof(GpuDevice), DisableParallelization = true)]
[Collection(nameof(GpuDevice))]
public sealed class StudioUiWindowTests : IDisposable
{
    private const int Size = 512;
    private const int FirstWindowIndex = StudioUi.FixedWindowCount;
    private const float ButtonInset = 14;
    private const float ButtonRoom = 24;
    private const string LongTitle = "A window with quite a long title";

    private static readonly StudioUiWindowOptions FixedOptions = new()
    {
        Position = new Vector2(10, 40),
        Size = new Vector2(200, 200)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private bool _isOpen = true;
    private bool _isShown;

    public StudioUiWindowTests()
    {
        LogMessages.Capture();
    }

    private static ref StudioUiWindow Window => ref StudioUi.State.Windows[FirstWindowIndex];

    private static Vector2 CloseButton => Window.Position + new Vector2(Window.Size.X - ButtonInset, ButtonInset);

    public void Dispose()
    {
        StudioUi.Shutdown();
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

        _isOpen = true;
        ShowWithAnother();

        Assert.True(_isShown);
        Assert.Equal(new Vector2(60, 70), Window.Position);
        Assert.True(StudioUiTestFrame.GetLayer(Window.Id).Order > StudioUiTestFrame.GetLayer(StudioUi.State.Windows[FirstWindowIndex + 1].Id).Order);
    }

    [Fact]
    public void GivenAWindowThatFitsItsTitle_WhenItHasACloseButton_ThenItHasRoomForTheButton()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        ShowFitted(true);
        var closable = Window.TitleWidth;
        StudioUiTestFrame.Begin(Size, Size, 1);
        ShowFitted(false);

        Assert.Equal(Window.TitleWidth + ButtonRoom, closable);
    }

    [Fact]
    public void GivenAWindow_WhenANewOneIsShown_ThenTheTitleOfTheOneBeforeStaysInView()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("First"u8, default));
        StudioUi.EndWindow();

        Assert.True(StudioUi.BeginWindow("Second"u8, default));
        StudioUi.EndWindow();

        var step = StudioUi.State.Windows[FirstWindowIndex + 1].Position - Window.Position;
        Assert.Equal(new Vector2(UiSizes.HeaderHeight), step);
    }

    [Fact]
    public void GivenAsManyWindowsAsTheUiHolds_WhenOneMoreIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Span<byte> title = stackalloc byte[1];
        for (var i = 0; i < StudioUi.MaximumWindowCount; i++)
        {
            title[0] = (byte)('A' + i);
            Assert.True(StudioUi.BeginWindow(title, FixedOptions));
            StudioUi.EndWindow();
        }

        Assert.Empty(LogMessages.Messages);

        Assert.False(StudioUi.BeginWindow("One more"u8, FixedOptions));

        Assert.Contains("as many as it can hold", LogMessages.Messages[^1], StringComparison.Ordinal);
    }

    private static void ShowFitted(bool isClosable)
    {
        var title = System.Text.Encoding.UTF8.GetBytes(LongTitle);
        var isOpen = true;
        var isShown = isClosable ? StudioUi.BeginWindow(title, ref isOpen, default) : StudioUi.BeginWindow(title, default);
        Assert.True(isShown);
        StudioUi.EndWindow();
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        ShowClosable();
    }

    private void ShowWithAnother()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        ShowClosable();
        Assert.True(StudioUi.BeginWindow("Another"u8, FixedOptions));
        StudioUi.EndWindow();
    }

    private void ShowClosable()
    {
        _isShown = StudioUi.BeginWindow(
            "Test"u8,
            ref _isOpen,
            FixedOptions);
        if (_isShown)
        {
            StudioUi.EndWindow();
        }
    }

    private void ShowWithoutACloseButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        _isShown = StudioUi.BeginWindow("Test"u8, FixedOptions);
        if (_isShown)
        {
            StudioUi.EndWindow();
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
        Assert.False(StudioUi.Initialize().IsError);
    }
}
