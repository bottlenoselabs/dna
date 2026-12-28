// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiNumberScrubberTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const float GripWidth = UiSizes.Space4;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private int _whole;
    private int _second;
    private float _fraction;
    private bool _isFraction;
    private bool _isSecondShown;
    private bool _isFirstHidden;
    private bool _isChanged;
    private float _step;
    private float _minimum;
    private float _maximum;
    private UiRectangle _field;
    private UiRectangle _secondField;

    public EditorUiNumberScrubberTests()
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
    public void GivenAStep_WhenTheGripIsDraggedAlsoWithShiftAndAlt_ThenTheValueChangesByItForEachPixel()
    {
        InitializeOrSkip();
        _whole = 100;
        _step = 2;
        Show();
        var grip = GetGrip(_field);

        Send(InputEventType.MouseMove, grip);
        Send(InputEventType.MouseButtonDown, grip);
        Show();
        Send(InputEventType.MouseMove, grip + new Vector2(10, 0));
        Show();
        Assert.Equal(120, _whole);
        Assert.True(_isChanged);
        Hold(Key.LeftShift, true);
        Send(InputEventType.MouseMove, grip + new Vector2(11, 0));
        Show();
        Assert.Equal(140, _whole);
        Hold(Key.LeftShift, false);
        Hold(Key.LeftAlt, true);
        Send(InputEventType.MouseMove, grip + new Vector2(21, 0));
        Show();
        Hold(Key.LeftAlt, false);
        Send(InputEventType.MouseButtonUp, grip + new Vector2(21, 0));
        Show();

        Assert.Equal(142, _whole);
        Assert.False(_isChanged);
        Assert.Equal(0u, Ui.State.FocusedId);
    }

    [Fact]
    public void GivenLimits_WhenTheGripIsDraggedPastThem_ThenTheValueStopsAtThem()
    {
        InitializeOrSkip();
        _whole = 40;
        _minimum = 35;
        _maximum = 50;
        Show();
        var grip = GetGrip(_field);

        Send(InputEventType.MouseMove, grip);
        Send(InputEventType.MouseButtonDown, grip);
        Show();
        Send(InputEventType.MouseMove, grip + new Vector2(100, 0));
        Show();
        Assert.Equal(50, _whole);
        Send(InputEventType.MouseMove, grip + new Vector2(90, 0));
        Show();
        Assert.Equal(40, _whole);
        Send(InputEventType.MouseMove, grip + new Vector2(60, 0));
        Show();

        Assert.Equal(35, _whole);
    }

    [Fact]
    public void GivenAFraction_WhenItsGripIsDragged_ThenItIsRoundedToItsPrecision()
    {
        InitializeOrSkip();
        _isFraction = true;
        _fraction = 1;
        _step = 0.01f;
        Show();
        var grip = GetGrip(_field);

        Send(InputEventType.MouseMove, grip);
        Send(InputEventType.MouseButtonDown, grip);
        Show();
        Send(InputEventType.MouseMove, grip + new Vector2(3, 0));
        Show();
        Assert.Equal(1f, _fraction);
        Send(InputEventType.MouseMove, grip + new Vector2(8, 0));
        Show();

        Assert.Equal(1.1f, _fraction);
    }

    [Fact]
    public void GivenAClickedField_WhenANumberIsTypedAndEnterIsPressed_ThenItIsCommitted()
    {
        InitializeOrSkip();
        _whole = 5;
        Show();
        Click(Middle(_field));
        Show();

        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('4'));
        Assert.True(Type('2'));
        Show();
        Assert.Equal(5, _whole);
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(42, _whole);
        Assert.True(_isChanged);
        Assert.True(Input.IsTextWanted);
    }

    [Fact]
    public void GivenATypedNumber_WhenTheFieldIsLeft_ThenItIsCommitted()
    {
        InitializeOrSkip();
        _whole = 5;
        Show();
        Click(Middle(_field));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('7'));
        Show();

        Click(Outside);
        Show();

        Assert.Equal(7, _whole);
    }

    [Fact]
    public void GivenATypedNumber_WhenEscapeIsPressed_ThenItIsDiscarded()
    {
        InitializeOrSkip();
        _whole = 7;
        Show();
        Click(Middle(_field));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('9'));
        Show();

        Assert.True(Down(Key.Escape));
        Show();
        Show();

        Assert.Equal(7, _whole);
        Assert.False(Input.IsTextWanted);
    }

    [Fact]
    public void GivenANumberWithFocusFromTheKeys_WhenAnotherIsTyped_ThenItReplacesTheNumber()
    {
        InitializeOrSkip();
        _whole = 123;
        Show();
        FocusWithTheKeys();

        Assert.True(Type('8'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(8, _whole);
    }

    [Fact]
    public void GivenAFocusedNumberWithAMaximum_WhenUpAndDownArePressed_ThenItStepsOnceWithinTheLimits()
    {
        InitializeOrSkip();
        _whole = 48;
        _step = 1;
        _maximum = 50;
        Show();
        FocusWithTheKeys();

        Assert.True(Down(Key.UpArrow));
        Show();
        Assert.Equal(49, _whole);
        Assert.True(Down(Key.UpArrow));
        Assert.True(Down(Key.UpArrow));
        Show();
        Assert.Equal(50, _whole);
        Assert.True(Down(Key.DownArrow));
        Show();

        Assert.Equal(49, _whole);
    }

    [Fact]
    public void GivenAMaximum_WhenALargerNumberIsTypedAndEnterIsPressed_ThenItIsLimited()
    {
        InitializeOrSkip();
        _whole = 5;
        _maximum = 50;
        Show();
        FocusWithTheKeys();

        Assert.True(Type('9'));
        Assert.True(Type('9'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(50, _whole);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAMaximum_WhenALargerNumberIsTypedAndTheFieldIsLeft_ThenItIsLimited()
    {
        InitializeOrSkip();
        _whole = 5;
        _maximum = 50;
        Show();
        FocusWithTheKeys();

        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('7'));
        Assert.True(Type('7'));
        Show();
        Click(Outside);
        Show();

        Assert.Equal(50, _whole);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedNumber_WhenTextThatIsNotANumberIsTyped_ThenTheValueIsKept()
    {
        InitializeOrSkip();
        _whole = 50;
        _maximum = 50;
        Show();
        FocusWithTheKeys();

        Assert.True(Type('x'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(50, _whole);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATypedNumber_WhenTabMovesToAnother_ThenTheFirstIsCommittedAndTheSecondIsTypedIn()
    {
        InitializeOrSkip();
        _whole = 1;
        _second = 2;
        _isSecondShown = true;
        Show();
        Click(Middle(_field));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('3'));
        Show();

        Assert.True(Down(Key.Tab));
        Show();
        Show();
        Assert.True(Type('4'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(3, _whole);
        Assert.Equal(4, _second);
    }

    [Fact]
    public void GivenATypedNumber_WhenShiftAndTabMoveToAnEarlierOne_ThenItIsCommittedAndTheEarlierIsTypedIn()
    {
        InitializeOrSkip();
        _whole = 1;
        _second = 2;
        _isSecondShown = true;
        Show();
        Click(Middle(_secondField));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('4'));
        Show();

        Hold(Key.LeftShift, true);
        Assert.True(Down(Key.Tab));
        Hold(Key.LeftShift, false);
        Show();
        Show();
        Assert.True(Type('3'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(3, _whole);
        Assert.Equal(4, _second);
    }

    [Fact]
    public void GivenAFocusedNumberThatIsNotShownAnymore_WhenAnotherIsClicked_ThenThatOneCanBeTyped()
    {
        InitializeOrSkip();
        _whole = 1;
        _second = 2;
        _isSecondShown = true;
        Show();
        Click(Middle(_field));
        Show();
        _isFirstHidden = true;
        Show();
        Show();

        Click(Middle(_secondField));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('6'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(6, _second);
    }

    [Fact]
    public void GivenAMutedGrip_WhenTheMouseMovesOverIt_ThenItIsNotMuted()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Show();
        var dot = _field.Position + new Vector2(6, 8);

        var muted = DrawAndRead();
        Send(InputEventType.MouseMove, GetGrip(_field));
        Show();
        var hovered = DrawAndRead();

        Assert.Equal(ToPixel(UiColors.TextMuted), muted[((int)dot.Y * Size) + (int)dot.X] & 0xFFFFFF);
        Assert.Equal(ToPixel(UiColors.Text), hovered[((int)dot.Y * Size) + (int)dot.X] & 0xFFFFFF);
    }

    private void FocusWithTheKeys()
    {
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
    }

    private static Vector2 GetGrip(in UiRectangle field)
    {
        return field.Position + new Vector2(GripWidth / 2, UiSizes.RowHeight / 2);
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
        var options = new EditorUiNumberScrubberOptions
        {
            Step = _step,
            Precision = 1,
            Minimum = _minimum,
            Maximum = _maximum
        };
        if (_isFraction)
        {
            _isChanged = EditorUi.NumberScrubber(
                "Fraction"u8,
                ref _fraction,
                options);
            _field = EditorUi.State.WindowLayout.LastItem.Rectangle;
        }
        else if (!_isFirstHidden)
        {
            _isChanged = EditorUi.NumberScrubber(
                "Whole"u8,
                ref _whole,
                options);
            _field = EditorUi.State.WindowLayout.LastItem.Rectangle;
        }

        if (_isSecondShown)
        {
            _ = EditorUi.NumberScrubber(
                "Second"u8,
                ref _second,
                options);
            _secondField = EditorUi.State.WindowLayout.LastItem.Rectangle;
        }

        _ = EditorUi.Button("After"u8);
        EditorUi.EndWindow();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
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
