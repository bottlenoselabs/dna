// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiToolbarTests : IDisposable
{
    private const int Size = 512;
    private const int ToolbarIndex = 3;
    private const int FirstWindowIndex = StudioUi.FixedWindowCount;
    private const float ScreenMargin = 16;

    private UiRectangle _first;
    private UiRectangle _second;
    private UiRectangle _third;
    private UiRectangle _firstLeading;
    private UiRectangle _lastLeading;
    private int _leadingCount;
    private bool _isFirstClicked;
    private bool _hasMenuBar = true;
    private bool _hasToolbar = true;

    public StudioUiToolbarTests()
    {
        LogMessages.Capture();
    }

    private static ref StudioUiWindow Window => ref StudioUi.State.Windows[FirstWindowIndex];

    public void Dispose()
    {
        Ui.Settings = UiSettings.CreateDefault();
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAMenuBar_WhenAToolbarIsShown_ThenItsWidgetsAreInARowInTheMiddleUnderTheMenuBar()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        Assert.True(StudioUi.State.Windows[ToolbarIndex].IsHidden);
        Show();

        Assert.False(StudioUi.State.Windows[ToolbarIndex].IsHidden);
        Assert.Equal(_first.Position.Y, _second.Position.Y);
        Assert.Equal(_second.Position.Y, _third.Position.Y);
        Assert.Equal(_first.Position.X + _first.Size.X + UiSizes.Space2, _second.Position.X);
        Assert.Equal(_second.Position.X + _second.Size.X + (UiSizes.Space2 * 2) + UiSizes.BorderWidth, _third.Position.X);
        var left = _first.Position.X;
        var right = Size - _third.Position.X - _third.Size.X;
        Assert.InRange(right - left, 0, 1);
        Assert.InRange(_first.Position.Y, StudioUi.MenuBarHeight, StudioUi.MenuBarHeight + StudioUi.ToolbarHeight - UiSizes.RowHeight);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoMenuBar_WhenAToolbarIsShown_ThenItIsAtTheTop()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _hasMenuBar = false;

        Show();
        Show();

        Assert.Equal(Vector2.Zero, StudioUi.State.Windows[ToolbarIndex].Position);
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
        StudioUiTestFrame.Initialize(isDrawn: false);
        Ui.Settings.RowHeight = rowHeight;
        Ui.Settings.Space1 = space;

        Show();
        Show();

        var top = StudioUi.MenuBarHeight;
        var line = top + height - UiSizes.BorderWidth;
        Assert.Equal(height, StudioUi.ToolbarHeight);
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
        StudioUiTestFrame.Initialize(isDrawn: false);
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
        StudioUiTestFrame.Initialize(isDrawn: false);

        StudioUiTestFrame.Begin(1000, 701, 3);
        ShowBars();

        Assert.Equal(new Vector2(0, 180), Ui.FreeArea.Position);
        Assert.Equal(new Vector2(1000, 521), Ui.FreeArea.Size);
    }

    [Fact]
    public void GivenAScreenLowerThanTheBars_WhenTheyAreShown_ThenTheFreeAreaIsNotEmpty()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);

        StudioUiTestFrame.Begin(Size, 40, 1);
        ShowBars();

        Assert.Equal(new Vector2(0, 39), Ui.FreeArea.Position);
        Assert.Equal(new Vector2(Size, 1), Ui.FreeArea.Size);
    }

    [Fact]
    public void GivenAToolbar_WhenAButtonInItIsClicked_ThenTheButtonSaysSo()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        Show();

        Click(_first.Position + (_first.Size / 2));

        Assert.True(_isFirstClicked);
    }

    [Fact]
    public void GivenAWindowBehindAToolbar_WhenTheMouseIsOnBoth_ThenTheToolbarIsOverItAndNotLevelWithTheMenuBar()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        Show();
        StudioUiTestFrame.GetLayer(Window.Id).Rectangle = new UiRectangle { Size = new Vector2(Size) };

        _ = Move(_first.Position + (_first.Size / 2));
        StudioUiTestFrame.Begin(Size, Size, 1);

        Assert.Equal(StudioUi.State.Windows[ToolbarIndex].Id, Ui.State.LayerUnderMouseId);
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
        StudioUiTestFrame.Initialize(isDrawn: false);
        _hasMenuBar = hasMenuBar;
        _hasToolbar = hasToolbar;

        Show();
        Show();

        Assert.Equal(top, Window.Position.Y);
    }

    [Fact]
    public void GivenATallWindow_WhenItIsShownUnderTheBars_ThenItEndsAboveTheScreensBottom()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);

        for (var frame = 0; frame < 4; frame++)
        {
            Show();
        }

        Assert.True(Window.IsScrolling);
        Assert.Equal(Size - ScreenMargin, Window.Position.Y + Window.Size.Y);
    }

    [Fact]
    public void WhenAStatusBarIsShown_ThenADockAndTheFreeAreaEndAboveIt()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        StudioUi.BeginStatusBar();
        StudioUi.EndStatusBar();
        var top = Size - StudioUi.StatusBarHeight;
        Assert.Equal(top, Ui.FreeArea.Position.Y + Ui.FreeArea.Size.Y);
        var height = 40f;

        StudioUi.BeginDock(StudioUiDock.Bottom, ref height);
        StudioUi.EndDock();

        Assert.Equal(top - height, Ui.FreeArea.Position.Y + Ui.FreeArea.Size.Y);
    }

    [Fact]
    public void WhenTextsAndAButtonAreShownInAStatusBar_ThenAllAreInTheMiddleOfItsRow()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        StudioUi.BeginStatusBar();
        StudioUi.Text("Ready"u8);
        var text = GetLastItem();
        StudioUi.SameLine();
        StudioUi.Text("Set"u8);
        var secondText = GetLastItem();
        StudioUi.SameLine();
        _ = StudioUi.Button("Show"u8);
        var button = GetLastItem();
        StudioUi.EndStatusBar();

        Assert.Equal(Size - UiSizes.RowHeight, button.Position.Y);
        Assert.Equal(button.Position.Y + (button.Size.Y / 2), text.Position.Y + (text.Size.Y / 2));
        Assert.Equal(text.Position.Y, secondText.Position.Y);
        Assert.True(text.Size.Y < button.Size.Y);
    }

    [Fact]
    public void GivenAWindow_WhenAToolbarBeginsInsideOfIt_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, default));

        StudioUi.BeginToolbar();

        Assert.Contains("was called inside a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenNoToolbar_WhenAToolbarIsEnded_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);

        StudioUi.EndToolbar();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAToolbarThatBegan_WhenAWindowIsEnded_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        StudioUi.BeginToolbar();

        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
        Assert.Contains(LogMessages.Messages, message => message.Contains("the toolbar ends with StudioUi.EndToolbar", StringComparison.Ordinal));
        StudioUi.EndToolbar();
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(20, 16)]
    public void GivenALeadingZone_WhenAToolbarIsShown_ThenTheOtherWidgetsAreInTheMiddleOrRightOfIt(int leadingCount, int spaceAfter)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _leadingCount = leadingCount;

        Show();
        Show();

        var leadingRight = _lastLeading.Position.X + _lastLeading.Size.X;
        var leftSpace = _first.Position.X;
        var rightSpace = Size - _third.Position.X - _third.Size.X;
        Assert.Equal(UiSizes.Space2, _firstLeading.Position.X);
        Assert.Equal(_firstLeading.Position.Y, _first.Position.Y);
        Assert.Equal(spaceAfter == 0, Math.Abs(rightSpace - leftSpace) <= 1);
        Assert.True(spaceAfter == 0 || _first.Position.X == leadingRight + spaceAfter);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAToolbarWithAWidget_WhenItsLeadingZoneBegins_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        StudioUi.BeginToolbar();
        _ = StudioUi.Button("First"u8);

        StudioUi.BeginToolbarLeading();

        Assert.Contains("goes right after StudioUi.BeginToolbar", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        StudioUi.EndToolbar();
    }

    [Fact]
    public void GivenNoLeadingZone_WhenOneIsEnded_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        StudioUi.BeginToolbar();

        StudioUi.EndToolbarLeading();

        Assert.Single(LogMessages.Messages);
        StudioUi.EndToolbar();
    }

    [Fact]
    public void GivenALeadingZoneThatBegan_WhenTheToolbarIsEnded_ThenItIsAProblemAndTheNextFrameHasNone()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        StudioUi.BeginToolbar();
        StudioUi.BeginToolbarLeading();

        StudioUi.EndToolbar();
        _leadingCount = 1;
        Show();

        Assert.Contains("before StudioUi.EndToolbarLeading", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static UiRectangle GetLastItem()
    {
        return StudioUi.State.WindowLayout.LastItem.Rectangle;
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        ShowBars();
        var options = new StudioUiWindowOptions { Position = new Vector2(10, 10) };
        if (StudioUi.BeginWindow("Tall"u8, options))
        {
            for (var line = 0; line < 60; line++)
            {
                StudioUi.Text("A line"u8);
            }

            StudioUi.EndWindow();
        }
    }

    private void ShowBars()
    {
        if (_hasMenuBar)
        {
            StudioUi.BeginMenuBar();
            StudioUi.EndMenuBar();
        }

        if (_hasToolbar)
        {
            ShowToolbar();
        }
    }

    private void ShowToolbar()
    {
        StudioUi.BeginToolbar();
        ShowLeading();
        _isFirstClicked = StudioUi.Button("First"u8, UiIcon.Pause);
        _first = GetLastItem();
        _ = StudioUi.Button("Second"u8, UiIcon.Step);
        _second = GetLastItem();
        StudioUi.Separator();
        _ = StudioUi.Button("Third"u8, UiIcon.Record);
        _third = GetLastItem();
        StudioUi.EndToolbar();
    }

    private void ShowLeading()
    {
        if (_leadingCount == 0)
        {
            return;
        }

        StudioUi.BeginToolbarLeading();
        for (var i = 0; i < _leadingCount; i++)
        {
            Ui.PushId(i);
            _ = StudioUi.Button("Leading"u8, UiIcon.Sidebar);
            Ui.PopId();
            _lastLeading = GetLastItem();
            _firstLeading = i == 0 ? _lastLeading : _firstLeading;
        }

        StudioUi.EndToolbarLeading();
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
}
