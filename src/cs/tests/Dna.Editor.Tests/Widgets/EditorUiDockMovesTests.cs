// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiDockMovesTests : IDisposable
{
    private const int Width = 1200;
    private const int Height = 700;
    private const int FirstWindowIndex = EditorUi.FixedWindowCount;
    private const float DockSize = 200;
    private const float ButtonInset = 14;
    private const float TitleLeft = 28;
    private const float FloatX = 600;
    private const float FloatY = 200;

    private static readonly Vector2 FirstTab = new(12, 14);

    private readonly EditorUiDock[] _docks = [EditorUiDock.Left, EditorUiDock.Left];
    private readonly bool[] _isOpen = [true, true];
    private float _size = DockSize;
    private float _secondTabLeft;
    private bool _isMoving;
    private int _active;
    private int _scale = 1;

    public EditorUiDockMovesTests()
    {
        LogMessages.Capture();
    }

    private Vector2 SecondTab => new(_secondTabLeft + 12, 14);

    private static Vector2 DockMenuButton => new(DockSize - UiSizes.Space1 - ButtonInset, 14);

    public void Dispose()
    {
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(1, 300, 200, EditorUiDock.Left)]
    [InlineData(1, 1100, 200, EditorUiDock.Right)]
    [InlineData(1, 700, 600, EditorUiDock.Bottom)]
    [InlineData(1, FloatX, FloatY, EditorUiDock.None)]
    [InlineData(2, 1100, 200, EditorUiDock.Right)]
    public void GivenTwoDockedTabs_WhenOneIsDroppedOnATarget_ThenItsWindowMovesThere(
        int scale,
        float x,
        float y,
        EditorUiDock dock)
    {
        InitializeOrSkip();
        _scale = scale;
        ShowTwice();

        Drag(SecondTab, new Vector2(x, y));
        Assert.Equal(EditorUiDock.Left, _docks[1]);
        Release(new Vector2(x, y));

        Assert.Equal([EditorUiDock.Left, dock], _docks);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(100, 400)]
    [InlineData(205, 200)]
    [InlineData(1199, 699)]
    public void GivenTwoDockedTabs_WhenOneIsDroppedOutsideTheTargets_ThenItStaysWhereItWas(float x, float y)
    {
        InitializeOrSkip();
        ShowTwice();

        Drag(SecondTab, new Vector2(x, y));
        Release(new Vector2(x, y));

        Assert.Equal([EditorUiDock.Left, EditorUiDock.Left], _docks);
        Assert.Equal(0, _active);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenAWindowThatWasNeverShown_WhenItsTabIsDropped_ThenItFloatsThere(int scale)
    {
        InitializeOrSkip();
        _scale = scale;
        ShowTwice();

        Drag(SecondTab, new Vector2(FloatX, FloatY));
        Release(new Vector2(FloatX, FloatY));

        AssertIsDropped();
    }

    [Fact]
    public void GivenTwoDockedTabs_WhenOneIsDropped_ThenItsWindowsPositionIsWhereItWasDropped()
    {
        InitializeOrSkip();
        ShowTwice();
        Assert.Equal(Vector2.Zero, EditorUi.GetWindowPosition("Missing"u8));

        Drag(SecondTab, new Vector2(FloatX, FloatY));
        Release(new Vector2(FloatX, FloatY));

        Assert.Equal(new Vector2(FloatX - TitleLeft, FloatY - ButtonInset), EditorUi.GetWindowPosition("Second"u8));
    }

    [Fact]
    public void GivenAWindowThatWasDocked_WhenItsTabIsDropped_ThenItFloatsThereAndFitsItsContent()
    {
        InitializeOrSkip();
        ShowTwice();

        Drag(FirstTab, new Vector2(FloatX, FloatY));
        Release(new Vector2(FloatX, FloatY));

        AssertIsDropped();
        Assert.InRange(Floating.Size.X, 1, DockSize - 40);
    }

    [Fact]
    public void GivenTwoDockedTabs_WhenOneIsDragged_ThenTargetsAreShownMeanwhileAndTheOneUnderTheMouseIsLit()
    {
        InitializeOrSkip();
        ShowTwice();
        Assert.Equal((0, false), CountTargets());

        Drag(SecondTab, SecondTab + new Vector2(3, 0));
        Assert.Equal((0, false), CountTargets());
        Drag(SecondTab, SecondTab + new Vector2(5, 0));
        Assert.Equal((4, false), CountTargets());
        Move(new Vector2(FloatX, FloatY));
        Assert.Equal((4, true), CountTargets());
        Release(new Vector2(FloatX, FloatY));

        Assert.Equal((0, false), CountTargets());
    }

    [Theory]
    [InlineData(1, EditorUiDock.Right)]
    [InlineData(2, EditorUiDock.Bottom)]
    [InlineData(3, EditorUiDock.None)]
    public void GivenADock_WhenAPlaceIsChosenInItsMenu_ThenItsActiveWindowMovesThere(int item, EditorUiDock dock)
    {
        InitializeOrSkip();
        ShowTwice();

        Click(DockMenuButton);
        ShowTwice();
        Click(GetMenuItem(item));

        Assert.Equal([dock, EditorUiDock.Left], _docks);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFloatingWindow_WhenADockIsChosenInItsMenu_ThenItIsDocked()
    {
        InitializeOrSkip();
        _docks[0] = EditorUiDock.None;
        _active = 1;
        ShowTwice();
        ShowTwice();

        Click(Floating.Position + new Vector2(Floating.Size.X - ButtonInset - 20, ButtonInset));
        ShowTwice();
        Click(GetMenuItem(0));

        Assert.Equal([EditorUiDock.Left, EditorUiDock.Left], _docks);
        Assert.True(_isOpen[0]);
    }

    [Fact]
    public void GivenAFocusedDockMenuButton_WhenAPlaceIsChosenWithTheKeys_ThenTheWindowMovesThere()
    {
        InitializeOrSkip();
        ShowTwice();
        KeyDown(Key.Tab);
        KeyDown(Key.Tab);
        KeyDown(Key.Tab);

        KeyDown(Key.Enter);
        Show();
        KeyDown(Key.DownArrow);
        KeyDown(Key.DownArrow);
        KeyDown(Key.Enter);
        Show();

        Assert.Equal([EditorUiDock.Right, EditorUiDock.Left], _docks);
    }

    [Fact]
    public void GivenAWindowThatCannotMove_WhenItIsShown_ThenItHasNoMenuAndItsTitleFitsTighter()
    {
        InitializeOrSkip();
        var isOpen = true;
        var dock = EditorUiDock.None;
        EditorUiTestFrame.Begin(Width, Height, 1);
        ShowPlain(ref isOpen);
        var width = EditorUi.State.Windows[FirstWindowIndex].TitleWidth;
        Assert.False(EditorUi.State.Windows[FirstWindowIndex].HasDockMenu);

        EditorUiTestFrame.Begin(Width, Height, 1);
        Assert.True(EditorUi.BeginWindow(
            "Plain"u8,
            ref isOpen,
            ref dock,
            default));
        EditorUi.EndWindow();

        Assert.Equal(width + 20, EditorUi.State.Windows[FirstWindowIndex].TitleWidth);
    }

    [Fact]
    public void GivenADraggedTab_WhenItIsShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        ShowTwice();
        Drag(SecondTab, new Vector2(FloatX, FloatY));
        ShowTwice();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            Show();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static ref EditorUiWindow Floating
    {
        get
        {
            for (var i = FirstWindowIndex; i < EditorUi.State.Windows.Count; i++)
            {
                ref var window = ref EditorUi.State.Windows[i];
                if (window.HasDockMenu && !window.IsDocked)
                {
                    return ref window;
                }
            }

            throw new InvalidOperationException("No window floats.");
        }
    }

    private static void ShowPlain(ref bool isOpen)
    {
        Assert.True(EditorUi.BeginWindow("Plain"u8, ref isOpen, default));
        EditorUi.EndWindow();
    }

    private static Vector2 GetMenuItem(int index)
    {
        ref readonly var popup = ref EditorUi.State.Windows[0];
        return popup.Position + new Vector2(20, popup.Padding + (UiSizes.RowHeight * (index + 0.5f)));
    }

    private static (int Count, bool IsLit) CountTargets()
    {
        var count = 0;
        var isLit = false;
        for (var i = 0; i < Ui.State.Quads.Count; i++)
        {
            ref readonly var quad = ref Ui.State.Quads[i];
            var size = quad.BottomRight - quad.TopLeft;
            count += quad.Color == UiColors.Scrim ? 1 : 0;
            isLit |= quad.Color == UiColors.Accent && size == new Vector2(6, 2);
        }

        return (count, isLit);
    }

    private void AssertIsDropped()
    {
        Show();
        ref readonly var window = ref Floating;
        Assert.Equal((FloatX - TitleLeft, FloatY - ButtonInset), (window.Position.X, window.Position.Y));
        Assert.False(window.IsHidden);
    }

    private void ShowTwice()
    {
        Show();
        Show();
    }

    private void Show()
    {
        if (_docks[_active] != EditorUiDock.Left)
        {
            _active = 1 - _active;
        }

        EditorUiTestFrame.Begin(Width * _scale, Height * _scale, _scale);
        var first = _docks[0];
        var second = _docks[1];
        EditorUi.BeginDock(EditorUiDock.Left, ref _size);
        ShowTab("First"u8, 0);
        _secondTabLeft = EditorUi.State.Tabs.Left;
        ShowTab("Second"u8, 1);
        EditorUi.EndDock();
        _isMoving = first != _docks[0] || second != _docks[1];
        ShowWindow("First"u8, 0);
        ShowWindow("Second"u8, 1);
    }

    private void ShowTab(ReadOnlySpan<byte> label, int index)
    {
        if (_docks[index] != EditorUiDock.Left)
        {
            return;
        }

        if (EditorUi.Tab(
            label,
            ref _isOpen[index],
            ref _docks[index],
            new EditorUiTabOptions { IsActive = index == _active }))
        {
            _active = index;
        }
    }

    private void ShowWindow(ReadOnlySpan<byte> title, int index)
    {
        if (_docks[index] == EditorUiDock.Left && index != _active)
        {
            return;
        }

        if (_docks[index] is EditorUiDock.Right or EditorUiDock.Bottom && !_isMoving)
        {
            return;
        }

        if (EditorUi.BeginWindow(
            title,
            ref _isOpen[index],
            ref _docks[index],
            default))
        {
            EditorUi.Text("A line"u8);
            _ = EditorUiTestFrame.ShowCollapsedPanel("PANEL"u8);
            EditorUi.EndWindow();
        }
    }

    private void Drag(Vector2 start, Vector2 end)
    {
        Move(start);
        Handle(InputEventType.MouseButtonDown, start);
        Show();
        Move(end);
    }

    private void Move(Vector2 position)
    {
        Handle(InputEventType.MouseMove, position);
        Show();
    }

    private void Release(Vector2 position)
    {
        Handle(InputEventType.MouseButtonUp, position);
        ShowTwice();
    }

    private void Click(Vector2 position)
    {
        Move(position);
        Handle(InputEventType.MouseButtonDown, position);
        Show();
        Release(position);
    }

    private void KeyDown(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = new Vector2(FloatX, FloatY)
        };
        _ = Ui.HandleEvent(inputEvent);
        Show();
    }

    private void Handle(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position * _scale
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
