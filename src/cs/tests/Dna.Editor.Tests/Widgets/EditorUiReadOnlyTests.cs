// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiReadOnlyTests : IDisposable
{
    private const int Size = 512;
    private const float DraggedPixels = 60;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(480, 200)
    };

    private static readonly EditorUiTimelineOptions TimelineOptions = new() { DurationSeconds = 1 };
    private static readonly Vector2 InsideOfTheWidget = new(8, 12);

    private StringBounded _text;
    private Vector2 _vector;
    private Vector4 _color = Vector4.One;
    private UiRectangle _widget;
    private UiRectangle _option;
    private float _number;
    private bool _isOn;
    private bool _isUsed;
    private bool _isReadOnly;
    private bool _isReadOnlyAfterItsWindow;

    public void Dispose()
    {
        _text.Destroy();
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Theory]
    [InlineData("Button", false)]
    [InlineData("Button", true)]
    [InlineData("ToggleButton", false)]
    [InlineData("ToggleButton", true)]
    [InlineData("Checkbox", false)]
    [InlineData("Checkbox", true)]
    [InlineData("Slider", false)]
    [InlineData("Slider", true)]
    [InlineData("NumberScrubber", false)]
    [InlineData("NumberScrubber", true)]
    [InlineData("VectorField", false)]
    [InlineData("VectorField", true)]
    [InlineData("TextField", false)]
    [InlineData("TextField", true)]
    [InlineData("Autocomplete", false)]
    [InlineData("Autocomplete", true)]
    [InlineData("Dropdown", false)]
    [InlineData("Dropdown", true)]
    [InlineData("ColorField", false)]
    [InlineData("ColorField", true)]
    [InlineData("ListBoxRow", false)]
    [InlineData("ListBoxRow", true)]
    [InlineData("Timeline", false)]
    [InlineData("Timeline", true)]
    [InlineData("TimelineKey", false)]
    [InlineData("TimelineKey", true)]
    public void WhenAWidgetIsClickedDraggedAndTypedInto_ThenItIsUsedOnlyIfItIsNotReadOnly(string widget, bool isReadOnly)
    {
        InitializeOrSkip();
        _isReadOnly = isReadOnly;
        Show(widget);
        var position = _widget.Position + InsideOfTheWidget;

        Send(InputEventType.MouseMove, position);
        Show(widget);
        Send(InputEventType.MouseButtonDown, position);
        Show(widget);
        Send(InputEventType.MouseMove, position + new Vector2(DraggedPixels, 0));
        Show(widget);
        Send(InputEventType.MouseMove, position);
        Show(widget);
        Send(InputEventType.MouseButtonUp, position);
        Show(widget);
        TypeSeven();
        Show(widget);
        Show(widget);

        Assert.Equal(!isReadOnly, _isUsed);
        Assert.False(_isReadOnlyAfterItsWindow);
    }

    [Theory]
    [InlineData("Checkbox", false)]
    [InlineData("Checkbox", true)]
    [InlineData("Slider", false)]
    [InlineData("Slider", true)]
    [InlineData("NumberScrubber", false)]
    [InlineData("NumberScrubber", true)]
    [InlineData("Timeline", false)]
    [InlineData("Timeline", true)]
    [InlineData("Dropdown", false)]
    [InlineData("Dropdown", true)]
    [InlineData("TextField", false)]
    [InlineData("TextField", true)]
    [InlineData("ListBoxRow", false)]
    [InlineData("ListBoxRow", true)]
    [InlineData("ColorField", false)]
    [InlineData("ColorField", true)]
    public void GivenAFocusedWidget_WhenItBecomesReadOnlyAndAKeyIsPressed_ThenItIsNotUsed(string widget, bool isReadOnly)
    {
        InitializeOrSkip();
        _number = 0.5f;
        Show(widget);
        PressKey(Key.Tab);
        Show(widget);
        PressKey(Key.Tab);
        Show(widget);
        _isUsed = false;

        _isReadOnly = isReadOnly;
        UseWithKeys(widget);
        Show(widget);
        Show(widget);

        Assert.Equal(!isReadOnly, _isUsed);
    }

    [Theory]
    [InlineData("Dropdown", false)]
    [InlineData("Dropdown", true)]
    [InlineData("Autocomplete", false)]
    [InlineData("Autocomplete", true)]
    [InlineData("ContextMenu", false)]
    [InlineData("ContextMenu", true)]
    public void GivenAnOpenList_WhenItBecomesReadOnlyAndAnOptionIsClicked_ThenItIsNotChosen(string widget, bool isReadOnly)
    {
        InitializeOrSkip();
        Show(widget);
        OpenList(widget);
        Assert.NotEqual(0u, EditorUi.State.OpenPopupId);
        _isReadOnly = isReadOnly;

        Click(widget, _option.Position + InsideOfTheWidget);

        Assert.Equal(!isReadOnly, _isOn);
    }

    [Theory]
    [InlineData("ContextMenu")]
    [InlineData("CheckboxContextMenu")]
    public void GivenAReadOnlyWidget_WhenItIsRightClicked_ThenItsContextMenuOpens(string widget)
    {
        InitializeOrSkip();
        _isReadOnly = true;
        Show(widget);

        OpenList(widget);

        Assert.NotEqual(0u, EditorUi.State.OpenPopupId);
    }

    [Fact]
    public void GivenAReadOnlyWidgetBeforeAFocusedOne_WhenAKeyIsPressed_ThenTheFocusedOneTakesIt()
    {
        InitializeOrSkip();
        ShowReadOnlyThenCheckbox();
        PressKey(Key.Tab);
        ShowReadOnlyThenCheckbox();
        PressKey(Key.Tab);
        ShowReadOnlyThenCheckbox();

        PressKey(Key.Space);
        ShowReadOnlyThenCheckbox();

        Assert.True(_isOn);
    }

    [Fact]
    public void GivenAnIntegerThatAFloatCannotHold_WhenItIsShown_ThenItStaysAsItWas()
    {
        const int number = (1 << 24) + 1;
        var scrubbed = number;
        var slid = number;
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        _ = EditorUi.NumberScrubber("Scrubbed"u8, ref scrubbed);
        _ = EditorUi.Slider(
            "Slid"u8,
            ref slid,
            0,
            int.MaxValue);
        EditorUi.EndWindow();

        Assert.Equal(number, scrubbed);
        Assert.Equal(number, slid);
    }

    private void ShowReadOnlyThenCheckbox()
    {
        var isReadOnlyOn = false;
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.IsReadOnly = true;
        _ = EditorUi.Checkbox("Read-only"u8, ref isReadOnlyOn);
        EditorUi.IsReadOnly = false;
        _ = EditorUi.Checkbox("Checkbox"u8, ref _isOn);
        EditorUi.EndWindow();
        Assert.False(isReadOnlyOn);
    }

    private void OpenList(string widget)
    {
        var position = _widget.Position + InsideOfTheWidget;
        if (widget is "ContextMenu" or "CheckboxContextMenu")
        {
            Send(InputEventType.MouseMove, position);
            Show(widget);
            Send(InputEventType.MouseButtonDown, position, MouseButton.Right);
            Show(widget);
            Send(InputEventType.MouseButtonUp, position, MouseButton.Right);
        }
        else
        {
            Click(widget, position);
        }

        if (widget == "Autocomplete")
        {
            PressKey(Key.DownArrow);
            Show(widget);
        }

        Show(widget);
        Show(widget);
    }

    private void Click(string widget, Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
        Show(widget);
        Send(InputEventType.MouseButtonDown, position);
        Show(widget);
        Send(InputEventType.MouseButtonUp, position);
        Show(widget);
    }

    private static void Send(
        InputEventType type,
        Vector2 position,
        MouseButton button = MouseButton.Left)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void UseWithKeys(string widget)
    {
        if (widget == "TextField")
        {
            TypeSeven();
            return;
        }

        var key = widget switch
        {
            "Checkbox" => Key.Space,
            "ColorField" => Key.Enter,
            "Dropdown" or "NumberScrubber" or "ListBoxRow" => Key.DownArrow,
            _ => Key.RightArrow
        };
        PressKey(key);
    }

    private static void TypeSeven()
    {
        var typed = new InputEvent
        {
            Type = InputEventType.Text,
            Character = '7'
        };
        _ = Ui.HandleEvent(typed);
    }

    private static void PressKey(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private void Show(string widget)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.IsReadOnly = _isReadOnly;
        _isUsed |= ShowWidget(widget);
        _widget = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (widget == "TimelineKey")
        {
            _widget = _widget with { Position = _widget.Position + new Vector2(0, _widget.Size.Y) };
        }

        EditorUi.EndWindow();
        _isReadOnlyAfterItsWindow |= EditorUi.IsReadOnly;
    }

    private bool ShowWidget(string widget)
    {
        return widget switch
        {
            "Button" => EditorUi.Button("Button"u8),
            "ToggleButton" => EditorUi.ToggleButton("Toggle"u8, ref _isOn),
            "Checkbox" => EditorUi.Checkbox("Checkbox"u8, ref _isOn),
            "Slider" => EditorUi.Slider("Slider"u8, ref _number, 0, 1),
            "NumberScrubber" => EditorUi.NumberScrubber("Number"u8, ref _number),
            "VectorField" => EditorUi.VectorField("Vector"u8, ref _vector),
            "TextField" => EditorUi.TextField("Text"u8, ref _text),
            "Autocomplete" => ShowAutocomplete(),
            "Dropdown" => ShowDropdown(),
            "ColorField" => EditorUi.ColorField("Color"u8, ref _color) || EditorUi.State.OpenPopupId != 0,
            "ListBoxRow" => ShowListBox(),
            "ContextMenu" => ShowContextMenu(EditorUi.Button("Button"u8)),
            "CheckboxContextMenu" => ShowContextMenu(EditorUi.Checkbox("Checkbox"u8, ref _isOn)),
            "TimelineKey" => ShowTimelineKey(),
            _ => ShowTimeline()
        };
    }

    private bool ShowAutocomplete()
    {
        if (!EditorUi.BeginAutocomplete("Autocomplete"u8, _text))
        {
            return false;
        }

        _isOn |= EditorUi.AutocompleteOption("Option"u8);
        _option = EditorUi.State.PopupLayout.LastItem.Rectangle;
        EditorUi.EndAutocomplete();
        return true;
    }

    private bool ShowDropdown()
    {
        if (!EditorUi.BeginDropdown("Dropdown"u8, "Value"u8))
        {
            return false;
        }

        _isOn |= EditorUi.DropdownOption("Option"u8, false);
        _option = EditorUi.State.PopupLayout.LastItem.Rectangle;
        EditorUi.EndDropdown();
        return true;
    }

    private bool ShowContextMenu(bool isWidgetUsed)
    {
        if (!EditorUi.BeginContextMenu())
        {
            return isWidgetUsed;
        }

        _isOn |= EditorUi.MenuItem("Option"u8);
        _option = EditorUi.State.PopupLayout.LastItem.Rectangle;
        EditorUi.EndContextMenu();
        return true;
    }

    private static bool ShowTimelineKey()
    {
        var seconds = 0f;
        if (!EditorUi.BeginTimeline("Timeline"u8, ref seconds, TimelineOptions))
        {
            return false;
        }

        EditorUi.TimelineTrack("Track"u8);
        var isClicked = EditorUi.TimelineKey(0, false);
        EditorUi.EndTimeline();
        return isClicked;
    }

    private static bool ShowListBox()
    {
        if (!EditorUi.BeginListBox("List"u8))
        {
            return false;
        }

        var isChosen = EditorUi.ListBoxRow("Row"u8, false);
        EditorUi.EndListBox();
        return isChosen;
    }

    private bool ShowTimeline()
    {
        var seconds = _number;
        if (EditorUi.BeginTimeline("Timeline"u8, ref seconds, TimelineOptions))
        {
            EditorUi.EndTimeline();
        }

        var isScrubbed = seconds != _number;
        _number = seconds;
        return isScrubbed;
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
