// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiTextFieldTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const float PaddingX = UiSizes.Space2;
    private const int CaretRoom = 3;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private StringBounded _text;
    private UiRectangle _field;
    private UiRectangle _after;
    private bool _isChanged;
    private bool _isInForm;
    private bool _isFieldHidden;

    public StudioUiTextFieldTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        _text.Destroy();
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAFieldThatWasClicked_WhenTextIsTyped_ThenItGoesInTheField()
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

    [Theory]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.DownArrow)]
    public void GivenAFieldWithOneRow_WhenUpOrDownIsPressed_ThenTypingStaysWhereItWas(Key key)
    {
        InitializeOrSkip(16);
        _ = _text.Append("ab"u8);
        FocusAtTheEnd();
        Press(Key.LeftArrow);

        Press(key);
        TypeAndShow('|');

        Assert.Equal("a|b", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFieldWithOneRow_WhenALineBreakIsPasted_ThenItIsLeftOut()
    {
        InitializeOrSkip(16);
        Focus();

        Assert.True(Type('a'));
        Assert.True(Type('\n'));
        Assert.True(Type('b'));
        Show();

        Assert.Equal("ab", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFieldWithoutFocus_WhenTextIsTypedAndKeysArePressed_ThenTheyAreTheGames()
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
    public void GivenAFocusedField_WhenKeysArePressed_ThenTheyAreTheUisAndTextIsWantedUntilEscape()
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
    public void GivenAFocusedField_WhenItIsNoLongerShown_ThenItWantsNoText()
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
    public void GivenAFocusedField_WhenArrowsArePressedInOneFrame_ThenTheyMoveOverWholeCharacters()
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
    public void GivenAFocusedField_WhenBackspaceAndDeleteArePressed_ThenTheyRemoveWholeCharacters()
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
    public void GivenAFocusedField_WhenArrowsHomeAndEndArePressed_ThenTheyMoveWhereTypingGoes()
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
    public void GivenAFieldWithText_WhenItIsClicked_ThenTypingGoesAtTheNearestCharacter()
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
    public void GivenATextThatIsAlmostFull_WhenCharactersAreTyped_ThenThoseThatDoNotFitAreLeftOut()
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
    public void GivenAFocusedField_WhenALongTextIsTyped_ThenItScrollsSoWhereTypingGoesIsSeen()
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
    public void GivenNoForm_WhenAFieldIsShown_ThenItFillsTheRowWithItsLabelAtItsRight()
    {
        InitializeOrSkip(16);

        Show();

        var labelWidth = Ui.MeasureText("Name"u8).X;
        var layout = StudioUi.State.WindowLayout;
        Assert.Equal(layout.ContentWidth - UiSizes.LabelGap - labelWidth, _field.Size.X);
        Assert.Equal(_field.Position.Y + _field.Size.Y + UiSizes.Space1, _after.Position.Y);
    }

    [Fact]
    public void GivenAForm_WhenAFieldIsShown_ThenItsLabelIsInTheLabelColumn()
    {
        InitializeOrSkip(16);
        _isInForm = true;

        Show();

        var layout = StudioUi.State.WindowLayout;
        Assert.Equal(layout.ContentTopLeft.X + layout.FormLabelWidth + UiSizes.LabelGap, _field.Position.X);
    }

    [Fact]
    public void GivenAnEmptyField_WhenItIsDrawnWithAndWithoutFocus_ThenItHasItsPlaceholderInBothAndACaretOnlyWithFocus()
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
        Assert.Equal(GetBrightestInText(unfocused, CaretRoom), GetBrightestInText(focused, CaretRoom));
    }

    [Fact]
    public void GivenAFocusedField_WhenArrowsHomeAndEndArePressedWithShift_ThenTypingReplacesWhatTheySelect()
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
    public void GivenASelection_WhenAnArrowIsPressedWithoutShift_ThenTheSelectionEndsAtItsSide()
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
    public void GivenASelection_WhenDeleteOrBackspaceIsPressed_ThenOnePressRemovesIt()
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
    public void GivenAFocusedField_WhenSelectAllCopyAndCutAreUsed_ThenTheyWorkOnTheSelection()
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
        ref var copied = ref Display.Copied;
        Assert.Equal("aéb"u8, ((ReadOnlySpan<byte>)copied.Text)[..copied.TextLength]);
        Assert.True(Command(InputTextCommand.Cut));
        Show();

        Assert.True(_isChanged);
        Assert.Equal(string.Empty, Utf8Strings.ToString(_text));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFieldWithoutFocus_WhenTextCommandsAreUsed_ThenTheyAreTheGames()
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
    public void GivenAFullText_WhenAllOfItIsSelectedAndTypedOver_ThenWhatIsTypedFits()
    {
        InitializeOrSkip(4);
        _ = _text.Append("abcd"u8);
        FocusAtTheEnd();

        Assert.True(Command(InputTextCommand.SelectAll));
        TypeAndShow('x');

        Assert.Equal("x", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFieldWithText_WhenTheMouseIsDraggedOverIt_ThenItsTextIsSelected()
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
    public void GivenASelection_WhenItIsDrawnWithAndWithoutFocus_ThenItHasTheToggleOnFillAndNoCaretOnlyWithIt()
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

    [Theory]
    [InlineData(Key.LeftAlt)]
    [InlineData(Key.RightAlt)]
    [InlineData(Key.LeftControl)]
    [InlineData(Key.RightControl)]
    public void GivenAFocusedField_WhenArrowsArePressedWithAWordKey_ThenTheyMoveByWord(Key wordKey)
    {
        InitializeOrSkip(32);
        _ = _text.Append("aB_9c cd.héllo"u8);
        FocusAtTheEnd();

        HoldKey(wordKey, true);
        Press(Key.LeftArrow);
        TypeAndShow('<');
        Press(Key.LeftArrow);
        Press(Key.LeftArrow);
        TypeAndShow('>');
        Press(Key.RightArrow);
        Press(Key.RightArrow);
        HoldKey(wordKey, false);
        TypeAndShow('|');
        Press(Key.LeftArrow);
        TypeAndShow('-');

        Assert.Equal(">aB_9c cd-|.<héllo", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFocusedField_WhenAnArrowIsPressedWithShiftAndAWordKey_ThenItSelectsByWord()
    {
        InitializeOrSkip(16);
        _ = _text.Append("one two"u8);
        FocusAtTheEnd();

        HoldKey(Key.LeftShift, true);
        HoldKey(Key.LeftAlt, true);
        Press(Key.LeftArrow);
        HoldKey(Key.LeftAlt, false);
        HoldKey(Key.LeftShift, false);
        TypeAndShow('x');

        Assert.Equal("one x", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFocusedField_WhenBackspaceAndDeleteArePressedWithAWordKey_ThenEachRemovesAWord()
    {
        InitializeOrSkip(32);
        _ = _text.Append("one two.three"u8);
        FocusAtTheEnd();

        HoldKey(Key.LeftControl, true);
        Press(Key.Backspace);
        Assert.Equal("one two.", Utf8Strings.ToString(_text));
        Press(Key.Home);
        Press(Key.Delete);
        HoldKey(Key.LeftControl, false);
        Assert.Equal(" two.", Utf8Strings.ToString(_text));
        Press(Key.Delete);

        Assert.Equal("two.", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFieldWithText_WhenItIsDoubleClicked_ThenTheWordOrTheRunOfSpacesOrPunctuationIsSelected()
    {
        InitializeOrSkip(32);
        _ = _text.Append("one  ..two héllo"u8);
        Show();

        DoubleClickAfter("one  ..two"u8);
        TypeAndShow('x');
        Assert.Equal("one  ..x héllo", Utf8Strings.ToString(_text));
        DoubleClickAfter("one "u8);
        TypeAndShow('_');
        Assert.Equal("one_..x héllo", Utf8Strings.ToString(_text));
        DoubleClickAfter("one_."u8);
        TypeAndShow('/');
        Assert.Equal("one_/x héllo", Utf8Strings.ToString(_text));
        DoubleClickAfter("one_/x hé"u8);
        TypeAndShow('y');

        Assert.Equal("one_/x y", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFieldWithText_WhenTheMouseIsDraggedAfterADoubleClick_ThenTheWordStaysSelected()
    {
        InitializeOrSkip(32);
        _ = _text.Append("one two three"u8);
        Show();
        var two = GetTextPosition("one t"u8);

        Click(two);
        Show();
        Send(InputEventType.MouseButtonDown, two);
        Show();
        Send(InputEventType.MouseMove, _field.Position + new Vector2(_field.Size.X - 2, two.Y - _field.Position.Y));
        Show();
        Send(InputEventType.MouseButtonUp, _field.Position + new Vector2(_field.Size.X - 2, two.Y - _field.Position.Y));
        Show();
        TypeAndShow('x');

        Assert.Equal("one x three", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenATextThatIsNotAlive_WhenItsFieldIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip(16);
        var text = default(StringBounded);
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));

        Assert.False(StudioUi.TextField("Name"u8, ref text));
        StudioUi.EndWindow();

        Assert.Contains("isn't alive", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static int Brightness(uint pixel)
    {
        return (int)(pixel & 0xFF) + (int)((pixel >> 8) & 0xFF) + (int)((pixel >> 16) & 0xFF);
    }

    private int GetBrightestInText(uint[] pixels, int inset = 0)
    {
        var brightest = 0;
        var top = (int)_field.Position.Y + 4;
        var bottom = (int)(_field.Position.Y + _field.Size.Y) - 4;
        var left = (int)(_field.Position.X + PaddingX) + inset;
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
        HoldKey(Key.LeftShift, isDown);
    }

    private static void HoldKey(Key key, bool isDown)
    {
        var inputEvent = new InputEvent
        {
            Type = isDown ? InputEventType.KeyDown : InputEventType.KeyUp,
            Key = key,
            MousePosition = Outside
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private Vector2 GetTextPosition(ReadOnlySpan<byte> before)
    {
        return new Vector2(_field.Position.X + PaddingX + Ui.MeasureText(before).X - 1, Middle(_field).Y);
    }

    private void DoubleClickAfter(ReadOnlySpan<byte> before)
    {
        var position = GetTextPosition(before);
        Click(position);
        Show();
        Click(position);
        Show();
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
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Before"u8);
        if (_isInForm)
        {
            StudioUi.BeginForm();
        }

        if (!_isFieldHidden)
        {
            var options = new StudioUiTextFieldOptions { Placeholder = "Search"u8 };
            _isChanged = StudioUi.TextField(
                "Name"u8,
                ref _text,
                options);
            _field = StudioUi.State.WindowLayout.LastItem.Rectangle;
        }
        if (_isInForm)
        {
            StudioUi.EndForm();
        }

        _ = StudioUi.Button("After"u8);
        _after = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.EndWindow();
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
        Assert.False(StudioUi.Initialize().IsError);
        _text = StringBounded.Create(Memory.Allocator, capacity);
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
