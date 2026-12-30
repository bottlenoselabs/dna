// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiMultilineFieldTests : IDisposable
{
    private const int Size = 512;
    private const int Capacity = 256;
    private const float PaddingX = UiSizes.Space2;
    private const float PaddingY = UiSizes.Space1;
    private const float RowHeight = UiTextStyles.LabelLineHeight;
    private const float TextTopInRow = (RowHeight - UiTextStyles.LabelHeight) / 2;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private StringBounded _text;
    private UiRectangle _field;
    private StudioUiCommandKey _key;
    private bool _isAfterPressed;
    private bool _isInForm;
    private UiQuad[] _quads = [];

    public StudioUiMultilineFieldTests()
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAFieldHasTwoRows_ThenItIsHighEnoughForThem(bool isInForm)
    {
        InitializeOrSkip(string.Empty);
        _isInForm = isInForm;

        Show();

        Assert.Equal((RowHeight * 2) + (PaddingY * 2), _field.Size.Y);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    public void GivenAFocusedField_WhenEnterIsPressedBetweenCharactersInOneFrame_ThenALineStartsThere(Key key)
    {
        FocusOrSkip(string.Empty);

        Type('a');
        Press(key);
        Type('b');
        Show();

        Assert.Equal("a\nb", Utf8Strings.ToString(_text));
        Assert.Equal(StudioUiCommandKey.None, _key);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.LeftControl)]
    [InlineData(Key.RightControl)]
    [InlineData(Key.LeftSuper)]
    [InlineData(Key.RightSuper)]
    public void GivenAFocusedField_WhenEnterIsPressedWithControlOrCommand_ThenItIsTheCommand(Key heldKey)
    {
        FocusOrSkip("one");

        Press(heldKey);
        Press(Key.Enter);
        Release(heldKey);
        Show();

        Assert.Equal(StudioUiCommandKey.Enter, _key);
        Assert.Equal("one", Utf8Strings.ToString(_text));
    }

    [Theory]
    [InlineData(Key.LeftControl)]
    [InlineData(Key.RightControl)]
    [InlineData(Key.LeftSuper)]
    [InlineData(Key.RightSuper)]
    public void GivenControlOrCommandWasReleased_WhenEnterIsPressed_ThenALineStarts(Key heldKey)
    {
        FocusOrSkip("one");
        Press(heldKey);
        Release(heldKey);

        Press(Key.Enter);
        Show();

        Assert.Equal(StudioUiCommandKey.None, _key);
        Assert.Equal("one\n", Utf8Strings.ToString(_text));
    }

    [Theory]
    [InlineData("one\ntwo", 1, Key.UpArrow, "one|\ntwo")]
    [InlineData("one\ntwo", 0, Key.DownArrow, "one\ntwo|")]
    [InlineData("one\ntwo", 0, Key.UpArrow, "|one\ntwo")]
    [InlineData("one\ntwo", 1, Key.DownArrow, "one\ntwo|")]
    [InlineData("one\n\ntwo", 1, Key.DownArrow, "one\n\n|two")]
    [InlineData("one\ntwo", 1, Key.Home, "one\n|two")]
    [InlineData("one\ntwo", 0, Key.End, "one|\ntwo")]
    [InlineData("one\ntwo", 0, Key.Home, "|one\ntwo")]
    public void GivenAFieldWithLines_WhenAKeyIsPressed_ThenTypingGoesWhereItMovesInThem(
        string text,
        int row,
        Key key,
        string expected)
    {
        FocusOrSkip(text);
        Click(GetEndOfRow(row));

        Press(key);
        Show();
        Assert.Equal(StudioUiCommandKey.None, _key);
        Type('|');
        Show();

        Assert.Equal(expected, Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenTheStartOfTheLastRow_WhenDownIsPressed_ThenTypingGoesAtTheTextsEnd()
    {
        FocusOrSkip("one\ntwo");
        Click(GetStartOfRow(1));

        Press(Key.DownArrow);
        Show();
        Type('|');
        Show();

        Assert.Equal("one\ntwo|", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAScrolledField_WhenUpIsPressedInItsFirstRow_ThenItScrollsUp()
    {
        FocusOrSkip("one\ntwo\nsix");
        Click(GetEndOfRow(1));
        Press(Key.DownArrow);
        Show();

        Press(Key.UpArrow);
        Press(Key.UpArrow);
        Show();

        Assert.Equal(GetRowTop(0), GetCaret().ShapeTopLeft.Y);
        Assert.Equal("onetwo".Length, CountCharacters());
    }

    [Fact]
    public void GivenAWordLongerThanARow_WhenMoreThanItsFirstRowIsSelected_ThenNoLineBreakIsShown()
    {
        var word = new string('m', 60);
        FocusOrSkip(word);
        var charactersInARow = CountCharactersInRow(0);
        var width = Ui.MeasureText(Encoding.UTF8.GetBytes(word[..charactersInARow])).X;
        Click(GetStartOfRow(0));

        Press(Key.LeftShift);
        Press(Key.DownArrow);
        Press(Key.RightArrow);
        Release(Key.LeftShift);
        Show();

        var selected = GetQuads(UiColors.ToggleOn)[0];
        Assert.Equal(width, selected.ShapeBottomRight.X - selected.ShapeTopLeft.X, 0.01f);
    }

    [Fact]
    public void GivenAWordLongerThanARow_WhenEndIsPressedInItsFirst_ThenTypingStaysInThatRow()
    {
        var word = new string('m', 60);
        FocusOrSkip(word);
        Click(GetStartOfRow(0));

        Press(Key.End);
        Show();
        var caretAtTheEnd = GetCaret();
        Press(Key.End);
        Show();

        Assert.Equal(GetRowTop(0), caretAtTheEnd.ShapeTopLeft.Y);
        Assert.Equal(caretAtTheEnd.ShapeTopLeft, GetCaret().ShapeTopLeft);
        Assert.True(caretAtTheEnd.ShapeTopLeft.X > _field.Position.X + (_field.Size.X / 2));
    }

    [Fact]
    public void WhenALineIsLongerThanARow_ThenItGoesOnInTheNextWithoutTheSpaceBetweenThem()
    {
        var first = new string('m', 20);
        var second = new string('n', 20);
        FocusOrSkip($"{first} {second}");
        Click(GetStartOfRow(1));

        Type('|');
        Show();

        Assert.Equal($"{first} |{second}", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenTextThatEndsWithALineBreak_WhenItHasFocus_ThenTheCaretIsInTheEmptyRow()
    {
        FocusOrSkip("one\n");
        Click(GetEndOfRow(1));

        var caret = GetCaret();

        Assert.Equal(_field.Position.X + PaddingX, caret.ShapeTopLeft.X);
        Assert.Equal(GetRowTop(1), caret.ShapeTopLeft.Y);
    }

    [Fact]
    public void GivenALineWithWords_WhenOneInTheSecondRowIsDoubleClicked_ThenItIsSelected()
    {
        FocusOrSkip("one\ntwo six");
        var position = GetStartOfRow(1) + new Vector2(Ui.MeasureText("two s"u8).X, 0);
        Click(position);
        Click(position);

        Type('|');
        Show();

        Assert.Equal("one\ntwo |", Utf8Strings.ToString(_text));
    }

    [Theory]
    [InlineData("one\n\ntwo", 1, "one\n|\ntwo")]
    [InlineData("one\n", 1, "one\n|")]
    public void GivenAnEmptyRow_WhenItIsDoubleClicked_ThenNothingIsSelected(
        string text,
        int row,
        string expected)
    {
        FocusOrSkip(text);
        Click(GetStartOfRow(0));
        Click(GetStartOfRow(row));
        Click(GetStartOfRow(row));

        Type('|');
        Show();

        Assert.Equal(expected, Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenALineThatEndsWithADot_WhenTheDotIsDoubleClicked_ThenTheLineBreakIsNotSelected()
    {
        FocusOrSkip("one.\n.two");
        var position = GetStartOfRow(0) + new Vector2(Ui.MeasureText("one."u8).X - 1, 0);
        Click(position);
        Click(position);

        Type('|');
        Show();

        Assert.Equal("one|\n.two", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFieldWithLines_WhenUpIsPressedWithShift_ThenWhatIsBetweenIsSelected()
    {
        FocusOrSkip("one\ntwo");
        Click(GetEndOfRow(1));

        Press(Key.LeftShift);
        Press(Key.UpArrow);
        Release(Key.LeftShift);
        Show();
        Type('|');
        Show();

        Assert.Equal("one|", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenASelectionOverTwoRows_WhenItIsShown_ThenEachRowHasItsPart()
    {
        FocusOrSkip("one\ntwo");
        Send(InputEventType.MouseButtonDown, GetStartOfRow(0) + new Vector2(Ui.MeasureText("o"u8).X, 0));
        Show();
        Send(InputEventType.MouseMove, GetEndOfRow(1));

        Show();

        var selected = GetQuads(UiColors.ToggleOn);
        Assert.Equal(2, selected.Length);
        Assert.Equal(GetRowTop(0), selected[0].ShapeTopLeft.Y);
        Assert.Equal(GetRowTop(1), selected[1].ShapeTopLeft.Y);
        Assert.True(selected[0].ShapeTopLeft.X > selected[1].ShapeTopLeft.X);
    }

    [Fact]
    public void GivenMoreLinesThanRows_WhenTypingGoesInTheLast_ThenTheFieldIsScrolledToIt()
    {
        FocusOrSkip("one\ntwo");
        Click(GetEndOfRow(1));

        Press(Key.Enter);
        Type('x');
        Show();

        Assert.Equal(GetRowTop(1), GetCaret().ShapeTopLeft.Y);
        Assert.Equal("twox".Length, CountCharacters());
    }

    [Fact]
    public void GivenAScrolledField_WhenItsLastLineIsRemoved_ThenItHasNoEmptyRow()
    {
        FocusOrSkip("one\ntwo\n");
        Click(GetEndOfRow(1));
        Press(Key.DownArrow);
        Show();

        Press(Key.Backspace);
        Show();

        Assert.Equal("one\ntwo", Utf8Strings.ToString(_text));
        Assert.Equal(GetRowTop(1), GetCaret().ShapeTopLeft.Y);
        Assert.Equal("onetwo".Length, CountCharacters());
    }

    [Fact]
    public void GivenAScrolledField_WhenItsFirstRowIsClicked_ThenTypingGoesInTheLineShownThere()
    {
        FocusOrSkip("one\ntwo\nsix");
        Click(GetEndOfRow(1));
        Press(Key.DownArrow);
        Show();
        Click(GetEndOfRow(0));

        Type('|');
        Show();

        Assert.Equal("one\ntwo|\nsix", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void WhenALineBreakIsPasted_ThenItIsKept()
    {
        FocusOrSkip(string.Empty);

        Type('a');
        Type('\n');
        Type('b');
        Show();

        Assert.Equal("a\nb", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAFullText_WhenEnterIsPressed_ThenNoLineStarts()
    {
        var full = new string('a', Capacity);
        FocusOrSkip(full);

        Press(Key.Enter);
        Show();

        Assert.Equal(full, Utf8Strings.ToString(_text));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenMoreLinesThanRows_WhenTheMouseIsHeldAtTheFieldsEdge_ThenItDoesNotScroll(bool isAtTheTop)
    {
        FocusOrSkip("1\n2\n3\n4\n5\n6");
        Click(GetEndOfRow(1));
        Press(Key.DownArrow);
        Press(Key.DownArrow);
        Show();
        var edge = isAtTheTop ? _field.Position.Y + 1 : _field.Position.Y + _field.Size.Y - 1;
        Send(InputEventType.MouseButtonDown, new Vector2(GetEndOfRow(0).X, edge));

        for (var i = 0; i < 4; i++)
        {
            Show();
        }

        Send(InputEventType.MouseButtonUp, new Vector2(GetEndOfRow(0).X, edge));
        Type('|');
        Show();
        Assert.Equal(isAtTheTop ? "1\n2\n3|\n4\n5\n6" : "1\n2\n3\n4|\n5\n6", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenMoreLinesThanRows_WhenTheMouseIsDraggedUnderTheField_ThenEachMoveSelectsOneMore()
    {
        FocusOrSkip("1\n2\n3\n4\n5");
        Send(InputEventType.MouseButtonDown, GetEndOfRow(1));
        Show();

        for (var i = 1; i <= 2; i++)
        {
            Send(InputEventType.MouseMove, new Vector2(GetEndOfRow(1).X, _field.Position.Y + _field.Size.Y + (i * 40)));
            Show();
            Show();
        }

        Send(InputEventType.MouseButtonUp, new Vector2(GetEndOfRow(1).X, _field.Position.Y + _field.Size.Y + 80));
        Type('|');
        Show();
        Assert.Equal("1\n2|\n5", Utf8Strings.ToString(_text));
    }

    [Theory]
    [InlineData("one\ntwo")]
    [InlineData("one\n\ntwo")]
    public void GivenTheEndOfARow_WhenOnlyItsLineBreakIsSelected_ThenThatIsShown(string text)
    {
        FocusOrSkip(text);

        Press(Key.LeftShift);
        Press(Key.RightArrow);
        Release(Key.LeftShift);
        Show();

        var selected = Assert.Single(GetQuads(UiColors.ToggleOn));
        Assert.Equal(GetRowTop(0), selected.ShapeTopLeft.Y);
        Assert.Equal(UiSizes.Space1, selected.ShapeBottomRight.X - selected.ShapeTopLeft.X);
    }

    [Fact]
    public void GivenTheMiddleOfAText_WhenEnterIsPressedWithControl_ThenTypingStaysThere()
    {
        FocusOrSkip("one\ntwo");
        Click(GetStartOfRow(1));
        Press(Key.LeftControl);
        Press(Key.Enter);
        Release(Key.LeftControl);
        Show();

        Type('|');
        Show();

        Assert.Equal("one\n|two", Utf8Strings.ToString(_text));
    }

    [Fact]
    public void GivenAWordOfCharactersWithTwoBytes_WhenItWraps_ThenTypingGoesBetweenThem()
    {
        var word = new string('é', 60);
        FocusOrSkip(word);
        Click(GetStartOfRow(1));

        Type('|');
        Show();

        var text = Utf8Strings.ToString(_text);
        Assert.Equal(word, text.Replace("|", string.Empty, StringComparison.Ordinal));
        Assert.InRange(text.IndexOf('|', StringComparison.Ordinal), 1, 59);
    }

    [Fact]
    public void GivenAFieldWithText_WhenTabIsPressed_ThenTheFieldIsLeft()
    {
        FocusOrSkip("one");

        Press(Key.Tab);
        Show();
        Press(Key.Enter);
        Show();

        Assert.True(_isAfterPressed);
        Assert.Equal("one", Utf8Strings.ToString(_text));
    }

    private static void Type(int character)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character,
            MousePosition = Outside
        };
        Assert.True(Ui.HandleEvent(inputEvent));
    }

    private static void Press(Key key)
    {
        SendKey(InputEventType.KeyDown, key);
    }

    private static void Release(Key key)
    {
        SendKey(InputEventType.KeyUp, key);
    }

    private static void SendKey(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key,
            MousePosition = Outside
        };
        _ = Ui.HandleEvent(inputEvent);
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

    private void Click(Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
        Send(InputEventType.MouseButtonDown, position);
        Send(InputEventType.MouseButtonUp, position);
        Show();
    }

    private float GetRowTop(int row)
    {
        return _field.Position.Y + PaddingY + (row * RowHeight) + TextTopInRow;
    }

    private Vector2 GetStartOfRow(int row)
    {
        return new Vector2(_field.Position.X + PaddingX, GetRowTop(row) + (UiTextStyles.LabelHeight / 2));
    }

    private Vector2 GetEndOfRow(int row)
    {
        return new Vector2(_field.Position.X + _field.Size.X - PaddingX, GetStartOfRow(row).Y);
    }

    private UiQuad GetCaret()
    {
        return Assert.Single(_quads, quad => quad.ShapeBottomRight.X - quad.ShapeTopLeft.X == 1);
    }

    private UiQuad[] GetQuads(Vector4 color)
    {
        return Array.FindAll(_quads, quad => quad.Kind == UiQuadKind.Rectangle && quad.Color == color);
    }

    private int CountCharacters()
    {
        return _quads.Count(quad => quad.Kind == UiQuadKind.Glyph);
    }

    private int CountCharactersInRow(int row)
    {
        var top = GetRowTop(row) - TextTopInRow;
        return _quads.Count(quad => quad.Kind == UiQuadKind.Glyph && quad.ShapeTopLeft.Y >= top && quad.ShapeTopLeft.Y < top + RowHeight);
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var options = new StudioUiTextFieldOptions { RowCount = 2 };
        if (_isInForm)
        {
            StudioUi.BeginForm();
        }

        var quadCount = Ui.State.Quads.Count;
        _key = StudioUi.CommandField(
            "##Note"u8,
            ref _text,
            options);
        _quads = Ui.State.Quads.AsSpan()[quadCount..].ToArray();
        _field = StudioUi.State.WindowLayout.LastItem.Rectangle;
        if (_isInForm)
        {
            StudioUi.EndForm();
        }

        _isAfterPressed = StudioUi.Button("After"u8);
        StudioUi.EndWindow();
    }

    private void FocusOrSkip(string text)
    {
        InitializeOrSkip(text);
        Show();
        Click(GetEndOfRow(0));
    }

    private void InitializeOrSkip(string text)
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
        _text = StringBounded.Create(Memory.Allocator, Capacity);
        _ = _text.Append(Encoding.UTF8.GetBytes(text));
    }
}
