// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiColorFieldTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const float SquareWidth = 200;
    private const float SquareHeight = 128;
    private const float ThumbSize = 14;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private static readonly Vector2 Outside = new(500, 500);
    private static readonly Vector4 Red = new(1, 0, 0, 1);
    private static readonly Vector4 Blue = new(0, 0, 1, 1);
    private static readonly Vector4 Black = new(0, 0, 0, 1);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;
    private ulong _completionValue;

    private Vector4 _color = Red;
    private bool _hasOpacity;
    private bool _isChanged;
    private bool _isReadOnly;
    private UiRectangle _button;

    public StudioUiColorFieldTests()
    {
        LogMessages.Capture();
    }

    private static bool IsOpen => StudioUi.State.OpenPopupId != 0;

    private static Vector2 PickerTopLeft => StudioUi.State.Windows[0].Position + new Vector2(UiSizes.Space3);

    private static Vector2 HueLeft => PickerTopLeft + new Vector2(0, SquareHeight + UiSizes.Space1 + (UiSizes.RowHeight / 2));

    private static Vector2 Hex => HueLeft + new Vector2(SquareWidth / 2, UiSizes.RowHeight + UiSizes.Space1);

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenTheFieldIsClickedTwice_ThenThePickerOpensAndClosesWithoutAChange()
    {
        InitializeOrSkip();
        Open();
        Assert.False(_isChanged);

        Click(Middle(_button));
        Show();
        Show();

        Assert.False(IsOpen);
        Assert.Equal(Red, _color);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenPicker_WhenTheMouseIsDraggedInTheSquare_ThenTheSaturationAndBrightnessFollowIt()
    {
        InitializeOrSkip();
        Open();

        Send(InputEventType.MouseMove, PickerTopLeft + new Vector2(50, 50));
        Send(InputEventType.MouseButtonDown, PickerTopLeft + new Vector2(50, 50));
        Show();
        Assert.True(_isChanged);
        Send(InputEventType.MouseMove, PickerTopLeft - new Vector2(5));
        Show();
        Assert.Equal(Vector4.One, _color);
        Send(InputEventType.MouseMove, PickerTopLeft + new Vector2(SquareWidth / 2, 0));
        Show();
        Send(InputEventType.MouseButtonUp, PickerTopLeft + new Vector2(SquareWidth / 2, 0));
        Show();

        Assert.Equal(new Vector4(1, 128 / 255f, 128 / 255f, 1), _color);
        Assert.False(_isChanged);
        Assert.True(IsOpen);
    }

    [Fact]
    public void GivenAnOpenPicker_WhenTheHueSliderIsClicked_ThenTheHueIsSet()
    {
        InitializeOrSkip();
        Open();

        Click(HueLeft + new Vector2((ThumbSize / 2) + ((SquareWidth - ThumbSize) / 3), 0));
        Show();

        Assert.Equal(new Vector4(0, 1, 0, 1), _color);
    }

    [Fact]
    public void GivenAColor_WhenItIsMadeBlackAndBrightAgain_ThenItsHueIsKept()
    {
        InitializeOrSkip();
        _color = Blue;
        Open();

        Click(PickerTopLeft + new Vector2(SquareWidth - 1, SquareHeight - 1));
        Show();
        Show();
        Assert.Equal(Black, _color);
        Click(PickerTopLeft + new Vector2(SquareWidth - 1, 1));
        Show();

        Assert.Equal(Blue, _color);
    }

    [Fact]
    public void GivenAColorTheGameChanged_WhenTheSquareIsClicked_ThenThePickerGoesOnFromThatColor()
    {
        InitializeOrSkip();
        Open();
        _color = Blue;
        Show();

        Click(PickerTopLeft + new Vector2(SquareWidth / 2, 0));
        Show();

        Assert.Equal(new Vector4(128 / 255f, 128 / 255f, 1, 1), _color);
    }

    [Fact]
    public void GivenAPickerOpenedWithKeys_WhenAnArrowIsPressed_ThenItMovesInTheSquareAndFurtherWithShift()
    {
        InitializeOrSkip();
        OpenWithKeys();

        Assert.True(Down(Key.LeftArrow));
        Show();
        Assert.Equal(new Vector4(1, 3 / 255f, 3 / 255f, 1), _color);
        Hold(Key.LeftShift, true);
        Assert.True(Down(Key.DownArrow));
        Show();
        Hold(Key.LeftShift, false);

        Assert.Equal(230 / 255f, _color.X);
        Assert.True(_isChanged);
    }

    [Fact]
    public void GivenAFocusedHueSlider_WhenAnArrowIsPressed_ThenTheHueMoves()
    {
        InitializeOrSkip();
        OpenWithKeys();
        Assert.True(Down(Key.Tab));
        Show();

        Assert.True(Down(Key.RightArrow));
        Show();

        Assert.Equal(new Vector4(1, 4 / 255f, 0, 1), _color);
    }

    [Fact]
    public void GivenAnOpenPicker_WhenItBecomesReadOnlyAndIsClicked_ThenTheColorStays()
    {
        InitializeOrSkip();
        Open();
        _isReadOnly = true;

        Click(PickerTopLeft + new Vector2(50, 50));
        Show();
        Click(HueLeft + new Vector2(SquareWidth / 2, 0));
        Show();

        Assert.Equal(Red, _color);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAPickerOpenedWithKeys_WhenItBecomesReadOnlyAndAnArrowIsPressed_ThenTheColorStays(bool isHueFocused)
    {
        InitializeOrSkip();
        OpenWithKeys();
        if (isHueFocused)
        {
            Assert.True(Down(Key.Tab));
            Show();
        }

        _isReadOnly = true;
        _ = Down(isHueFocused ? Key.RightArrow : Key.LeftArrow);
        Show();

        Assert.Equal(Red, _color);
    }

    [Fact]
    public void GivenAPickerOpenedWithKeys_WhenEscapeIsPressed_ThenItCloses()
    {
        InitializeOrSkip();
        OpenWithKeys();

        Assert.True(Down(Key.Escape));
        Show();

        Assert.False(IsOpen);
    }

    [Fact]
    public void GivenAnOpenPicker_WhenAHexIsTyped_ThenItIsTheColorOnceItIsWhole()
    {
        InitializeOrSkip();
        Open();
        Click(Hex);
        Show();

        SelectAll();
        Type("#0000f"u8);
        Show();
        Assert.Equal(Red, _color);
        Type("f"u8);
        Show();

        Assert.Equal(Blue, _color);
        Assert.True(_isChanged);
    }

    [Fact]
    public void GivenAHexThatIsNotAColor_WhenItIsLeft_ThenTheColorIsAsBeforeAndTypingEnds()
    {
        InitializeOrSkip();
        Open();
        Click(Hex);
        Show();
        SelectAll();
        Type("red"u8);
        Show();

        Assert.True(Down(Key.Tab));
        Show();
        Show();

        Assert.Equal(Red, _color);
        Assert.Equal(0u, StudioUi.State.NumberTextId);
    }

    [Fact]
    public void GivenAHexThatIsNotAColor_WhenTheSquareIsClicked_ThenTypingEnds()
    {
        InitializeOrSkip();
        Open();
        Click(Hex);
        Show();
        SelectAll();
        Type("red"u8);
        Show();

        Click(PickerTopLeft + new Vector2(SquareWidth - 1, 1));
        Show();
        Show();

        Assert.Equal(0u, StudioUi.State.NumberTextId);
    }

    [Fact]
    public void GivenAHexThatWasLeftWhenItWasNotAColor_WhenItIsClickedAgain_ThenItIsTheColorsHex()
    {
        InitializeOrSkip();
        Open();
        Click(Hex);
        Show();
        SelectAll();
        Type("red"u8);
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Show();

        Click(Hex);
        Show();

        Assert.Equal("#ff0000", Utf8Strings.ToString(StudioUi.State.NumberText));
    }

    [Fact]
    public void GivenNoOpacityOption_WhenAColorIsPicked_ThenTheOpacityStaysAsItIs()
    {
        InitializeOrSkip();
        _color = Red with { W = 0x99 / 255f };
        Open();

        Click(PickerTopLeft);
        Show();

        Assert.Equal(Vector4.One with { W = 0x99 / 255f }, _color);
    }

    [Fact]
    public void GivenTheOpacityOption_WhenAHexOfEightDigitsIsTyped_ThenItSetsTheColorAndTheOpacity()
    {
        InitializeOrSkip();
        _hasOpacity = true;
        Open();
        Click(Hex + new Vector2(0, UiSizes.RowHeight + UiSizes.Space1));
        Show();

        SelectAll();
        Type("#0000ff99"u8);
        Show();

        Assert.Equal(Blue with { W = 0x99 / 255f }, _color);
    }

    [Fact]
    public void GivenTheOpacityOption_WhenTheOpacitySliderIsClicked_ThenTheOpacityIsSet()
    {
        InitializeOrSkip();
        _hasOpacity = true;
        Open();

        Click(Hex - new Vector2((SquareWidth / 2) - 1, 0));
        Show();

        Assert.Equal(Red with { W = 0 }, _color);
    }

    [Fact]
    public void GivenAnOpenPopover_WhenAColorFieldIsShownInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        for (var frame = 0; frame < 3; frame++)
        {
            StudioUiTestFrame.Begin(Size, Size, 1);
            Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
            if (StudioUi.BeginPopover("More"u8, UiIcon.More))
            {
                Assert.False(StudioUi.ColorField("Color"u8, ref _color));
                StudioUi.EndPopover();
            }

            var trigger = StudioUi.State.WindowLayout.LastItem.Rectangle;
            StudioUi.EndWindow();
            if (frame == 0)
            {
                Click(Middle(trigger));
            }
        }

        Assert.NotEmpty(LogMessages.Messages);
        Assert.All(LogMessages.Messages, message => Assert.Contains("StudioUi.ColorField goes in a window", message, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(60, 40)]
    [InlineData(100, 64)]
    [InlineData(150, 110)]
    public void GivenAnOpenPicker_WhenTheSquareIsPressed_ThenTheColorIsTheOneShownThere(int x, int y)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _color = Blue;
        Open();
        var pixels = DrawAndRead();
        var position = PickerTopLeft + new Vector2(x + 0.5f, y + 0.5f);

        Click(position);
        Show();

        AssertIsNear(_color, pixels[((int)position.Y * Size) + (int)position.X]);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(90)]
    [InlineData(150)]
    public void GivenAnOpenPicker_WhenTheHueSliderIsPressed_ThenTheHueIsTheOneShownThere(int x)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Open();
        var pixels = DrawAndRead();
        var position = HueLeft + new Vector2(x + 0.5f, 0.5f);

        Click(position);
        Show();

        AssertIsNear(_color, pixels[((int)position.Y * Size) + (int)position.X]);
    }

    [Fact]
    public void GivenAnOpenPicker_WhenItIsShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        _hasOpacity = true;
        Open();
        Show();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 10; frame++)
        {
            Show();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static void AssertIsNear(Vector4 color, uint pixel)
    {
        Assert.Equal(color.X * 255, pixel & 0xFF, 2f);
        Assert.Equal(color.Y * 255, (pixel >> 8) & 0xFF, 2f);
        Assert.Equal(color.Z * 255, (pixel >> 16) & 0xFF, 2f);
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

    private static void SelectAll()
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.TextCommand,
            TextCommand = InputTextCommand.SelectAll,
            MousePosition = Outside
        };
        Assert.True(Ui.HandleEvent(inputEvent));
    }

    private static void Type(ReadOnlySpan<byte> text)
    {
        foreach (var character in text)
        {
            var inputEvent = new InputEvent
            {
                Type = InputEventType.Text,
                Character = character,
                MousePosition = Outside
            };
            Assert.True(Ui.HandleEvent(inputEvent));
        }
    }

    private void Open()
    {
        Show();
        Click(Middle(_button));
        Show();
        Show();
        Assert.True(IsOpen);
    }

    private void OpenWithKeys()
    {
        Show();
        for (var press = 0; press < 5 && !IsOpen; press++)
        {
            Assert.True(Down(Key.Tab));
            Show();
            if (Ui.State.FocusedId == StudioUi.State.WindowLayout.LastItem.Id)
            {
                Assert.True(Down(Key.Enter));
                Show();
                Show();
            }
        }

        Assert.True(IsOpen);
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        StudioUi.IsReadOnly = _isReadOnly;
        var options = new StudioUiColorFieldOptions { HasOpacity = _hasOpacity };
        _isChanged = StudioUi.ColorField("Color"u8, ref _color, options);
        _button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.EndWindow();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _target,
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
        _target.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
