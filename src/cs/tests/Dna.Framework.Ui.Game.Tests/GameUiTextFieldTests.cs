// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GameUiTextFieldTests : IDisposable
{
    private StringInline _text;
    private StringInline _lastText;
    private bool _isEntered;
    private bool _isBack;
    private bool _hasTabs;
    private bool _isDialogOpen;
    private int _tab;

    public GameUiTextFieldTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        var messages = LogMessages.Messages.ToArray();
        GameUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
        Assert.Empty(messages);
    }

    [Fact]
    public void WhenTextIsTyped_ThenItIsAddedAtTheEnd()
    {
        InitializeAndShowOrSkip();
        _text = "ab"u8;

        Type("cd");

        Assert.True(_text == "abcd"u8);
        Assert.False(_isEntered);
    }

    [Fact]
    public void WhenBackspaceIsPressed_ThenOneCharacterIsRemovedAndThePlayerDoesNotGoBack()
    {
        InitializeAndShowOrSkip();
        Type("a\u00e9");

        Press(Key.Backspace);

        Assert.True(_text == "a"u8);
        Assert.False(_isBack);
    }

    [Fact]
    public void GivenNoText_WhenBackspaceIsPressed_ThenThePlayerDoesNotGoBack()
    {
        InitializeAndShowOrSkip();

        Press(Key.Backspace);

        Assert.True(_text.IsEmpty);
        Assert.False(_isBack);
    }

    [Fact]
    public void GivenAButtonWithFocus_WhenBackspaceIsPressed_ThenThePlayerGoesBackAndTheTextIsKept()
    {
        InitializeAndShowOrSkip();
        Type("ab");
        Press(Key.DownArrow);

        Press(Key.Backspace);

        Assert.True(_isBack);
        Assert.True(_text == "ab"u8);
    }

    [Fact]
    public void WhenEscapeIsPressed_ThenThePlayerGoesBack()
    {
        InitializeAndShowOrSkip();

        Press(Key.Escape);

        Assert.True(_isBack);
    }

    [Fact]
    public void WhenEnterIsPressed_ThenItIsEnteredForAFrame()
    {
        InitializeAndShowOrSkip();

        Press(Key.Enter);

        Assert.True(_isEntered);
        Show();
        Assert.False(_isEntered);
    }

    [Fact]
    public void WhenSpaceIsPressed_ThenItIsNotEntered()
    {
        InitializeAndShowOrSkip();

        Press(Key.Space);

        Assert.False(_isEntered);
    }

    [Fact]
    public void WhenTheTextIsTooLong_ThenOnlyWholeCharactersThatFitAreKept()
    {
        InitializeAndShowOrSkip();

        Type("123456789012345678901234567890\u00e9");

        Assert.True(_text == "123456789012345678901234567890"u8);
    }

    [Fact]
    public void GivenTabs_WhenALetterThatChangesTheTabIsTyped_ThenTheTabStays()
    {
        _hasTabs = true;
        InitializeAndShowOrSkip();

        Press(Key.E);
        Show();

        Assert.Equal(0, _tab);
    }

    [Fact]
    public void GivenTabs_WhenPageDownIsPressed_ThenTheNextTabIsShown()
    {
        _hasTabs = true;
        InitializeAndShowOrSkip();

        Press(Key.PageDown);
        Show();

        Assert.Equal(1, _tab);
    }

    [Fact]
    public void GivenTabsAndAButtonWithFocus_WhenEIsPressed_ThenTheNextTabIsShown()
    {
        _hasTabs = true;
        InitializeAndShowOrSkip();
        Press(Key.DownArrow);

        Press(Key.E);
        Show();

        Assert.Equal(1, _tab);
    }

    [Fact]
    public void GivenTwoFields_WhenTextIsTyped_ThenOnlyTheOneWithFocusGetsIt()
    {
        InitializeAndShowOrSkip();
        Press(Key.UpArrow);

        Type("ab");

        Assert.True(_text.IsEmpty);
        Assert.True(_lastText == "ab"u8);
    }

    [Fact]
    public void WhenAFieldHasFocus_ThenItAloneHasACaret()
    {
        InitializeAndShowOrSkip();

        Show();

        Assert.Equal(1, CountCarets());
    }

    [Fact]
    public void WhenAButtonHasFocus_ThenThereIsNoCaret()
    {
        InitializeAndShowOrSkip();

        Press(Key.DownArrow);

        Assert.Equal(0, CountCarets());
    }

    [Fact]
    public void WhenADialogIsOpen_ThenThereIsNoCaret()
    {
        InitializeAndShowOrSkip();
        _isDialogOpen = true;

        Show();
        Show();

        Assert.Equal(0, CountCarets());
    }

    private static int CountCarets()
    {
        var count = 0;
        foreach (ref readonly var quad in Ui.State.Shapes.Items)
        {
            count += quad.ShapeBottomRight - quad.ShapeTopLeft == new Vector2(2, 28) ? 1 : 0;
        }

        return count;
    }

    private void InitializeAndShowOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Show();
        Show();
    }

    private void Type(string text)
    {
        UiTestFrame.Type(text);
        Show();
    }

    private void Press(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        Assert.True(Ui.HandleEvent(inputEvent));
        Show();
    }

    private void Show()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Screen"u8);
        if (_hasTabs)
        {
            ShowTabs();
        }

        GameUi.BeginMenu();
        _isEntered = GameUi.MenuTextField("Text"u8, ref _text);
        _ = GameUi.MenuButton("Button"u8);
        _ = GameUi.MenuTextField("Last"u8, ref _lastText);
        _isBack = GameUi.EndMenu("Back"u8);
        _ = GameUi.Dialog("Sure?"u8, "It is asked."u8, "Yes"u8, ref _isDialogOpen);
        GameUi.EndScreen();
    }

    private void ShowTabs()
    {
        GameUi.BeginTabs();
        _tab = GameUi.Tab("First"u8, _tab == 0) ? 0 : _tab;
        _tab = GameUi.Tab("Second"u8, _tab == 1) ? 1 : _tab;
        GameUi.EndTabs();
    }
}
