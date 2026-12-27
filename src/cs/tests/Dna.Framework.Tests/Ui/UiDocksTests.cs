// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiDocksTests : IDisposable
{
    private const int Width = 1200;
    private const int Height = 700;
    private const int FirstWindowIndex = 4;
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
    private UiDock _dock = UiDock.Left;
    private int _width = Width;
    private int _active;
    private bool _hasFloating;
    private int _lineCount = 1;
    private UiRectangle _firstLine;

    public UiDocksTests()
    {
        LogMessages.Capture();
    }

    private static ref UiWindow Floating => ref GetWindow(false);

    private static ref UiWindow Docked => ref GetWindow(true);

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhenAMenuBarAndDocksAreShown_ThenTheFreeAreaIsWhatTheyLeaveInPixels(int scale)
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width * scale, Height * scale, scale);
        Ui.BeginMenuBar();
        Ui.EndMenuBar();
        ShowEveryDock();

        var topLeft = new Vector2(LeftSize, Ui.MenuBarHeight);
        var bottomRight = new Vector2(Width - RightSize, Height - BottomSize);
        Assert.Equal(topLeft * scale, Ui.FreeArea.Position);
        Assert.Equal((bottomRight - topLeft) * scale, Ui.FreeArea.Size);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenDocksInTheFrameBefore_WhenAFrameBeginsWithoutThem_ThenTheFreeAreaIsTheWholeScreen()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        ShowEveryDock();

        UiTestFrame.Begin(Width, Height, 1);

        Assert.Equal(Vector2.Zero, Ui.FreeArea.Position);
        Assert.Equal(new Vector2(Width, Height), Ui.FreeArea.Size);
    }

    [Fact]
    public void GivenDocks_WhenAWindowIsShownInEach_ThenItFillsItsDockUnderTheTabs()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        ShowEveryDock();

        var sideHeight = Height - BottomSize - UiSizes.HeaderHeight;
        AssertWindow(
            "Bottom"u8,
            UiDock.Bottom,
            new Vector2(0, Height - BottomSize + Gap + UiSizes.HeaderHeight),
            new Vector2(Width, BottomSize - Gap - UiSizes.HeaderHeight));
        AssertWindow(
            "Left"u8,
            UiDock.Left,
            new Vector2(0, UiSizes.HeaderHeight),
            new Vector2(LeftSize - Gap, sideHeight));
        AssertWindow(
            "Right"u8,
            UiDock.Right,
            new Vector2(Width - RightSize + Gap, UiSizes.HeaderHeight),
            new Vector2(RightSize - Gap, sideHeight));
    }

    [Theory]
    [InlineData(300, 200)]
    [InlineData(100, 60)]
    [InlineData(3, 1)]
    public void GivenASmallScreen_WhenDocksAreShown_ThenTheyLeaveRoomForTheGame(int width, int height)
    {
        InitializeOrSkip();

        UiTestFrame.Begin(width, height, 1);
        ShowEveryDock();

        Assert.InRange(Ui.FreeArea.Size.X, width / 3f, width);
        Assert.InRange(Ui.FreeArea.Size.Y, height / 2f, height);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenADockWithTabs_WhenATabIsClicked_ThenItIsChosen()
    {
        InitializeOrSkip();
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
        InitializeOrSkip();
        Show();

        Click(GetCloseButton(_tabs[tab]));

        Assert.Equal(0, _active);
        Assert.False(_isOpen[tab]);
        Assert.True(_isOpen[2]);
    }

    [Fact]
    public void GivenAFocusedTab_WhenTheArrowsArePressed_ThenTheyChooseTheTabsNextToTheActiveOne()
    {
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
        ShowFloating(FloatingPosition, true);
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);

        ShowFloating(FloatingPosition, false);

        Assert.Equal(FloatingPosition, Floating.Position);
    }

    [Fact]
    public void WhenADockedWindowIsShown_ThenWhatIsInItStartsUnderTheTabs()
    {
        InitializeOrSkip();

        Show();

        Assert.Equal(new Vector2(UiSizes.Space3, UiSizes.HeaderHeight + UiSizes.Space3), _firstLine.Position);
    }

    [Fact]
    public void GivenAClickedDockedWindow_WhenTheMouseIsOnAFloatingOneOverIt_ThenItIsOnTheFloatingOne()
    {
        InitializeOrSkip();
        _hasFloating = true;
        Show();
        Show();
        Click(new Vector2(100, 600));
        ref var floating = ref Floating;
        ref var docked = ref Docked;
        docked.Position = floating.Position;

        _ = Handle(InputEventType.MouseMove, floating.Position + new Vector2(50, 10));
        UiTestFrame.Begin(Width, Height, 1);

        Assert.True(docked.Order > floating.Order);
        Assert.Equal(floating.Id, Ui.State.WindowUnderMouseId);
    }

    [Fact]
    public void GivenADock_WhenTheMouseMovesOnIt_ThenTheMouseIsTakenFromTheGame()
    {
        InitializeOrSkip();
        Show();
        Show();

        Assert.True(Handle(InputEventType.MouseMove, new Vector2(LeftSize - Gap - 1, 10)));
        Assert.True(Handle(InputEventType.MouseMove, new Vector2(100, 600)));
        Assert.False(Handle(InputEventType.MouseMove, new Vector2(LeftSize + 10, 300)));
    }

    [Fact]
    public void GivenADockedWindow_WhenWhatIsInItGetsTaller_ThenItScrolls()
    {
        InitializeOrSkip();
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
    [InlineData(UiDock.Left, 50, 0, 330, RightSize, BottomSize)]
    [InlineData(UiDock.Left, -50, 0, 230, RightSize, BottomSize)]
    [InlineData(UiDock.Right, -50, 0, LeftSize, 370, BottomSize)]
    [InlineData(UiDock.Right, 50, 0, LeftSize, 270, BottomSize)]
    [InlineData(UiDock.Bottom, 0, -50, LeftSize, RightSize, 290)]
    [InlineData(UiDock.Bottom, 0, 50, LeftSize, RightSize, 190)]
    public void GivenADock_WhenItsInnerEdgeIsDragged_ThenItIsResized(
        UiDock dock,
        float movementX,
        float movementY,
        float leftSize,
        float rightSize,
        float bottomSize)
    {
        InitializeOrSkip();
        ShowDocks(1);

        DragSplitter(dock, new Vector2(movementX, movementY), 1);

        Assert.Equal((leftSize, rightSize, bottomSize), (_leftSize, _rightSize, _bottomSize));
        Assert.Equal(new Vector2(Width - rightSize - leftSize, Height - bottomSize), Ui.FreeArea.Size);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAScaleOfTwo_WhenADocksInnerEdgeIsDragged_ThenItFollowsTheMouse()
    {
        InitializeOrSkip();
        ShowDocks(2);

        DragSplitter(UiDock.Left, new Vector2(50, 0), 2);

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
        InitializeOrSkip();
        _width = width;
        ShowDocks(1);

        DragSplitter(UiDock.Left, new Vector2(movement, 0), 1);

        Assert.Equal(size, _leftSize);
    }

    [Fact]
    public void GivenADockDraggedPastItsSmallestSize_WhenTheMouseComesBack_ThenItWaitsForTheMouse()
    {
        InitializeOrSkip();
        ShowDocks(1);
        var splitter = GetSplitterCenter(UiDock.Left);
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
        InitializeOrSkip();
        _width = 600;
        ShowDocks(1);
        DragSplitter(UiDock.Left, Vector2.Zero, 1);
        Assert.Equal(LeftSize, _leftSize);

        DragSplitter(UiDock.Left, new Vector2(-10, 0), 1);

        Assert.Equal(190, _leftSize);
    }

    [Fact]
    public void GivenAFocusedInnerEdgeAfterTheTabs_WhenTheArrowsArePressed_ThenTheDockIsResized()
    {
        InitializeOrSkip();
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
        InitializeOrSkip();
        ShowDocks(1);
        Assert.False(IsEdgeLit());

        _ = Handle(InputEventType.MouseMove, GetSplitterCenter(UiDock.Left));
        ShowDocks(1);
        Assert.True(IsEdgeLit());
        _ = Handle(InputEventType.MouseMove, new Vector2(600, 300));
        ShowDocks(1);

        Assert.False(IsEdgeLit());
    }

    [Fact]
    public void GivenNoDock_WhenAWindowIsShownInOne_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        var dock = UiDock.Left;

        AssertProblem("a dock that Ui.BeginDock wasn't called for", () => ShowDocked("Test"u8, dock));
    }

    [Fact]
    public void GivenNoDock_WhenATabIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        var isOpen = true;
        var dock = UiDock.Left;

        AssertProblem("Ui.Tab goes between", () => ShowLooseTab(ref isOpen, ref dock));
    }

    [Fact]
    public void GivenNoDock_WhenADockIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);

        AssertProblem("without a Ui.BeginDock", Ui.EndDock);
    }

    [Fact]
    public void WhenADockBeginsAtNoSideOfTheScreen_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);

        AssertProblem("takes a side of the screen", () => Ui.BeginDock(UiDock.None, ref _leftSize));
    }

    [Fact]
    public void GivenADockThatBegan_WhenAnotherBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        Ui.BeginDock(UiDock.Left, ref _leftSize);

        AssertProblem("called inside a window", () => Ui.BeginDock(UiDock.Right, ref _rightSize));
    }

    [Fact]
    public void GivenADockThatBegan_WhenAWindowIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        Ui.BeginDock(UiDock.Left, ref _leftSize);

        AssertProblem("a dock ends with Ui.EndDock", Ui.EndWindow);
    }

    [Fact]
    public void GivenADockThatEnded_WhenAnotherBeginsAtItsSide_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        Ui.BeginDock(UiDock.Left, ref _leftSize);
        Ui.EndDock();

        AssertProblem("takes a side of the screen", () => Ui.BeginDock(UiDock.Left, ref _leftSize));
    }

    [Fact]
    public void GivenADockWithTabs_WhenItIsShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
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
        UiDock dock,
        Vector2 position,
        Vector2 size)
    {
        Assert.True(ShowDocked(title, dock));
        Ui.EndWindow();
        ref var window = ref Ui.State.Windows[Ui.State.Windows.Count - 1];
        Assert.Equal(position, window.Position);
        Assert.Equal(size, window.Size);
        Assert.False(window.IsHidden);
    }

    private void ShowEveryDock()
    {
        Ui.BeginDock(UiDock.Bottom, ref _bottomSize);
        Ui.EndDock();
        Ui.BeginDock(UiDock.Left, ref _leftSize);
        Ui.EndDock();
        Ui.BeginDock(UiDock.Right, ref _rightSize);
        Ui.EndDock();
    }

    private void ShowFloating(Vector2 position, bool hasDocks)
    {
        UiTestFrame.Begin(Width, Height, 1);
        if (hasDocks)
        {
            ShowEveryDock();
        }

        ShowFloatingWindow(position);
    }

    private static void ShowFloatingWindow(Vector2 position)
    {
        var options = new UiWindowOptions
        {
            Position = position,
            Size = new Vector2(FloatingWidth, 100)
        };
        if (Ui.BeginWindow("Floating"u8, options))
        {
            Ui.EndWindow();
        }
    }

    private static ref UiWindow GetWindow(bool isDocked)
    {
        for (var i = FirstWindowIndex; i < Ui.State.Windows.Count; i++)
        {
            ref var window = ref Ui.State.Windows[i];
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
        InitializeOrSkip();
        var plain = MeasureTab(0);
        var plainQuadCount = Ui.State.Quads.Count;

        var width = MeasureTab(count);

        Assert.Equal(room, width - plain);
        Assert.Equal(count > 0, Ui.State.Quads.Count > plainQuadCount);
        Assert.Empty(LogMessages.Messages);
    }

    private static float MeasureTab(int badgeCount)
    {
        var width = 280f;
        var isOpen = true;
        var dock = UiDock.Left;
        var options = new UiTabOptions
        {
            IsActive = true,
            BadgeCount = badgeCount,
            BadgeStatus = UiBadgeStatus.Error
        };
        UiTestFrame.Begin(Width, Height, 1);
        Ui.BeginDock(dock, ref width);
        _ = Ui.Tab(
            "Test"u8,
            ref isOpen,
            ref dock,
            options);
        var neededWidth = Ui.State.Tabs.NeededWidth;
        Ui.EndDock();
        return neededWidth;
    }

    private static bool ShowDocked(ReadOnlySpan<byte> title, UiDock dock)
    {
        var isOpen = true;
        return Ui.BeginWindow(
            title,
            ref isOpen,
            ref dock,
            default);
    }

    private static void ShowLooseTab(ref bool isOpen, ref UiDock dock)
    {
        _ = Ui.Tab(
            "Test"u8,
            ref isOpen,
            ref dock,
            new UiTabOptions { IsActive = true });
    }

    private static bool IsEdgeLit()
    {
        var edge = new Vector2(Gap, Height - BottomSize);
        for (var i = 0; i < Ui.State.Quads.Count; i++)
        {
            ref readonly var quad = ref Ui.State.Quads[i];
            if (quad.Color == UiColors.Accent && quad.BottomRight - quad.TopLeft == edge)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2 GetSplitterCenter(UiDock dock)
    {
        var free = Ui.FreeArea;
        var topLeft = free.Position / Ui.State.Scale;
        var size = free.Size / Ui.State.Scale;
        return dock switch
        {
            UiDock.Left => topLeft + new Vector2(-Gap / 2, 100),
            UiDock.Right => topLeft + new Vector2(size.X + (Gap / 2), 100),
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
        UiTestFrame.Begin(Width, Height, 1);
        ShowLeftDock();
        if (ShowDocked("Panel"u8, UiDock.Left))
        {
            Ui.Text("A line"u8);
            _firstLine = Ui.State.WindowLayout.LastItem.Rectangle;
            for (var line = 1; line < _lineCount; line++)
            {
                Ui.Text("A line"u8);
            }

            Ui.EndWindow();
        }

        if (_hasFloating)
        {
            ShowFloatingWindow(FloatingPosition);
        }
    }

    private void ShowDocks(int scale)
    {
        UiTestFrame.Begin(_width * scale, Height * scale, scale);
        ShowEveryDock();
    }

    private void DragSplitter(
        UiDock dock,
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
        UiTestFrame.Begin(Width, Height, 1);
        _leftSize = size;
        ShowLeftDock();
    }

    private void ShowLeftDock()
    {
        Ui.BeginDock(UiDock.Left, ref _leftSize);
        ShowTab("First"u8, 0);
        ShowTab("Second"u8, 1);
        ShowTab("Third"u8, 2);
        Ui.EndDock();
    }

    private void ShowTab(ReadOnlySpan<byte> label, int index)
    {
        var left = Ui.State.Tabs.Left;
        if (Ui.Tab(
            label,
            ref _isOpen[index],
            ref _dock,
            new UiTabOptions { IsActive = index == _active }))
        {
            _active = index;
        }

        _tabs[index] = new UiRectangle
        {
            Position = new Vector2(left, Ui.State.Tabs.Bar.Position.Y),
            Size = new Vector2(Ui.State.Tabs.Left - left, Ui.State.Tabs.Bar.Size.Y)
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

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
