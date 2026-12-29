// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiCommandFieldTests : IDisposable
{
    private const int Size = 512;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private StringBounded _text;
    private UiRectangle _field;
    private EditorUiCommandKey _key;
    private bool _isAfterPressed;

    public EditorUiCommandFieldTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        _text.Destroy();
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(Key.Enter, EditorUiCommandKey.Enter)]
    [InlineData(Key.KeypadEnter, EditorUiCommandKey.Enter)]
    [InlineData(Key.Tab, EditorUiCommandKey.Tab)]
    [InlineData(Key.UpArrow, EditorUiCommandKey.Up)]
    [InlineData(Key.DownArrow, EditorUiCommandKey.Down)]
    [InlineData(Key.Space, EditorUiCommandKey.None)]
    [InlineData(Key.LeftArrow, EditorUiCommandKey.None)]
    public void GivenAFieldWithText_WhenAKeyIsPressed_ThenACommandKeyIsReturnedInOneFrame(Key key, EditorUiCommandKey expected)
    {
        FocusOrSkip();
        Type('a');

        Press(key, true);
        Show();

        Assert.Equal(expected, _key);
        Assert.Equal("a", Utf8Strings.ToString(_text));
        Show();
        Assert.Equal(EditorUiCommandKey.None, _key);
    }

    [Fact]
    public void GivenAFocusedField_WhenTextAndThenEnterAreTypedInOneFrame_ThenTheTextHasWhatWasTyped()
    {
        FocusOrSkip();

        Type('g');
        Type('o');
        Press(Key.Enter, true);
        Show();

        Assert.Equal(EditorUiCommandKey.Enter, _key);
        Assert.Equal("go", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenATextThatWasReplaced_WhenMoreIsTyped_ThenItGoesAtTheTextsEnd()
    {
        FocusOrSkip();
        Type('a');
        Press(Key.Tab, true);
        Show();
        _text.Clear();
        _ = _text.Append("paused"u8);
        Show();

        Type('!');
        Show();

        Assert.Equal("paused!", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAnEmptyField_WhenTabIsPressed_ThenTheFieldIsLeft()
    {
        FocusOrSkip();

        Press(Key.Tab, true);
        Show();
        Assert.Equal(EditorUiCommandKey.None, _key);
        Press(Key.Enter, true);
        Show();

        Assert.True(_isAfterPressed);
    }

    [Fact]
    public void GivenAFieldWithText_WhenShiftAndTabArePressed_ThenTheFieldIsLeft()
    {
        FocusOrSkip();
        Type('a');
        Show();

        Press(Key.LeftShift, true);
        Press(Key.Tab, true);
        Press(Key.LeftShift, false);
        Show();
        Show();

        Assert.Equal(EditorUiCommandKey.None, _key);
        Assert.False(Input.IsTextWanted);
    }

    [Fact]
    public void GivenATextThatIsNotAlive_WhenTheFieldIsShown_ThenItIsReported()
    {
        InitializeOrSkip();
        _text.Destroy();
        _text = default;

        Show();

        Assert.Contains("isn't alive", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static void Type(int character)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character
        };
        Assert.True(Ui.HandleEvent(inputEvent));
    }

    private static void Press(Key key, bool isDown)
    {
        var inputEvent = new InputEvent
        {
            Type = isDown ? InputEventType.KeyDown : InputEventType.KeyUp,
            Key = key
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void SendMouse(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private void FocusOrSkip()
    {
        InitializeOrSkip();
        Show();
        var middle = _field.Position + (_field.Size / 2);
        SendMouse(InputEventType.MouseMove, middle);
        SendMouse(InputEventType.MouseButtonDown, middle);
        SendMouse(InputEventType.MouseButtonUp, middle);
        Show();
    }

    private void Show()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _key = EditorUi.CommandField(
            "##Command"u8,
            ref _text,
            default);
        _field = EditorUi.State.WindowLayout.LastItem.Rectangle;
        _isAfterPressed = EditorUi.Button("After"u8);
        EditorUi.EndWindow();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
        _text = StringBounded.Create(Memory.Allocator, 16);
    }
}
