// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiContextMenuTests : IDisposable
{
    private const int Size = 256;
    private const float PopupGap = 2;
    private const int SeparatorsUnderTheFirstMenu = 5;
    private const float PopupInset = UiSizes.Space1 + UiSizes.BorderWidth;

    private static readonly UiWindowOptions WindowOptions = new()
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

    public UiContextMenuTests()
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
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.Text("Text"u8);

        Assert.False(Ui.BeginContextMenu());
        Ui.EndWindow();

        Assert.Contains("goes after a widget that can have focus", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAContextMenuBeginsOutsideAWindow_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Assert.False(Ui.BeginContextMenu());

        Assert.Contains("Ui.BeginContextMenu goes after a widget in a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAContextMenuEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        Ui.EndContextMenu();
        Ui.EndWindow();

        Assert.Contains("Ui.EndContextMenu was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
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
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        _isFirstClicked = Ui.Button("First"u8);
        _first = Ui.State.WindowLayout.LastItem.Rectangle;
        _isOpenChosen = false;
        _isSaveChosen = false;
        _isFirstMenuOpen = Ui.BeginContextMenu();
        if (_isFirstMenuOpen)
        {
            _isOpenChosen = Ui.MenuItem("Open"u8);
            _open = Ui.State.PopupLayout.LastItem.Rectangle;
            _isSaveChosen = Ui.MenuItem("Save"u8);
            Ui.EndContextMenu();
        }

        for (var i = 0; i < SeparatorsUnderTheFirstMenu; i++)
        {
            Ui.Separator();
        }

        _ = Ui.Button("Second"u8);
        _second = Ui.State.WindowLayout.LastItem.Rectangle;
        _isSecondMenuOpen = Ui.BeginContextMenu();
        if (_isSecondMenuOpen)
        {
            _ = Ui.MenuItem("Delete"u8);
            Ui.EndContextMenu();
        }

        Ui.EndWindow();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
