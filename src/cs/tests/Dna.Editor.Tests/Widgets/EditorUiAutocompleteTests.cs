// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiAutocompleteTests : IDisposable
{
    private const int Size = 512;
    private const int NoChoice = -1;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private static readonly string[] Names = ["Alpha", "Beta", "Gamma", "Delta", "Epsilon", "Zeta", "Eta", "Theta", "Iota", "Kappa"];
    private static readonly string[] Details = ["first", "letter", "letter", "letter", "letter", "letter", "letter", "letter", "letter", "last"];

    private readonly List<int> _shown = [];
    private readonly List<UiRectangle> _shownItems = [];
    private int _chosen = NoChoice;
    private int _choiceCount;
    private bool _isOpen;
    private UiRectangle _field;

    public EditorUiAutocompleteTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAFocusedField_WhenTextIsTypedAndEnterIsPressed_ThenTheMatchesAreShownAndTheFirstIsChosen()
    {
        InitializeOrSkip();
        Show();
        Click(Middle(_field));
        Show();
        Assert.False(_isOpen);

        TypeText("TA");
        Show();
        Assert.True(_isOpen);
        Assert.Equal([1, 3, 5, 6, 7, 8], _shown);
        Assert.True(Down(Key.Enter));
        Show();
        Show();

        Assert.Equal(1, _chosen);
        Assert.Equal(1, _choiceCount);
        Assert.False(_isOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenSuggestions_WhenDownUpAndEnterArePressed_ThenTheHighlightedOneIsChosen()
    {
        InitializeOrSkip();
        Show();
        Click(Middle(_field));
        Show();
        TypeText("ta");
        Show();

        Assert.True(Down(Key.DownArrow));
        Show();
        Assert.True(Down(Key.DownArrow));
        Show();
        Assert.True(Down(Key.UpArrow));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(3, _chosen);
    }

    [Fact]
    public void GivenAMovedHighlight_WhenTheTextChanges_ThenTheFirstSuggestionIsHighlightedAgain()
    {
        InitializeOrSkip();
        Show();
        Click(Middle(_field));
        Show();
        TypeText("eta");
        Show();
        Assert.True(Down(Key.DownArrow));
        Show();
        Assert.True(Down(Key.DownArrow));
        Show();

        Assert.True(Down(Key.Backspace));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(1, _chosen);
    }

    [Fact]
    public void GivenAFocusedField_WhenDownIsPressed_ThenTheListOpensWithAtMostEight()
    {
        InitializeOrSkip();
        Show();
        FocusWithTheKeys();
        Assert.False(_isOpen);

        Assert.True(Down(Key.DownArrow));
        Show();

        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7], _shown);
    }

    [Fact]
    public void GivenAnOpenList_WhenADetailIsTyped_ThenTheOptionWithThatDetailIsShown()
    {
        InitializeOrSkip();
        Show();
        FocusWithTheKeys();
        Assert.True(Down(Key.DownArrow));
        Show();

        TypeText("LAST");
        Show();

        Assert.Equal([9], _shown);
    }

    [Fact]
    public void GivenSuggestions_WhenOneIsClicked_ThenItIsChosen()
    {
        InitializeOrSkip();
        Show();
        Click(Middle(_field));
        Show();
        TypeText("ta");
        Show();
        Show();

        Click(Middle(_shownItems[2]));
        Show();
        Show();

        Assert.Equal(5, _chosen);
        Assert.False(_isOpen);
        Assert.Equal(0u, EditorUi.State.AutocompleteId);
    }

    [Fact]
    public void GivenTypedText_WhenEscapeClosesTheListAndTheFieldIsLeft_ThenTheTextIsDiscardedAndTheValueKept()
    {
        InitializeOrSkip();
        _chosen = 0;
        Show();
        Click(Middle(_field));
        Show();
        TypeText("ta");
        Show();

        Assert.True(Down(Key.Escape));
        Show();
        Assert.False(_isOpen);
        Assert.True(Input.IsTextWanted);
        Assert.Equal("Alphata"u8, EditorUi.State.AutocompleteText.AsUtf8());
        Click(Outside);
        Show();
        Show();

        Assert.Equal(0, _chosen);
        Assert.Equal(0, _choiceCount);
        Assert.Equal(0u, EditorUi.State.AutocompleteId);
        Assert.False(Input.IsTextWanted);
    }

    [Fact]
    public void GivenAFocusedField_WhenTextThatMatchesNothingIsTyped_ThenTheListIsOneRowWithoutOptions()
    {
        InitializeOrSkip();
        Show();
        Click(Middle(_field));
        Show();

        TypeText("zz");
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isOpen);
        Assert.Empty(_shown);
        Assert.Equal(UiSizes.RowHeight, EditorUi.State.Windows[0].ContentSize.Y);
        Assert.Equal(NoChoice, _chosen);
    }

    [Fact]
    public void GivenAValue_WhenTheFieldGetsFocusFromTheKeysAndTextIsTyped_ThenTheTextReplacesTheValue()
    {
        InitializeOrSkip();
        _chosen = 0;
        Show();
        FocusWithTheKeys();

        TypeText("io");
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(8, _chosen);
        Assert.Equal("Iota"u8, EditorUi.State.AutocompleteText.AsUtf8());
    }

    private void FocusWithTheKeys()
    {
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
    }

    private static void TypeText(string text)
    {
        foreach (var character in text)
        {
            Assert.True(Type(character));
        }
    }

    private static Vector2 Middle(in UiRectangle rectangle)
    {
        return rectangle.Position + (rectangle.Size / 2);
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

    private static void Hold(Key key, bool isDown)
    {
        var inputEvent = new InputEvent
        {
            Type = isDown ? InputEventType.KeyDown : InputEventType.KeyUp,
            Key = key,
            MousePosition = Outside
        };
        _ = Ui.HandleEvent(inputEvent);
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

    private void Show()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var value = _chosen == NoChoice ? ""u8 : System.Text.Encoding.UTF8.GetBytes(Names[_chosen]);
        _shown.Clear();
        _shownItems.Clear();
        _isOpen = EditorUi.BeginAutocomplete("Letter"u8, value);
        _field = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (_isOpen)
        {
            for (var i = 0; i < Names.Length; i++)
            {
                var countBefore = EditorUi.State.SuggestionCount;
                if (EditorUi.AutocompleteOption(System.Text.Encoding.UTF8.GetBytes(Names[i]), System.Text.Encoding.UTF8.GetBytes(Details[i])))
                {
                    _chosen = i;
                    _choiceCount++;
                }

                if (EditorUi.State.SuggestionCount > countBefore)
                {
                    _shown.Add(i);
                    _shownItems.Add(EditorUi.State.PopupLayout.LastItem.Rectangle);
                }
            }

            EditorUi.EndAutocomplete();
        }

        _ = EditorUi.Button("After"u8);
        EditorUi.EndWindow();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
