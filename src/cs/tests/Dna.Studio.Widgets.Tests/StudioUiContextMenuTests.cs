// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiContextMenuTests : IDisposable
{
    private const int Size = 256;
    private const float PopupGap = 2;
    private const int SeparatorsUnderTheFirstMenu = 5;
    private const float PopupInset = UiSizes.Space1 + UiSizes.BorderWidth;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(200, 200)
    };

    private static readonly Vector2 Outside = new(250, 250);

    private UiRectangle _first;
    private UiRectangle _second;
    private UiRectangle _open;
    private bool _isFirstClicked;
    private bool _isFirstMenuOpen;
    private bool _isSecondMenuOpen;
    private bool _isOpenChosen;
    private bool _isSaveChosen;

    public StudioUiContextMenuTests()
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
    public void GivenAWidgetWithAMenu_WhenItIsRightClicked_ThenItsMenuOpensAtThePointer()
    {
        InitializeOrSkip();
        Show();
        var pointer = _first.Position + new Vector2(5, 6);

        RightClick(pointer);
        Show();
        Show();

        Assert.True(_isFirstMenuOpen);
        Assert.False(_isSecondMenuOpen);
        Assert.Equal(pointer + new Vector2(PopupInset, PopupGap + PopupInset), _open.Position);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWidgetWithAMenu_WhenItIsLeftClicked_ThenItsMenuDoesNotOpen()
    {
        InitializeOrSkip();
        Show();

        Click(Middle(_first));
        Show();

        Assert.True(_isFirstClicked);
        Assert.False(_isFirstMenuOpen);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenAnItemIsClicked_ThenTheItemSaysSoAndTheMenuCloses()
    {
        InitializeOrSkip();
        OpenFirstMenu();

        Click(Middle(_open));
        Show();
        Assert.True(_isOpenChosen);
        Show();

        Assert.False(_isFirstMenuOpen);
        Assert.False(_isFirstClicked);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenAnotherWidgetIsRightClicked_ThenItsMenuOpensInstead()
    {
        InitializeOrSkip();
        OpenFirstMenu();

        RightClick(Middle(_second));
        Show();

        Assert.False(_isFirstMenuOpen);
        Assert.True(_isSecondMenuOpen);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenARightClickIsElsewhere_ThenTheMenuCloses()
    {
        InitializeOrSkip();
        OpenFirstMenu();

        RightClick(Outside);
        Show();

        Assert.False(_isFirstMenuOpen);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenALeftClickIsElsewhere_ThenTheMenuCloses()
    {
        InitializeOrSkip();
        OpenFirstMenu();

        Click(Outside);
        Show();

        Assert.False(_isFirstMenuOpen);
    }

    [Fact]
    public void GivenAMenuThatWasClosed_WhenItsWidgetIsRightClicked_ThenTheMenuOpensAgain()
    {
        InitializeOrSkip();
        OpenFirstMenu();
        RightClick(Outside);
        Show();
        Assert.False(_isFirstMenuOpen);

        OpenFirstMenu();

        Assert.True(_isFirstMenuOpen);
    }

    [Theory]
    [InlineData(Key.F10, true)]
    [InlineData(Key.Menu, false)]
    public void GivenAFocusedWidget_WhenAMenuKeyThenDownAndEnterArePressed_ThenItsMenuOpensAndAnItemIsChosen(Key key, bool isWithShift)
    {
        InitializeOrSkip();
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        if (isWithShift)
        {
            _ = Down(Key.LeftShift);
        }

        Assert.True(Down(key));
        _ = Up(Key.LeftShift);
        Show();
        Assert.True(_isFirstMenuOpen);
        Assert.Equal(_first.Position + new Vector2(PopupInset, _first.Size.Y + PopupGap + PopupInset), _open.Position);

        Assert.True(Down(Key.DownArrow));
        Show();
        Assert.True(Down(Key.DownArrow));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isSaveChosen);
        Assert.False(_isFirstClicked);
    }

    [Fact]
    public void GivenAFocusedWidget_WhenF10IsPressedWithoutShift_ThenItIsNotTheUis()
    {
        InitializeOrSkip();
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();

        Assert.False(Down(Key.F10));
        Show();

        Assert.False(_isFirstMenuOpen);
    }

    [Fact]
    public void GivenAMenuOpenedWithAKey_WhenEscapeIsPressed_ThenItClosesAndTheWidgetHasFocusAgain()
    {
        InitializeOrSkip();
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Menu));
        Show();
        Assert.True(_isFirstMenuOpen);

        Assert.True(Down(Key.Escape));
        Show();
        Show();
        Assert.False(_isFirstMenuOpen);
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isFirstClicked);
    }

    [Fact]
    public void GivenAWidgetThatCannotHaveFocus_WhenAContextMenuBeginsAfterIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        StudioUi.Text("Text"u8);

        Assert.False(StudioUi.BeginContextMenu());
        StudioUi.EndWindow();

        Assert.Contains("goes after a widget that can have focus", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAContextMenuBeginsOutsideAWindow_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);

        Assert.False(StudioUi.BeginContextMenu());

        Assert.Contains("StudioUi.BeginContextMenu goes after a widget in a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAContextMenuEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));

        StudioUi.EndContextMenu();
        StudioUi.EndWindow();

        Assert.Contains("StudioUi.EndContextMenu was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static Vector2 Middle(in UiRectangle rectangle)
    {
        return rectangle.Position + (rectangle.Size / 2);
    }

    private static void Click(Vector2 position)
    {
        Send(InputEventType.MouseMove, MouseButton.Left, position);
        Send(InputEventType.MouseButtonDown, MouseButton.Left, position);
        Send(InputEventType.MouseButtonUp, MouseButton.Left, position);
    }

    private static void RightClick(Vector2 position)
    {
        Send(InputEventType.MouseMove, MouseButton.Right, position);
        Send(InputEventType.MouseButtonDown, MouseButton.Right, position);
        Send(InputEventType.MouseButtonUp, MouseButton.Right, position);
    }

    private static void Send(
        InputEventType type,
        MouseButton button,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static bool Down(Key key)
    {
        return SendKey(InputEventType.KeyDown, key);
    }

    private static bool Up(Key key)
    {
        return SendKey(InputEventType.KeyUp, key);
    }

    private static bool SendKey(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private void OpenFirstMenu()
    {
        Show();
        RightClick(Middle(_first));
        Show();
        Show();
        Assert.True(_isFirstMenuOpen);
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _isFirstClicked = StudioUi.Button("First"u8);
        _first = StudioUi.State.WindowLayout.LastItem.Rectangle;
        _isOpenChosen = false;
        _isSaveChosen = false;
        _isFirstMenuOpen = StudioUi.BeginContextMenu();
        if (_isFirstMenuOpen)
        {
            _isOpenChosen = StudioUi.MenuItem("Open"u8);
            _open = StudioUi.State.PopupLayout.LastItem.Rectangle;
            _isSaveChosen = StudioUi.MenuItem("Save"u8);
            StudioUi.EndContextMenu();
        }

        for (var i = 0; i < SeparatorsUnderTheFirstMenu; i++)
        {
            StudioUi.Separator();
        }

        _ = StudioUi.Button("Second"u8);
        _second = StudioUi.State.WindowLayout.LastItem.Rectangle;
        _isSecondMenuOpen = StudioUi.BeginContextMenu();
        if (_isSecondMenuOpen)
        {
            _ = StudioUi.MenuItem("Delete"u8);
            StudioUi.EndContextMenu();
        }

        StudioUi.EndWindow();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
    }
}
