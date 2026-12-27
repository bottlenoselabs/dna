// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiToolbarTests : IDisposable
{
    private const int Size = 512;
    private const int MenuBarIndex = 1;
    private const int ToolbarIndex = 3;
    private const int FirstWindowIndex = 4;
    private const float ScreenMargin = 16;

    private UiRectangle _first;
    private UiRectangle _second;
    private UiRectangle _third;
    private bool _isFirstClicked;
    private bool _hasMenuBar = true;
    private bool _hasToolbar = true;

    public UiToolbarTests()
    {
        LogMessages.Capture();
    }

    private static ref UiWindow Window => ref Ui.State.Windows[FirstWindowIndex];

    public void Dispose()
    {
        Ui.Settings = UiSettings.CreateDefault();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAMenuBar_WhenAToolbarIsShown_ThenItsWidgetsAreInARowInTheMiddleUnderTheMenuBar()
    {
        InitializeOrSkip();
        Show();
        Assert.True(Ui.State.Windows[ToolbarIndex].IsHidden);
        Show();

        Assert.False(Ui.State.Windows[ToolbarIndex].IsHidden);
        Assert.Equal(_first.Position.Y, _second.Position.Y);
        Assert.Equal(_second.Position.Y, _third.Position.Y);
        Assert.Equal(_first.Position.X + _first.Size.X + UiSizes.Space2, _second.Position.X);
        Assert.Equal(_second.Position.X + _second.Size.X + (UiSizes.Space2 * 2) + UiSizes.BorderWidth, _third.Position.X);
        var left = _first.Position.X;
        var right = Size - _third.Position.X - _third.Size.X;
        Assert.InRange(right - left, 0, 1);
        Assert.InRange(_first.Position.Y, Ui.MenuBarHeight, Ui.MenuBarHeight + Ui.ToolbarHeight - UiSizes.RowHeight);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoMenuBar_WhenAToolbarIsShown_ThenItIsAtTheTop()
    {
        InitializeOrSkip();
        _hasMenuBar = false;

        Show();
        Show();

        Assert.Equal(Vector2.Zero, Ui.State.Windows[ToolbarIndex].Position);
    }

    [Theory]
    [InlineData(16, 4, 24)]
    [InlineData(32, 4, 40)]
    [InlineData(48, 4, 56)]
    [InlineData(24, 0, 25)]
    [InlineData(24, 8, 40)]
    public void GivenARowHeightAndASpace_WhenAToolbarIsShown_ThenItIsAsTallAsItsButtonsNeed(
        float rowHeight,
        float space,
        float height)
    {
        InitializeOrSkip();
        Ui.Settings.RowHeight = rowHeight;
        Ui.Settings.Space1 = space;

        Show();
        Show();

        var top = Ui.MenuBarHeight;
        var line = top + height - UiSizes.BorderWidth;
        Assert.Equal(height, Ui.ToolbarHeight);
        Assert.Equal(rowHeight, _first.Size.Y);
        Assert.InRange(_first.Position.Y, top, line - rowHeight);
        Assert.Equal(top + height, Ui.FreeArea.Position.Y);
        Assert.Equal(top + height, Window.Position.Y);
    }

    [Theory]
    [InlineData(true, true, 60)]
    [InlineData(true, false, 28)]
    [InlineData(false, true, 32)]
    [InlineData(false, false, 0)]
    public void GivenBothBarsInTheFrameBefore_WhenAFrameIsShown_ThenTheFreeAreaIsWhatItsOwnBarsLeave(
        bool hasMenuBar,
        bool hasToolbar,
        int barsHeight)
    {
        InitializeOrSkip();
        Show();

        _hasMenuBar = hasMenuBar;
        _hasToolbar = hasToolbar;
        Show();

        Assert.Equal(new Vector2(0, barsHeight), Ui.FreeArea.Position);
        Assert.Equal(new Vector2(Size, Size - barsHeight), Ui.FreeArea.Size);
    }

    [Fact]
    public void GivenAScaleOfThree_WhenTheBarsAreShown_ThenTheFreeAreaIsInTheScreensPixels()
    {
        InitializeOrSkip();

        UiTestFrame.Begin(1000, 701, 3);
        ShowBars();

        Assert.Equal(new Vector2(0, 180), Ui.FreeArea.Position);
        Assert.Equal(new Vector2(1000, 521), Ui.FreeArea.Size);
    }

    [Fact]
    public void GivenAScreenLowerThanTheBars_WhenTheyAreShown_ThenTheFreeAreaIsNotEmpty()
    {
        InitializeOrSkip();

        UiTestFrame.Begin(Size, 40, 1);
        ShowBars();

        Assert.Equal(new Vector2(0, 39), Ui.FreeArea.Position);
        Assert.Equal(new Vector2(Size, 1), Ui.FreeArea.Size);
    }

    [Fact]
    public void GivenAToolbar_WhenAButtonInItIsClicked_ThenTheButtonSaysSo()
    {
        InitializeOrSkip();
        Show();
        Show();

        Click(_first.Position + (_first.Size / 2));

        Assert.True(_isFirstClicked);
    }

    [Fact]
    public void GivenAWindowBehindAToolbar_WhenTheMouseIsOnBoth_ThenTheToolbarIsOverItAndNotLevelWithTheMenuBar()
    {
        InitializeOrSkip();
        Show();
        Show();
        Window.WantedPosition = new Vector2(10, 10);
        Window.Size = new Vector2(Size);

        _ = Move(_first.Position + (_first.Size / 2));
        UiTestFrame.Begin(Size, Size, 1);

        Assert.Equal(Ui.State.Windows[ToolbarIndex].Id, Ui.State.WindowUnderMouseId);
        Assert.NotEqual(Ui.State.Windows[MenuBarIndex].Order, Ui.State.Windows[ToolbarIndex].Order);
    }

    [Theory]
    [InlineData(true, true, 60)]
    [InlineData(true, false, 28)]
    [InlineData(false, true, 32)]
    [InlineData(false, false, 10)]
    public void WhenAWindowIsShownWithBars_ThenItStaysUnderTheOnesThatAreShown(
        bool hasMenuBar,
        bool hasToolbar,
        float top)
    {
        InitializeOrSkip();
        _hasMenuBar = hasMenuBar;
        _hasToolbar = hasToolbar;

        Show();
        Show();

        Assert.Equal(top, Window.Position.Y);
    }

    [Fact]
    public void GivenATallWindow_WhenItIsShownUnderTheBars_ThenItEndsAboveTheScreensBottom()
    {
        InitializeOrSkip();

        for (var frame = 0; frame < 4; frame++)
        {
            Show();
        }

        Assert.True(Window.IsScrolling);
        Assert.Equal(Size - ScreenMargin, Window.Position.Y + Window.Size.Y);
    }

    [Fact]
    public void GivenAWindow_WhenAToolbarBeginsInsideOfIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, default));

        Ui.BeginToolbar();

        Assert.Contains("was called inside a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Ui.EndWindow();
    }

    [Fact]
    public void GivenNoToolbar_WhenAToolbarIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.EndToolbar();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAToolbarThatBegan_WhenAWindowIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Ui.BeginToolbar();

        Ui.EndWindow();

        Assert.Single(LogMessages.Messages);
        Assert.Contains(LogMessages.Messages, message => message.Contains("the toolbar ends with Ui.EndToolbar", StringComparison.Ordinal));
        Ui.EndToolbar();
    }

    private static UiRectangle GetLastItem()
    {
        return Ui.State.WindowLayout.LastItem.Rectangle;
    }

    private void Show()
    {
        UiTestFrame.Begin(Size, Size, 1);
        ShowBars();
        var options = new UiWindowOptions { Position = new Vector2(10, 10) };
        if (Ui.BeginWindow("Tall"u8, options))
        {
            for (var line = 0; line < 60; line++)
            {
                Ui.Text("A line"u8);
            }

            Ui.EndWindow();
        }
    }

    private void ShowBars()
    {
        if (_hasMenuBar)
        {
            Ui.BeginMenuBar();
            Ui.EndMenuBar();
        }

        if (_hasToolbar)
        {
            ShowToolbar();
        }
    }

    private void ShowToolbar()
    {
        Ui.BeginToolbar();
        _isFirstClicked = Ui.Button("First"u8, UiIcon.Pause);
        _first = GetLastItem();
        _ = Ui.Button("Second"u8, UiIcon.Step);
        _second = GetLastItem();
        Ui.Separator();
        _ = Ui.Button("Third"u8, UiIcon.Record);
        _third = GetLastItem();
        Ui.EndToolbar();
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

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
