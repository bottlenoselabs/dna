// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiVectorFieldTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const float LetterWidth = UiSizes.Space4;
    private const float AxisFieldGap = UiSizes.Space1;
    private const int LetterInset = 3;
    private const int TooltipSearchHeight = 12;
    private const float FormControlLeft = 72 + UiSizes.LabelGap;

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

    private Vector2 _flat;
    private Vector3 _solid;
    private bool _isChanged;
    private bool _isTooltipShown;
    private bool _isInForm;
    private UiRectangle _flatRow;
    private UiRectangle _solidRow;

    public EditorUiVectorFieldTests()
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
    public void GivenAVectorField_WhenAnAxisLetterIsDragged_ThenOnlyItsAxisChanges()
    {
        InitializeOrSkip();
        _solid = new Vector3(1, 2, 3);
        Show();
        var letter = GetLetter(GetAxisField(_solidRow, 3, 1));

        Send(InputEventType.MouseMove, letter);
        Send(InputEventType.MouseButtonDown, letter);
        Show();
        Send(InputEventType.MouseMove, letter + new Vector2(9, 0));
        Show();
        Assert.True(_isChanged);
        Send(InputEventType.MouseButtonUp, letter + new Vector2(9, 0));
        Show();

        Assert.Equal(new Vector3(1, 6.5f, 3), _solid);
        Assert.False(_isChanged);
    }

    [Fact]
    public void GivenAFocusedAxis_WhenTabIsPressed_ThenFocusMovesToTheNextAxis()
    {
        InitializeOrSkip();
        _solid = new Vector3(1, 2, 3);
        Show();
        Click(Middle(GetAxisField(_solidRow, 3, 0)));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('4'));
        Show();

        Assert.True(Down(Key.Tab));
        Show();
        Show();
        Assert.True(Type('5'));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Show();
        Assert.True(Type('6'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isChanged);
        Assert.Equal(new Vector3(4, 5, 6), _solid);
    }

    [Fact]
    public void GivenATwoAxisVector_WhenItsXAndItsYAreChanged_ThenItHasAFieldForEach()
    {
        InitializeOrSkip();
        _flat = new Vector2(10, 20);
        Show();
        var x = GetAxisField(_flatRow, 2, 0);
        var y = GetAxisField(_flatRow, 2, 1);

        Send(InputEventType.MouseMove, GetLetter(x));
        Send(InputEventType.MouseButtonDown, GetLetter(x));
        Show();
        Send(InputEventType.MouseMove, GetLetter(x) - new Vector2(3, 0));
        Show();
        Send(InputEventType.MouseButtonUp, GetLetter(x) - new Vector2(3, 0));
        Show();
        Click(Middle(y));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('8'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();
        Assert.True(_isChanged);
        Click(new Vector2(y.Position.X - 1, Middle(y).Y));
        Show();

        Assert.Equal(new Vector2(7, 8), _flat);
        Assert.Equal(0u, Ui.State.FocusedId);
    }

    [Fact]
    public void WhenAVectorFieldIsDrawn_ThenEachLetterIsInItsAxisColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Show();

        var pixels = DrawAndRead();

        Assert.Equal(0, GetStrongestChannel(pixels, GetAxisField(_solidRow, 3, 0)));
        Assert.Equal(1, GetStrongestChannel(pixels, GetAxisField(_solidRow, 3, 1)));
        Assert.Equal(2, GetStrongestChannel(pixels, GetAxisField(_solidRow, 3, 2)));
    }

    [Fact]
    public void GivenAFocusedAxisOfAFieldWithATooltip_WhenItIsDrawn_ThenTheTooltipIsUnderAllOfTheAxes()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _isTooltipShown = true;
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();

        var pixels = DrawAndRead();

        var middle = _solidRow.Position.X + (_solidRow.Size.X / 2);
        var top = (int)(_solidRow.Position.Y + _solidRow.Size.Y);
        var isTooltipUnderTheMiddle = false;
        for (var y = top; y < top + TooltipSearchHeight; y++)
        {
            isTooltipUnderTheMiddle |= (pixels[(y * Size) + (int)middle] & 0xFFFFFF) == ToPixel(UiColors.BorderStrong);
        }

        Assert.True(isTooltipUnderTheMiddle);
    }

    [Fact]
    public void GivenAVectorFieldInAForm_WhenItsLastAxisIsTyped_ThenItsFieldsFillTheControlColumn()
    {
        InitializeOrSkip();
        _solid = new Vector3(1, 2, 3);
        _isInForm = true;
        Show();
        var z = GetAxisField(_solidRow, 3, 2);

        Click(Middle(z));
        Show();
        Assert.True(Command(InputTextCommand.SelectAll));
        Assert.True(Type('9'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(new Vector3(1, 2, 9), _solid);
        Assert.Equal(EditorUi.State.WindowLayout.ContentTopLeft.X + FormControlLeft, _solidRow.Position.X);
        Assert.Equal(EditorUi.State.WindowLayout.ContentTopLeft.X + EditorUi.State.WindowLayout.ContentWidth, z.Position.X + z.Size.X, 3);
    }

    private static UiRectangle GetAxisField(
        in UiRectangle row,
        int axisCount,
        int axis)
    {
        var width = (row.Size.X - (AxisFieldGap * (axisCount - 1))) / axisCount;
        return new UiRectangle
        {
            Position = row.Position + new Vector2(axis * (width + AxisFieldGap), 0),
            Size = new Vector2(width, UiSizes.RowHeight)
        };
    }

    private static Vector2 GetLetter(in UiRectangle field)
    {
        return field.Position + new Vector2(LetterWidth / 2, UiSizes.RowHeight / 2);
    }

    private static int GetStrongestChannel(uint[] pixels, in UiRectangle field)
    {
        var mostSaturated = 0u;
        var mostSaturation = -1;
        for (var y = (int)field.Position.Y + LetterInset; y < (int)(field.Position.Y + UiSizes.RowHeight) - LetterInset; y++)
        {
            for (var x = (int)field.Position.X + LetterInset; x < (int)(field.Position.X + LetterWidth) - LetterInset; x++)
            {
                var pixel = pixels[(y * Size) + x];
                var saturation = GetChannel(pixel, 0) + GetChannel(pixel, 1) + GetChannel(pixel, 2) - (3 * Math.Min(GetChannel(pixel, 0), Math.Min(GetChannel(pixel, 1), GetChannel(pixel, 2))));
                if (saturation > mostSaturation)
                {
                    mostSaturation = saturation;
                    mostSaturated = pixel;
                }
            }
        }

        var red = GetChannel(mostSaturated, 0);
        var green = GetChannel(mostSaturated, 1);
        var blue = GetChannel(mostSaturated, 2);
        return red > green && red > blue ? 0 : green > blue ? 1 : 2;
    }

    private static int GetChannel(uint pixel, int channel)
    {
        return (int)((pixel >> (channel * 8)) & 0xFF);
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
        if (_isInForm)
        {
            EditorUi.BeginForm();
        }

        var options = new EditorUiNumberScrubberOptions
        {
            Step = 0.5f,
            Precision = 1
        };
        _isChanged = EditorUi.VectorField(
            "Solid"u8,
            ref _solid,
            options);
        _solidRow = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (_isTooltipShown)
        {
            EditorUi.Tooltip("A tip"u8);
        }

        _isChanged |= EditorUi.VectorField(
            "Flat"u8,
            ref _flat);
        _flatRow = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (_isInForm)
        {
            EditorUi.EndForm();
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
