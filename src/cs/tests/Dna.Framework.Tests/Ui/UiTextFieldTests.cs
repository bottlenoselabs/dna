// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiTextFieldTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const float LabelSpacing = UiSizes.Space2;
    private const float PaddingX = UiSizes.Space2;

    private static readonly UiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private StringFixed _text;
    private UiRectangle _field;
    private UiRectangle _after;
    private bool _isChanged;
    private bool _isInForm;
    private bool _isFieldHidden;

    public UiTextFieldTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        _text.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void AClickGivesTheFieldFocusAndWhatsTypedGoesInIt()
    {
        InitializeOrSkip(16);
        Focus();

        Assert.True(Type('a'));
        Assert.True(Type(0xE9));
        Show();

        Assert.True(_isChanged);
        Assert.Equal("aé", Utf8Strings.ToString(_text));
        Show();
        Assert.False(_isChanged);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WithoutFocusTextAndKeysAreTheGames()
    {
        InitializeOrSkip(16);
        Show();

        Assert.False(Type('a'));
        Assert.False(Down(Key.A));
        Show();

        Assert.Equal(string.Empty, Utf8Strings.ToString(_text));
        Assert.False(Input.IsTextWanted);
    }

    [Fact]
    public void WhileTheFieldHasFocusEveryKeyIsTheUisAndTextIsWanted()
    {
        InitializeOrSkip(16);
        Focus();

        Assert.True(Down(Key.A));
        Assert.True(Down(Key.F5));
        Show();
        Assert.True(Input.IsTextWanted);
        Assert.True(Down(Key.Escape));
        Show();
        Show();

        Assert.False(Input.IsTextWanted);
        Assert.False(Down(Key.A));
    }

    [Fact]
    public void AFieldThatIsntShownWantsNoText()
    {
        InitializeOrSkip(16);
        Focus();
        _isFieldHidden = true;
        Show();
        Show();

        Assert.False(Input.IsTextWanted);
        Assert.False(Down(Key.A));
        Assert.False(Type('a'));
    }

    [Fact]
    public void ArrowsPressedInOneFrameMoveOverWholeCharacters()
    {
        InitializeOrSkip(16);
        _ = _text.Append("aéb"u8);
        FocusAtTheEnd();

        Assert.True(Down(Key.LeftArrow));
        Assert.True(Down(Key.LeftArrow));
        TypeAndShow('<');
        Assert.True(Down(Key.RightArrow));
        TypeAndShow('>');

        Assert.Equal("a<é>b", Utf8Strings.ToString(_text));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void BackspaceAndDeleteRemoveWholeCharacters()
    {
        InitializeOrSkip(16);
        _ = _text.Append("aébé"u8);
        FocusAtTheEnd();

        Press(Key.Backspace);
        Assert.Equal("aéb", Utf8Strings.ToString(_text));
        Press(Key.Backspace);
        Assert.Equal("aé", Utf8Strings.ToString(_text));
        Press(Key.Home);
        Press(Key.Delete);
        Assert.Equal("é", Utf8Strings.ToString(_text));
        Press(Key.Delete);

        Assert.Equal(string.Empty, Utf8Strings.ToString(_text));
        Press(Key.Backspace);
        Press(Key.Delete);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void TheArrowsHomeAndEndMoveWhereTypingGoes()
    {
        InitializeOrSkip(16);
        _ = _text.Append("aéb"u8);
        FocusAtTheEnd();

        Press(Key.LeftArrow);
        Press(Key.LeftArrow);
        TypeAndShow('x');
        Press(Key.Home);
        TypeAndShow('<');
        Press(Key.RightArrow);
        TypeAndShow('-');
        Press(Key.End);
        TypeAndShow('>');
        Press(Key.RightArrow);
        TypeAndShow('!');

        Assert.Equal("<a-xéb>!", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void AClickPutsWhereTypingGoesAtTheNearestCharacter()
    {
        InitializeOrSkip(16);
        _ = _text.Append("abc"u8);
        Show();

        Click(new Vector2(_field.Position.X + PaddingX + 1, Middle(_field).Y));
        Show();
        TypeAndShow('x');

        Assert.Equal("xabc", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void WhatDoesntFitInTheTextIsLeftOut()
    {
        InitializeOrSkip(4);
        _ = _text.Append("abc"u8);
        FocusAtTheEnd();

        TypeAndShow(0xE9);
        Assert.Equal("abc", Utf8Strings.ToString(_text));
        TypeAndShow('d');
        TypeAndShow('e');

        Assert.Equal("abcd", Utf8Strings.ToString(_text));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void LongTextScrollsSoWhereTypingGoesIsSeen()
    {
        InitializeOrSkip(256);
        FocusAtTheEnd();
        for (var i = 0; i < 80; i++)
        {
            Assert.True(Type('w'));
        }

        Show();
        Show();
        var endScroll = GetScroll();
        Press(Key.Home);
        Show();

        Assert.True(endScroll > 0);
        Assert.Equal(0, GetScroll());
    }

    [Fact]
    public void OutsideAFormTheFieldFillsTheRowWithItsLabelAtItsRight()
    {
        InitializeOrSkip(16);
        Show();

        var labelWidth = Ui.MeasureText("Name"u8).X;
        var layout = Ui.State.WindowLayout;
        Assert.Equal(layout.ContentWidth - LabelSpacing - labelWidth, _field.Size.X);
        Assert.Equal(_field.Position.Y + _field.Size.Y + UiSizes.Space1, _after.Position.Y);
    }

    [Fact]
    public void InAFormTheLabelIsInTheLabelColumn()
    {
        InitializeOrSkip(16);
        _isInForm = true;
        Show();

        var layout = Ui.State.WindowLayout;
        Assert.Equal(layout.ContentTopLeft.X + layout.FormLabelWidth + UiSizes.Space1, _field.Position.X);
    }

    [Fact]
    public void ThePlaceholderAndTheCaretShowOnlyWhenTheyShould()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(16);
        Show();
        var unfocused = DrawAndRead();
        Focus();
        Send(InputEventType.MouseMove, Outside);
        Show();

        var focused = DrawAndRead();

        var caret = new Vector2(_field.Position.X + PaddingX, Middle(_field).Y);
        var pixel = ((int)caret.Y * Size) + (int)caret.X;
        Assert.Equal(ToPixel(UiColors.Text), focused[pixel] & 0xFFFFFF);
        Assert.NotEqual(ToPixel(UiColors.Text), unfocused[pixel] & 0xFFFFFF);
        var placeholderBrightness = GetBrightestInText(unfocused);
        Assert.True(placeholderBrightness > Brightness(ToPixel(UiColors.BackgroundViewport)));
        Assert.True(placeholderBrightness <= Brightness(ToPixel(UiColors.TextMuted)));
    }

    [Fact]
    public void ShiftWithTheArrowsHomeAndEndSelectsAndTypingReplacesTheSelection()
    {
        InitializeOrSkip(16);
        _ = _text.Append("abcd"u8);
        FocusAtTheEnd();

        HoldShift(true);
        Press(Key.LeftArrow);
        Press(Key.LeftArrow);
        HoldShift(false);
        TypeAndShow('x');
        Assert.Equal("abx", Utf8Strings.ToString(_text));
        HoldShift(true);
        Press(Key.Home);
        HoldShift(false);
        TypeAndShow('y');

        Assert.Equal("y", Utf8Strings.ToString(_text));
        HoldShift(true);
        Press(Key.Home);
        Press(Key.End);
        HoldShift(false);
        TypeAndShow('z');
        Assert.Equal("yz", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void AnArrowWithoutShiftEndsTheSelectionAtItsSide()
    {
        InitializeOrSkip(16);
        _ = _text.Append("abcd"u8);
        FocusAtTheEnd();

        HoldShift(true);
        Press(Key.LeftArrow);
        Press(Key.LeftArrow);
        HoldShift(false);
        Press(Key.LeftArrow);
        TypeAndShow('x');
        HoldShift(true);
        Press(Key.RightArrow);
        HoldShift(false);
        Press(Key.RightArrow);
        TypeAndShow('y');

        Assert.Equal("abxcyd", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void BackspaceOrDeleteRemovesTheSelectionWithOnePress()
    {
        InitializeOrSkip(16);
        _ = _text.Append("abcdef"u8);
        FocusAtTheEnd();
        Press(Key.Home);
        Press(Key.RightArrow);
        HoldShift(true);
        Press(Key.RightArrow);
        HoldShift(false);

        Assert.True(Down(Key.Delete));
        Assert.True(Down(Key.Delete));
        Show();
        Assert.Equal("adef", Utf8Strings.ToString(_text));
        HoldShift(true);
        Press(Key.RightArrow);
        HoldShift(false);
        Assert.True(Down(Key.Backspace));
        Assert.True(Down(Key.Backspace));
        Show();

        Assert.Equal("ef", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void SelectAllCopyAndCutWorkOnTheSelection()
    {
        InitializeOrSkip(16);
        _ = _text.Append("aéb"u8);
        FocusAtTheEnd();

        Assert.True(Command(InputTextCommand.Copy));
        Show();
        Assert.False(_isChanged);
        Assert.True(Command(InputTextCommand.Cut));
        Show();
        Assert.False(_isChanged);
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Command(InputTextCommand.Copy));
        Show();
        Assert.False(_isChanged);
        Assert.Equal("aéb", Utf8Strings.ToString(_text));
        Assert.True(Command(InputTextCommand.Cut));
        Show();

        Assert.True(_isChanged);
        Assert.Equal(string.Empty, Utf8Strings.ToString(_text));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WithoutFocusTextCommandsAreTheGames()
    {
        InitializeOrSkip(16);
        _ = _text.Append("ab"u8);
        Show();

        Assert.False(Command(InputTextCommand.SelectAll));
        Assert.False(Command(InputTextCommand.Cut));
        Show();
        Assert.Equal("ab", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void TypingOverASelectionFitsInAFullText()
    {
        InitializeOrSkip(4);
        _ = _text.Append("abcd"u8);
        FocusAtTheEnd();

        Assert.True(Command(InputTextCommand.SelectAll));
        TypeAndShow('x');

        Assert.Equal("x", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void DraggingTheMouseSelects()
    {
        InitializeOrSkip(16);
        _ = _text.Append("abcdef"u8);
        Show();
        var textLeft = _field.Position.X + PaddingX;
        var y = Middle(_field).Y;

        Send(InputEventType.MouseMove, new Vector2(textLeft, y));
        Send(InputEventType.MouseButtonDown, new Vector2(textLeft, y));
        Show();
        Send(InputEventType.MouseMove, new Vector2(_field.Position.X + _field.Size.X + 50, y));
        Show();
        Send(InputEventType.MouseButtonUp, new Vector2(_field.Position.X + _field.Size.X + 50, y));
        Show();
        TypeAndShow('x');

        Assert.Equal("x", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void SelectedTextHasTheToggleOnFillAndNoCaretOnlyWhileTheFieldHasFocus()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(16);
        _ = _text.Append("        "u8);
        FocusAtTheEnd();
        HoldShift(true);
        Press(Key.Home);
        HoldShift(false);
        Send(InputEventType.MouseMove, Outside);
        Show();

        var selected = DrawAndRead();
        Assert.True(Down(Key.Escape));
        Show();
        var unfocused = DrawAndRead();

        var textLeft = _field.Position.X + PaddingX;
        var caret = new Vector2(textLeft, Middle(_field).Y);
        var inside = caret + new Vector2(8, 0);
        var insidePixel = ((int)inside.Y * Size) + (int)inside.X;
        Assert.Equal(ToPixel(UiColors.ToggleOn), selected[insidePixel] & 0xFFFFFF);
        Assert.NotEqual(ToPixel(UiColors.ToggleOn), unfocused[insidePixel] & 0xFFFFFF);
        Assert.NotEqual(ToPixel(UiColors.Text), selected[((int)caret.Y * Size) + (int)caret.X] & 0xFFFFFF);
    }

    [Fact]
    public void ATextThatIsntAliveIsAProblem()
    {
        InitializeOrSkip(16);
        var text = default(StringFixed);
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        Assert.False(Ui.TextField("Name"u8, ref text));
        Ui.EndWindow();

        Assert.Contains("isn't alive", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static int Brightness(uint pixel)
    {
        return (int)(pixel & 0xFF) + (int)((pixel >> 8) & 0xFF) + (int)((pixel >> 16) & 0xFF);
    }

    private int GetBrightestInText(uint[] pixels)
    {
        var brightest = 0;
        var top = (int)_field.Position.Y + 4;
        var bottom = (int)(_field.Position.Y + _field.Size.Y) - 4;
        var left = (int)(_field.Position.X + PaddingX);
        var right = (int)(_field.Position.X + _field.Size.X - PaddingX);
        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                brightest = Math.Max(brightest, Brightness(pixels[(y * Size) + x]));
            }
        }

        return brightest;
    }

    private static float GetScroll()
    {
        foreach (var entry in Ui.State.WidgetStates)
        {
            return entry.Value.Y;
        }

        return -1;
    }

    private static Vector2 Middle(in UiRectangle rectangle)
    {
        return rectangle.Position + (rectangle.Size / 2);
    }

    private static uint ToPixel(Vector4 color)
    {
        return (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
    }

    private static void Click(Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
        Send(InputEventType.MouseButtonDown, position);
        Send(InputEventType.MouseButtonUp, position);
    }

    private static void Send(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static bool Type(int character)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static bool Command(InputTextCommand command)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.TextCommand,
            TextCommand = command,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static void HoldShift(bool isDown)
    {
        var inputEvent = new InputEvent
        {
            Type = isDown ? InputEventType.KeyDown : InputEventType.KeyUp,
            Key = Key.LeftShift,
            MousePosition = Outside
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private void TypeAndShow(int character)
    {
        Assert.True(Type(character));
        Show();
    }

    private void Press(Key key)
    {
        Assert.True(Down(key));
        Show();
    }

    private void Focus()
    {
        Show();
        Click(Middle(_field));
        Show();
    }

    private void FocusAtTheEnd()
    {
        Show();
        Click(_field.Position + _field.Size - new Vector2(2, UiSizes.RowHeight / 2));
        Show();
    }

    private void Show()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        _ = Ui.Button("Before"u8);
        if (_isInForm)
        {
            Ui.BeginForm();
        }

        if (!_isFieldHidden)
        {
            var options = new UiTextFieldOptions { Placeholder = "Search"u8 };
            _isChanged = Ui.TextField(
                "Name"u8,
                ref _text,
                options);
            _field = Ui.State.WindowLayout.LastItem.Rectangle;
        }
        if (_isInForm)
        {
            Ui.EndForm();
        }

        _ = Ui.Button("After"u8);
        _after = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.EndWindow();
    }

    private void InitializeOrSkip(int capacity)
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _text = StringFixed.Create(Memory.Allocator, capacity);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        _completionValue++;
        GpuDevice.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
