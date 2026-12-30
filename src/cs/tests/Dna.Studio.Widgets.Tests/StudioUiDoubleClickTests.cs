// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiDoubleClickTests : IDisposable
{
    private const int Size = 256;
    private const long TicksInHalfASecond = TimeSpan.TicksPerSecond / 2;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(100, 60)
    };

    private static readonly StudioUiWindowOptions CornerWindowOptions = new()
    {
        Position = new Vector2(1, 1),
        Size = new Vector2(100, 60)
    };

    private static readonly Vector2 OnTheTitle = new(60, 24);
    private static readonly Vector2 OutsideTheWindow = new(200, 200);
    private static readonly Vector2 OnTheArrow = new(24, 24);
    private static readonly Vector2 InTheScreensCorner = new(2, 2);

    private static Vector2 _mousePosition;

    public StudioUiDoubleClickTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAnOpenWindow_WhenItsTitleIsClickedTwiceAndTwiceAgain_ThenItCollapsesAndOpens()
    {
        InitializeOrSkip();
        Assert.True(ShowWindow(StudioUiTestFrame.Time));

        Click(OnTheTitle);
        Assert.True(ShowWindow(StudioUiTestFrame.Time));
        Click(OnTheTitle);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
        Click(OnTheTitle);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
        Click(OnTheTitle);
        Assert.True(ShowWindow(StudioUiTestFrame.Time));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(TicksInHalfASecond, true)]
    [InlineData(TicksInHalfASecond + 1, false)]
    [InlineData(TimeSpan.TicksPerSecond, false)]
    public void GivenAClickOnATitle_WhenItIsClickedAgain_ThenItIsADoubleClickWithinHalfASecond(long ticksApart, bool isDoubleClick)
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        _ = ShowWindow(StudioUiTestFrame.Time);

        Click(OnTheTitle);

        Assert.Equal(!isDoubleClick, ShowWindow(TimeSpan.FromTicks(ticksApart)));
    }

    [Fact]
    public void GivenAClickOnATitle_WhenItIsClickedTwiceInOneFrameAndOnceAgain_ThenTheLastTwoAreADoubleClickToo()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        Click(OnTheTitle);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));

        Click(OnTheTitle);

        Assert.True(ShowWindow(StudioUiTestFrame.Time));
    }

    [Fact]
    public void GivenAClickElsewhereAndADoubleClickInOneFrame_WhenTheTitleIsClickedAgain_ThenItIsNotADoubleClick()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OutsideTheWindow);
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        Click(OnTheTitle);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));

        Click(OnTheTitle);

        Assert.False(ShowWindow(StudioUiTestFrame.Time));
    }

    [Fact]
    public void GivenADoubleClickOnATitle_WhenTheMouseStaysDown_ThenTheWindowStaysCollapsed()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        _ = ShowWindow(StudioUiTestFrame.Time);

        Press(MouseButton.Left);

        Assert.False(ShowWindow(StudioUiTestFrame.Time));
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
    }

    [Fact]
    public void GivenAPressBeforeTheUiStartedAgain_WhenItsFirstFrameBegins_ThenNothingIsPressed()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        StudioUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);

        _ = ShowWindow(StudioUiTestFrame.Time);

        Assert.False(Ui.State.IsPressed);
    }

    [Fact]
    public void GivenALongFrameBeforeAClick_WhenTheTitleIsClickedAgainSoon_ThenItIsADoubleClick()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        _ = ShowWindow(TimeSpan.FromSeconds(1));

        Click(OnTheTitle);

        Assert.False(ShowWindow(StudioUiTestFrame.Time));
    }

    [Fact]
    public void GivenAClickOnATitle_WhenItIsClickedAgainFramesLater_ThenTheTimeOfEveryFrameCounts()
    {
        InitializeOrSkip();
        var fifthOfASecond = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 5);
        _ = ShowWindow(fifthOfASecond);
        Click(OnTheTitle);
        _ = ShowWindow(fifthOfASecond);
        _ = ShowWindow(fifthOfASecond);
        _ = ShowWindow(fifthOfASecond);

        Click(OnTheTitle);

        Assert.True(ShowWindow(fifthOfASecond));
        Assert.Equal(5 * fifthOfASecond, Ui.State.Time);
    }

    [Fact]
    public void GivenAWindow_WhenItsTitleIsClickedTwiceInOneFrame_ThenItIsADoubleClick()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);

        Click(OnTheTitle);
        Click(OnTheTitle);

        Assert.False(ShowWindow(StudioUiTestFrame.Time));
    }

    [Theory]
    [InlineData(1, 4, 0, true)]
    [InlineData(1, 0, -4, true)]
    [InlineData(1, 5, 0, false)]
    [InlineData(1, 3, 3, false)]
    [InlineData(2, 8, 0, true)]
    [InlineData(2, 0, 9, false)]
    public void GivenAClickOnATitle_WhenItIsClickedAgain_ThenItIsADoubleClickWithinFourOfTheUisPixels(
        int scale,
        float pixelsRight,
        float pixelsDown,
        bool isDoubleClick)
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time, scale);
        Click(OnTheTitle * scale);
        _ = ShowWindow(StudioUiTestFrame.Time, scale);

        Click((OnTheTitle * scale) + new Vector2(pixelsRight, pixelsDown));

        Assert.Equal(!isDoubleClick, ShowWindow(StudioUiTestFrame.Time, scale));
    }

    [Fact]
    public void GivenAnOpenWindow_WhenItsArrowIsClickedTwice_ThenItOpensAgainWithoutItsTitleCollapsingIt()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);

        Click(OnTheArrow);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
        Click(OnTheArrow);
        Assert.True(ShowWindow(StudioUiTestFrame.Time));

        Move(OnTheArrow);
        Press(MouseButton.Left);
        Assert.True(ShowWindow(StudioUiTestFrame.Time));
        Release(MouseButton.Left);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
        Press(MouseButton.Left);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
        Release(MouseButton.Left);
        Assert.True(ShowWindow(StudioUiTestFrame.Time));
    }

    [Fact]
    public void GivenARightClickOnATitle_WhenItIsLeftClickedTwice_ThenOnlyTheLeftClicksAreADoubleClick()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Move(OnTheTitle);

        Press(MouseButton.Right);
        Release(MouseButton.Right);
        Assert.True(ShowWindow(StudioUiTestFrame.Time));
        Click(OnTheTitle);
        Assert.True(ShowWindow(StudioUiTestFrame.Time));
        Click(OnTheTitle);
        Assert.False(ShowWindow(StudioUiTestFrame.Time));
    }

    [Fact]
    public void GivenAUiThatJustStarted_WhenTheScreensCornerIsClicked_ThenTheFirstClickIsNotADoubleClick()
    {
        InitializeOrSkip();
        Assert.True(ShowWindow(CornerWindowOptions));

        Click(InTheScreensCorner);
        Assert.True(ShowWindow(CornerWindowOptions));
        Click(InTheScreensCorner);
        Assert.False(ShowWindow(CornerWindowOptions));
    }

    [Fact]
    public void GivenAClickBeforeTheUiStartedAgain_WhenTheTitleIsClicked_ThenItIsNotADoubleClick()
    {
        InitializeOrSkip();
        _ = ShowWindow(StudioUiTestFrame.Time);
        Click(OnTheTitle);
        _ = ShowWindow(StudioUiTestFrame.Time);
        StudioUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
        _ = ShowWindow(StudioUiTestFrame.Time);

        Click(OnTheTitle);

        Assert.True(ShowWindow(StudioUiTestFrame.Time));
        Assert.Equal(2 * StudioUiTestFrame.Time, Ui.State.Time);
    }

    private static bool ShowWindow(TimeSpan elapsedTime)
    {
        return ShowWindow(elapsedTime, 1);
    }

    private static bool ShowWindow(TimeSpan elapsedTime, int scale)
    {
        Ui.BeginFrame(
            Size,
            Size,
            scale,
            elapsedTime);
        StudioUi.BeginFrame();
        return ShowWindowInFrame(WindowOptions);
    }

    private static bool ShowWindow(in StudioUiWindowOptions options)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        return ShowWindowInFrame(options);
    }

    private static bool ShowWindowInFrame(in StudioUiWindowOptions options)
    {
        var isOpen = StudioUi.BeginWindow("Test"u8, options);
        if (isOpen)
        {
            StudioUi.EndWindow();
        }

        return isOpen;
    }

    private static void Click(Vector2 position)
    {
        Move(position);
        Press(MouseButton.Left);
        Release(MouseButton.Left);
    }

    private static void Move(Vector2 position)
    {
        _mousePosition = position;
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void Press(MouseButton button)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = button,
            MousePosition = _mousePosition
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void Release(MouseButton button)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseButtonUp,
            MouseButton = button,
            MousePosition = _mousePosition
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
