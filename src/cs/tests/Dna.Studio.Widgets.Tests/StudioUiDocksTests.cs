// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiDocksTests : IDisposable
{
    private const int Width = 1200;
    private const int Height = 700;
    private const int FirstWindowIndex = StudioUi.FixedWindowCount;
    private const float Gap = 4;
    private const float LeftSize = 280;
    private const float RightSize = 320;
    private const float BottomSize = 240;
    private const float SmallestSize = 120;
    private const float FloatingWidth = 200;
    private const float CloseButtonInset = 14;

    private static readonly Vector2 FloatingPosition = new(20, 40);

    private readonly bool[] _isOpen = [true, true, true];
    private readonly UiRectangle[] _tabs = new UiRectangle[3];
    private float _leftSize = LeftSize;
    private float _rightSize = RightSize;
    private float _bottomSize = BottomSize;
    private StudioUiDock _dock = StudioUiDock.Left;
    private int _width = Width;
    private int _active;
    private bool _hasFloating;
    private int _lineCount = 1;
    private UiRectangle _firstLine;

    public StudioUiDocksTests()
    {
        LogMessages.Capture();
    }

    private static ref StudioUiWindow Floating => ref GetWindow(false);

    private static ref StudioUiWindow Docked => ref GetWindow(true);

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhenAMenuBarAndDocksAreShown_ThenTheFreeAreaIsWhatTheyLeaveInPixels(int scale)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width * scale, Height * scale, scale);
        StudioUi.BeginMenuBar();
        StudioUi.EndMenuBar();
        ShowEveryDock();

        var topLeft = new Vector2(LeftSize, StudioUi.MenuBarHeight);
        var bottomRight = new Vector2(Width - RightSize, Height - BottomSize);
        Assert.Equal(topLeft * scale, Ui.FreeArea.Position);
        Assert.Equal((bottomRight - topLeft) * scale, Ui.FreeArea.Size);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenDocksInTheFrameBefore_WhenAFrameBeginsWithoutThem_ThenTheFreeAreaIsTheWholeScreen()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        ShowEveryDock();

        StudioUiTestFrame.Begin(Width, Height, 1);

        Assert.Equal(Vector2.Zero, Ui.FreeArea.Position);
        Assert.Equal(new Vector2(Width, Height), Ui.FreeArea.Size);
    }

    [Fact]
    public void GivenDocks_WhenAWindowIsShownInEach_ThenItFillsItsDockUnderTheTabs()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        ShowEveryDock();

        var sideHeight = Height - BottomSize - UiSizes.HeaderHeight;
        AssertWindow(
            "Bottom"u8,
            StudioUiDock.Bottom,
            new Vector2(0, Height - BottomSize + Gap + UiSizes.HeaderHeight),
            new Vector2(Width, BottomSize - Gap - UiSizes.HeaderHeight));
        AssertWindow(
            "Left"u8,
            StudioUiDock.Left,
            new Vector2(0, UiSizes.HeaderHeight),
            new Vector2(LeftSize - Gap, sideHeight));
        AssertWindow(
            "Right"u8,
            StudioUiDock.Right,
            new Vector2(Width - RightSize + Gap, UiSizes.HeaderHeight),
            new Vector2(RightSize - Gap, sideHeight));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenDocks_WhenAWindowIsFilling_ThenItIsWhatTheyLeaveWithoutATitle(int scale)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width * scale, Height * scale, scale);
        ShowEveryDock();
        var options = new StudioUiWindowOptions { IsFilling = true };

        Assert.True(StudioUi.BeginWindow("Filling"u8, options));
        StudioUi.EndWindow();

        ref var window = ref StudioUi.State.Windows[^1];
        Assert.Equal(new Vector2(LeftSize, 0), window.Position);
        Assert.Equal(new Vector2(Width - LeftSize - RightSize, Height - BottomSize), window.Size);
        Assert.True(window.IsDocked);
        Assert.False(window.IsHidden);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(300, 200)]
    [InlineData(100, 60)]
    [InlineData(3, 1)]
    public void GivenASmallScreen_WhenDocksAreShown_ThenTheyLeaveRoomForTheGame(int width, int height)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);

        StudioUiTestFrame.Begin(width, height, 1);
        ShowEveryDock();

        Assert.InRange(Ui.FreeArea.Size.X, width / 3f, width);
        Assert.InRange(Ui.FreeArea.Size.Y, height / 2f, height);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenADockWithTabs_WhenATabIsClicked_ThenItIsChosen()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();

        Click(GetCenter(_tabs[1]));

        Assert.Equal(1, _active);
        Assert.Equal([true, true, true], _isOpen);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void GivenADockWithTabs_WhenATabsCloseButtonIsClicked_ThenItClosesWithoutBeingChosen(int tab)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();

        Click(GetCloseButton(_tabs[tab]));

        Assert.Equal(0, _active);
        Assert.False(_isOpen[tab]);
        Assert.True(_isOpen[2]);
    }

    [Fact]
    public void GivenAFocusedTab_WhenTheArrowsArePressed_ThenTheyChooseTheTabsNextToTheActiveOne()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        KeyDown(Key.Tab);

        KeyDown(Key.RightArrow);
        Assert.Equal(1, _active);
        KeyDown(Key.RightArrow);
        Assert.Equal(2, _active);
        KeyDown(Key.RightArrow);
        Show();
        Assert.Equal(2, _active);
        KeyDown(Key.LeftArrow);
        Show();
        Assert.Equal(1, _active);
        KeyDown(Key.LeftArrow);
        Show();
        Assert.Equal(0, _active);
        KeyDown(Key.LeftArrow);
        Show();
        Assert.Equal(0, _active);
    }

    [Fact]
    public void GivenTheActiveTabsCloseButtonIsFocused_WhenEnterIsPressed_ThenTheTabCloses()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _active = 1;
        Show();
        KeyDown(Key.Tab);
        KeyDown(Key.Tab);

        KeyDown(Key.Enter);

        Assert.Equal([true, false, true], _isOpen);
    }

    [Fact]
    public void GivenADockWithTabs_WhenTheyDoNotFit_ThenTheyGetNarrower()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowTabs(LeftSize);
        ShowTabs(LeftSize);
        var width = _tabs[2].Position.X + _tabs[2].Size.X;
        Assert.InRange(width, 1, LeftSize - Gap);

        ShowTabs(120);
        ShowTabs(120);

        Assert.InRange(_tabs[2].Position.X + _tabs[2].Size.X, 80, 120 - Gap - UiSizes.HeaderHeight);
        Assert.All(_tabs, tab => Assert.True(tab.Size.X > 0));
    }

    [Theory]
    [InlineData(20, 40, LeftSize, 40)]
    [InlineData(900, 40, Width - RightSize - FloatingWidth, 40)]
    [InlineData(400, 600, 400, Height - BottomSize - UiSizes.HeaderHeight)]
    [InlineData(400, 40, 400, 40)]
    public void GivenAFloatingWindow_WhenDocksAreShownAndHidden_ThenItMovesOutOfTheirWayAndBack(
        float x,
        float y,
        float movedX,
        float movedY)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var position = new Vector2(x, y);
        ShowFloating(position, false);
        Assert.Equal((x, y), (Floating.Position.X, Floating.Position.Y));

        ShowFloating(position, true);
        ShowFloating(position, true);
        Assert.Equal((movedX, movedY), (Floating.Position.X, Floating.Position.Y));

        ShowFloating(position, false);
        ShowFloating(position, false);
        Assert.Equal((x, y), (Floating.Position.X, Floating.Position.Y));
    }

    [Fact]
    public void GivenAUiThatHadDocks_WhenANewOneIsInitialized_ThenItForgetsThem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowFloating(FloatingPosition, true);
        StudioUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);

        ShowFloating(FloatingPosition, false);

        Assert.Equal(FloatingPosition, Floating.Position);
    }

    [Fact]
    public void WhenADockedWindowIsShown_ThenWhatIsInItStartsUnderTheTabs()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);

        Show();

        Assert.Equal(new Vector2(UiSizes.Space3, UiSizes.HeaderHeight + UiSizes.Space3), _firstLine.Position);
    }

    [Fact]
    public void GivenAClickedDockedWindow_WhenTheMouseIsOnAFloatingOneOverIt_ThenItIsOnTheFloatingOne()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _hasFloating = true;
        Show();
        Show();
        Click(new Vector2(100, 600));
        ref var floating = ref Floating;
        ref var docked = ref Docked;
        var overlapping = new UiRectangle
        {
            Position = floating.Position,
            Size = docked.Size
        };
        StudioUiTestFrame.GetLayer(docked.Id).Rectangle = overlapping;

        _ = Handle(InputEventType.MouseMove, floating.Position + new Vector2(50, 10));
        StudioUiTestFrame.Begin(Width, Height, 1);

        Assert.True(StudioUiTestFrame.GetLayer(docked.Id).Order > StudioUiTestFrame.GetLayer(floating.Id).Order);
        Assert.Equal(floating.Id, Ui.State.LayerUnderMouseId);
    }

    [Fact]
    public void GivenADock_WhenTheMouseMovesOnIt_ThenTheMouseIsTakenFromTheGame()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        Show();

        Assert.True(Handle(InputEventType.MouseMove, new Vector2(LeftSize - Gap - 1, 10)));
        Assert.True(Handle(InputEventType.MouseMove, new Vector2(100, 600)));
        Assert.False(Handle(InputEventType.MouseMove, new Vector2(LeftSize + 10, 300)));
    }

    [Fact]
    public void GivenADockedWindow_WhenWhatIsInItGetsTaller_ThenItScrolls()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        Show();
        Assert.False(Docked.IsScrolling);

        _lineCount = 100;
        Show();
        Show();

        Assert.True(Docked.IsScrolling);
        Assert.Equal(Height - UiSizes.HeaderHeight, Docked.Size.Y);
    }

    [Theory]
    [InlineData(StudioUiDock.Left, 50, 0, 330, RightSize, BottomSize)]
    [InlineData(StudioUiDock.Left, -50, 0, 230, RightSize, BottomSize)]
    [InlineData(StudioUiDock.Right, -50, 0, LeftSize, 370, BottomSize)]
    [InlineData(StudioUiDock.Right, 50, 0, LeftSize, 270, BottomSize)]
    [InlineData(StudioUiDock.Bottom, 0, -50, LeftSize, RightSize, 290)]
    [InlineData(StudioUiDock.Bottom, 0, 50, LeftSize, RightSize, 190)]
    public void GivenADock_WhenItsInnerEdgeIsDragged_ThenItIsResized(
        StudioUiDock dock,
        float movementX,
        float movementY,
        float leftSize,
        float rightSize,
        float bottomSize)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowDocks(1);

        DragSplitter(dock, new Vector2(movementX, movementY), 1);

        Assert.Equal((leftSize, rightSize, bottomSize), (_leftSize, _rightSize, _bottomSize));
        Assert.Equal(new Vector2(Width - rightSize - leftSize, Height - bottomSize), Ui.FreeArea.Size);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAScaleOfTwo_WhenADocksInnerEdgeIsDragged_ThenItFollowsTheMouse()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowDocks(2);

        DragSplitter(StudioUiDock.Left, new Vector2(50, 0), 2);

        Assert.Equal(330, _leftSize);
    }

    [Theory]
    [InlineData(Width, -1000, SmallestSize)]
    [InlineData(Width, 1000, Width / 3)]
    [InlineData(3000, 1000, 640)]
    public void GivenADock_WhenItsInnerEdgeIsDraggedFar_ThenItStopsAtItsSmallestOrLargestSize(
        int width,
        float movement,
        float size)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _width = width;
        ShowDocks(1);

        DragSplitter(StudioUiDock.Left, new Vector2(movement, 0), 1);

        Assert.Equal(size, _leftSize);
    }

    [Fact]
    public void GivenADockDraggedPastItsSmallestSize_WhenTheMouseComesBack_ThenItWaitsForTheMouse()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowDocks(1);
        var splitter = GetSplitterCenter(StudioUiDock.Left);
        Drag(splitter, splitter - new Vector2(250, 0), 1);
        Assert.Equal(SmallestSize, _leftSize);

        _ = Handle(InputEventType.MouseMove, splitter - new Vector2(200, 0));
        ShowDocks(1);
        Assert.Equal(SmallestSize, _leftSize);
        _ = Handle(InputEventType.MouseMove, splitter - new Vector2(100, 0));
        ShowDocks(1);

        Assert.Equal(LeftSize - 100, _leftSize);
    }

    [Fact]
    public void GivenADockThatASmallScreenMakesSmaller_WhenItIsDragged_ThenItKeepsItsSizeUntilTheEdgeMoves()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _width = 600;
        ShowDocks(1);
        DragSplitter(StudioUiDock.Left, Vector2.Zero, 1);
        Assert.Equal(LeftSize, _leftSize);

        DragSplitter(StudioUiDock.Left, new Vector2(-10, 0), 1);

        Assert.Equal(190, _leftSize);
    }

    [Fact]
    public void GivenAFocusedInnerEdgeAfterTheTabs_WhenTheArrowsArePressed_ThenTheDockIsResized()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        KeyDown(Key.Tab);
        KeyDown(Key.Tab);
        KeyDown(Key.Tab);
        KeyDown(Key.Tab);

        KeyDown(Key.RightArrow);
        Assert.Equal(LeftSize + UiSizes.Space2, _leftSize);
        KeyDown(Key.LeftArrow);
        KeyDown(Key.LeftArrow);

        Assert.Equal(LeftSize - UiSizes.Space2, _leftSize);
        Assert.Equal(0, _active);
        KeyDown(Key.LeftShift);
        KeyDown(Key.RightArrow);
        Assert.Equal(LeftSize + (UiSizes.Space2 * 3), _leftSize);
    }

    [Fact]
    public void GivenADock_WhenTheMouseMovesOnItsInnerEdgeAndAway_ThenTheEdgeIsLitMeanwhile()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowDocks(1);
        Assert.False(IsEdgeLit());

        _ = Handle(InputEventType.MouseMove, GetSplitterCenter(StudioUiDock.Left));
        ShowDocks(1);
        Assert.True(IsEdgeLit());
        _ = Handle(InputEventType.MouseMove, new Vector2(600, 300));
        ShowDocks(1);

        Assert.False(IsEdgeLit());
    }

    [Fact]
    public void GivenNoDock_WhenAWindowIsShownInOne_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        var dock = StudioUiDock.Left;

        AssertProblem("a dock that StudioUi.BeginDock wasn't called for", () => ShowDocked("Test"u8, dock));
    }

    [Fact]
    public void GivenNoDock_WhenATabIsShown_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        var isOpen = true;
        var dock = StudioUiDock.Left;

        AssertProblem("StudioUi.Tab goes between", () => ShowLooseTab(ref isOpen, ref dock));
    }

    [Fact]
    public void GivenNoDock_WhenADockIsEnded_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);

        AssertProblem("without an StudioUi.BeginDock", StudioUi.EndDock);
    }

    [Fact]
    public void WhenADockBeginsAtNoSideOfTheScreen_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);

        AssertProblem("takes a side of the screen", () => StudioUi.BeginDock(StudioUiDock.None, ref _leftSize));
    }

    [Fact]
    public void GivenADockThatBegan_WhenAnotherBegins_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        StudioUi.BeginDock(StudioUiDock.Left, ref _leftSize);

        AssertProblem("called inside a window", () => StudioUi.BeginDock(StudioUiDock.Right, ref _rightSize));
    }

    [Fact]
    public void GivenADockThatBegan_WhenAWindowIsEnded_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        StudioUi.BeginDock(StudioUiDock.Left, ref _leftSize);

        AssertProblem("a dock ends with StudioUi.EndDock", StudioUi.EndWindow);
    }

    [Fact]
    public void GivenADockThatEnded_WhenAnotherBeginsAtItsSide_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        StudioUi.BeginDock(StudioUiDock.Left, ref _leftSize);
        StudioUi.EndDock();

        AssertProblem("takes a side of the screen", () => StudioUi.BeginDock(StudioUiDock.Left, ref _leftSize));
    }

    [Fact]
    public void GivenADockWithTabs_WhenItIsShown_ThenNoGarbageIsMade()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show();
        KeyDown(Key.Tab);
        Show();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            Show();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Assert.Empty(LogMessages.Messages);
    }

    private static void AssertProblem(string message, Action call)
    {
        var count = LogMessages.Messages.Count;
        call();
        Assert.Equal(count + 1, LogMessages.Messages.Count);
        Assert.Contains(message, LogMessages.Messages[^1], StringComparison.Ordinal);
    }

    private static void AssertWindow(
        ReadOnlySpan<byte> title,
        StudioUiDock dock,
        Vector2 position,
        Vector2 size)
    {
        Assert.True(ShowDocked(title, dock));
        StudioUi.EndWindow();
        ref var window = ref StudioUi.State.Windows[StudioUi.State.Windows.Count - 1];
        Assert.Equal(position, window.Position);
        Assert.Equal(size, window.Size);
        Assert.False(window.IsHidden);
    }

    private void ShowEveryDock()
    {
        StudioUi.BeginDock(StudioUiDock.Bottom, ref _bottomSize);
        StudioUi.EndDock();
        StudioUi.BeginDock(StudioUiDock.Left, ref _leftSize);
        StudioUi.EndDock();
        StudioUi.BeginDock(StudioUiDock.Right, ref _rightSize);
        StudioUi.EndDock();
    }

    private void ShowFloating(Vector2 position, bool hasDocks)
    {
        StudioUiTestFrame.Begin(Width, Height, 1);
        if (hasDocks)
        {
            ShowEveryDock();
        }

        ShowFloatingWindow(position);
    }

    private static void ShowFloatingWindow(Vector2 position)
    {
        var options = new StudioUiWindowOptions
        {
            Position = position,
            Size = new Vector2(FloatingWidth, 100)
        };
        if (StudioUi.BeginWindow("Floating"u8, options))
        {
            StudioUi.EndWindow();
        }
    }

    private static ref StudioUiWindow GetWindow(bool isDocked)
    {
        for (var i = FirstWindowIndex; i < StudioUi.State.Windows.Count; i++)
        {
            ref var window = ref StudioUi.State.Windows[i];
            if (!window.IsDock && window.IsDocked == isDocked)
            {
                return ref window;
            }
        }

        throw new InvalidOperationException("There's no such window.");
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 20)]
    public void WhenATabIsShownWithABadgeCount_ThenItMakesRoomForItsBadge(int count, float room)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var plain = MeasureTab(0);
        var plainQuadCount = Ui.State.Shapes.Count;

        var width = MeasureTab(count);

        Assert.Equal(room, width - plain);
        Assert.Equal(count > 0, Ui.State.Shapes.Count > plainQuadCount);
        Assert.Empty(LogMessages.Messages);
    }

    private static float MeasureTab(int badgeCount)
    {
        var width = 280f;
        var isOpen = true;
        var dock = StudioUiDock.Left;
        var options = new StudioUiTabOptions
        {
            IsActive = true,
            BadgeCount = badgeCount,
            BadgeStatus = StudioUiBadgeStatus.Error
        };
        StudioUiTestFrame.Begin(Width, Height, 1);
        StudioUi.BeginDock(dock, ref width);
        _ = StudioUi.Tab(
            "Test"u8,
            ref isOpen,
            ref dock,
            options);
        var neededWidth = StudioUi.State.Tabs.NeededWidth;
        StudioUi.EndDock();
        return neededWidth;
    }

    private static bool ShowDocked(ReadOnlySpan<byte> title, StudioUiDock dock)
    {
        var isOpen = true;
        return StudioUi.BeginWindow(
            title,
            ref isOpen,
            ref dock,
            default);
    }

    private static void ShowLooseTab(ref bool isOpen, ref StudioUiDock dock)
    {
        _ = StudioUi.Tab(
            "Test"u8,
            ref isOpen,
            ref dock,
            new StudioUiTabOptions { IsActive = true });
    }

    private static bool IsEdgeLit()
    {
        var edge = new Vector2(Gap, Height - BottomSize);
        for (var i = 0; i < Ui.State.Shapes.Count; i++)
        {
            ref readonly var quad = ref Ui.State.Shapes.Items[i];
            if (quad.Color == UiColors.Accent && quad.BottomRight - quad.TopLeft == edge)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2 GetSplitterCenter(StudioUiDock dock)
    {
        var free = Ui.FreeArea;
        var topLeft = free.Position / Ui.State.Scale;
        var size = free.Size / Ui.State.Scale;
        return dock switch
        {
            StudioUiDock.Left => topLeft + new Vector2(-Gap / 2, 100),
            StudioUiDock.Right => topLeft + new Vector2(size.X + (Gap / 2), 100),
            _ => topLeft + new Vector2(100, size.Y + (Gap / 2))
        };
    }

    private static Vector2 GetCenter(in UiRectangle tab)
    {
        return tab.Position + new Vector2(CloseButtonInset, tab.Size.Y / 2);
    }

    private static Vector2 GetCloseButton(in UiRectangle tab)
    {
        return tab.Position + new Vector2(tab.Size.X - CloseButtonInset, tab.Size.Y / 2);
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Width, Height, 1);
        ShowLeftDock();
        if (ShowDocked("Panel"u8, StudioUiDock.Left))
        {
            StudioUi.Text("A line"u8);
            _firstLine = StudioUi.State.WindowLayout.LastItem.Rectangle;
            for (var line = 1; line < _lineCount; line++)
            {
                StudioUi.Text("A line"u8);
            }

            StudioUi.EndWindow();
        }

        if (_hasFloating)
        {
            ShowFloatingWindow(FloatingPosition);
        }
    }

    private void ShowDocks(int scale)
    {
        StudioUiTestFrame.Begin(_width * scale, Height * scale, scale);
        ShowEveryDock();
    }

    private void DragSplitter(
        StudioUiDock dock,
        Vector2 movement,
        int scale)
    {
        var start = GetSplitterCenter(dock) * scale;
        Drag(start, start + (movement * scale), scale);
        _ = Handle(InputEventType.MouseButtonUp, start + (movement * scale));
        ShowDocks(scale);
        _ = Handle(InputEventType.MouseMove, start);
        ShowDocks(scale);
    }

    private void Drag(
        Vector2 start,
        Vector2 end,
        int scale)
    {
        _ = Handle(InputEventType.MouseMove, start);
        ShowDocks(scale);
        _ = Handle(InputEventType.MouseButtonDown, start);
        ShowDocks(scale);
        Assert.True(Handle(InputEventType.MouseMove, end));
        ShowDocks(scale);
    }

    private void ShowTabs(float size)
    {
        StudioUiTestFrame.Begin(Width, Height, 1);
        _leftSize = size;
        ShowLeftDock();
    }

    private void ShowLeftDock()
    {
        StudioUi.BeginDock(StudioUiDock.Left, ref _leftSize);
        ShowTab("First"u8, 0);
        ShowTab("Second"u8, 1);
        ShowTab("Third"u8, 2);
        StudioUi.EndDock();
    }

    private void ShowTab(ReadOnlySpan<byte> label, int index)
    {
        var left = StudioUi.State.Tabs.Left;
        if (StudioUi.Tab(
            label,
            ref _isOpen[index],
            ref _dock,
            new StudioUiTabOptions { IsActive = index == _active }))
        {
            _active = index;
        }

        _tabs[index] = new UiRectangle
        {
            Position = new Vector2(left, StudioUi.State.Tabs.Bar.Position.Y),
            Size = new Vector2(StudioUi.State.Tabs.Left - left, StudioUi.State.Tabs.Bar.Size.Y)
        };
    }

    private void Click(Vector2 position)
    {
        _ = Handle(InputEventType.MouseMove, position);
        Show();
        _ = Handle(InputEventType.MouseButtonDown, position);
        Show();
        _ = Handle(InputEventType.MouseButtonUp, position);
        Show();
    }

    private void KeyDown(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = new Vector2(600, 300)
        };
        _ = Ui.HandleEvent(inputEvent);
        Show();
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
