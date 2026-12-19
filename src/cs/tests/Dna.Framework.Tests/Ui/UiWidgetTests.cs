// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiWidgetTests : IDisposable
{
    private const int Size = 128;
    private const int BytesPerPixel = 4;

    private static readonly UiWindowOptions WindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly Vector2 ButtonCenter = new(20, 30);
    private static readonly Vector2 InsideFirstButton = new(20, 35);
    private static readonly Vector2 TitleCenter = new(35, 15);
    private static readonly Vector2 ArrowCenter = new(16, 16);
    private static readonly Vector2 Outside = new(120, 120);
    private static readonly Vector2 InsideIndentedButton = new(40, 30);
    private const int ManyButtons = 20;
    private const int FewButtons = 2;

    private static readonly float[] PlotValues = [0, 2, 1, 3];
    private static readonly Vector2 PlotBottomLeft = new(17, 57);
    private static readonly Vector2 PlotTopLeft = new(17, 32);
    private static readonly Vector2 PlotTopRight = new(70, 32);
    private const int PlotColumnCount = 54;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public UiWidgetTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void AButtonIsClickedWhenTheMouseIsPressedAndReleasedOnIt()
    {
        InitializeOrSkip();
        _ = ShowButton();

        Assert.False(ShowButton());
        Click(ButtonCenter);
        Assert.True(ShowButton());
        Assert.False(ShowButton());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AButtonIsntClickedWhenTheMouseIsPressedElsewhere()
    {
        InitializeOrSkip();
        _ = ShowButton();
        _ = ShowButton();

        _ = Move(Outside);
        Press();
        Assert.False(ShowButton());
        _ = Move(ButtonCenter);
        Release();
        Assert.False(ShowButton());
    }

    [Fact]
    public void ButtonsWithTheSameLabelAreToldApartByTheirIds()
    {
        InitializeOrSkip();
        _ = ShowTwoButtons(out _);
        _ = ShowTwoButtons(out _);

        Click(ButtonCenter);
        Assert.True(ShowTwoButtons(out var isSecondClicked));
        Assert.False(isSecondClicked);
    }

    [Fact]
    public void ACheckboxChangesWhenItsClicked()
    {
        InitializeOrSkip();
        var isOn = false;
        _ = ShowCheckbox(ref isOn);
        _ = ShowCheckbox(ref isOn);

        Click(ButtonCenter);
        Assert.True(ShowCheckbox(ref isOn));
        Assert.True(isOn);
        Click(ButtonCenter);
        Assert.True(ShowCheckbox(ref isOn));
        Assert.False(isOn);
    }

    [Theory]
    [InlineData(14, 0f)]
    [InlineData(74, 5f)]
    [InlineData(133, 10f)]
    public void ASliderTakesTheValueWhereItsPressed(float x, float expected)
    {
        InitializeOrSkip();
        var value = 2.5f;
        _ = ShowSlider(ref value);
        _ = ShowSlider(ref value);

        _ = Move(new Vector2(x, 30));
        Press();
        _ = ShowSlider(ref value);

        Assert.Equal(expected, value, 0.01f);
    }

    [Fact]
    public void ASliderFollowsTheMouseWhileItsHeld()
    {
        InitializeOrSkip();
        var value = 0;
        _ = ShowWholeSlider(ref value);
        _ = ShowWholeSlider(ref value);
        _ = Move(new Vector2(14, 30));
        Press();
        _ = ShowWholeSlider(ref value);
        Assert.Equal(0, value);

        _ = Move(new Vector2(74, 200));
        Assert.True(ShowWholeSlider(ref value));
        Assert.Equal(2, value);
        Release();
        _ = ShowWholeSlider(ref value);
        _ = Move(new Vector2(133, 30));
        _ = ShowWholeSlider(ref value);

        Assert.Equal(2, value);
    }

    [Fact]
    public void DraggingTheTitleMovesTheWindow()
    {
        InitializeOrSkip();
        _ = ShowButton();
        _ = ShowButton();

        _ = Move(TitleCenter);
        Press();
        _ = ShowButton();
        _ = Move(TitleCenter + new Vector2(30, 20));
        _ = ShowButton();
        Release();
        _ = ShowButton();

        Click(ButtonCenter);
        Assert.False(ShowButton());
        Click(ButtonCenter + new Vector2(30, 20));
        Assert.True(ShowButton());
    }

    [Fact]
    public void TheArrowCollapsesAndOpensTheWindow()
    {
        InitializeOrSkip();
        _ = ShowWindow();
        Assert.True(ShowWindow());

        Click(ArrowCenter);
        Assert.False(ShowWindow());
        Assert.False(ShowWindow());
        Click(ArrowCenter);
        Assert.True(ShowWindow());
    }

    [Fact]
    public void ACollapsingHeaderOpensAndClosesWhenItsClicked()
    {
        InitializeOrSkip();
        _ = ShowHeader();
        Assert.False(ShowHeader());

        Click(ButtonCenter);
        Assert.True(ShowHeader());
        Assert.True(ShowHeader());
        Click(ButtonCenter);
        Assert.False(ShowHeader());
    }

    [Fact]
    public void TheUiSaysWhenTheMouseIsOnAWindow()
    {
        InitializeOrSkip();
        _ = ShowButton();
        _ = ShowButton();

        Assert.True(Move(ButtonCenter));
        Assert.True(Move(TitleCenter));
        Assert.False(Move(Outside));
        var keyDown = new InputEvent
        {
            Type = InputEventType.KeyDown,
            MousePosition = ButtonCenter
        };
        Assert.False(Ui.HandleEvent(keyDown));
    }

    [Fact]
    public void TheWindowClickedLastIsDrawnOnTop()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var whereTheyOverlap = new Vector2(39, 60);

        Assert.True(IsBorder(ShowOverlappingWindows(), whereTheyOverlap));
        Click(new Vector2(20, 60));
        _ = ShowOverlappingWindows();

        Assert.False(IsBorder(ShowOverlappingWindows(), whereTheyOverlap));
    }

    [Fact]
    public void ShapesOutsideOfWindowsAreDrawnUnderThem()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var insideTheWindow = new Vector2(40, 60);
        var outsideTheWindow = new Vector2(100, 60);

        var pixels = ShowWindowWithShapeAfterIt();

        Assert.True(IsRed(pixels, outsideTheWindow));
        Assert.False(IsRed(pixels, insideTheWindow));
    }

    [Fact]
    public void AFittedWindowIsDrawnFromItsSecondFrame()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var insideTheWindow = new Vector2(20, 20);

        Assert.False(IsWindow(ShowFittedWindow(), insideTheWindow));
        Assert.True(IsWindow(ShowFittedWindow(), insideTheWindow));
    }

    [Fact]
    public void APlotDrawsALineThroughItsValues()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pixels = ShowPlot([0, 1], default);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
        Assert.False(IsPlotLine(pixels, PlotTopLeft));
    }

    [Fact]
    public void APlotTakesItsRangeFromItsOptions()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new UiPlotOptions
        {
            Minimum = 0,
            Maximum = 2
        };
        var pixels = ShowPlot([0, 1], options);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.True(IsPlotLine(pixels, new Vector2(PlotTopRight.X, 45)));
        Assert.False(IsPlotLine(pixels, PlotTopRight));
    }

    [Fact]
    public void APlotStartsAtItsOffset()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new UiPlotOptions { Offset = 1 };
        var pixels = ShowPlot([1, 0], options);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
    }

    [Fact]
    public void APlotOfADequeStartsAtItsFront()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var values = DequeFixed.Create<float>(Memory.Allocator, 2);
        _ = values.PushBack(9);
        _ = values.PushBack(0);
        _ = values.PopFront();
        _ = values.PushBack(1);

        var pixels = ShowPlot(values);
        values.Destroy();

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
        Assert.False(IsPlotLine(pixels, PlotTopLeft));
    }

    [Fact]
    public void APlotLeavesAGapForAValueThatIsntANumber()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pixels = ShowPlot([0, float.NaN, 1], default);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.False(IsPlotLine(pixels, new Vector2(44, 45)));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
    }

    [Fact]
    public void APlotWithAColumnPerValueDrawsItsLastValueAtTheRightAndNothingBeforeItsFirst()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new UiPlotOptions { HasColumnPerValue = true };
        var pixels = ShowPlot([0, 1], options);

        Assert.True(IsPlotLine(pixels, PlotTopRight));
        Assert.True(IsPlotLine(pixels, new Vector2(PlotTopRight.X - 1, PlotBottomLeft.Y)));
        Assert.False(IsPlotLine(pixels, new Vector2(PlotTopRight.X - 2, PlotBottomLeft.Y)));
        Assert.False(IsPlotLine(pixels, PlotBottomLeft));
    }

    [Fact]
    public void APlotWithAColumnPerValueLeavesOutTheFirstValuesThatDontFit()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new UiPlotOptions { HasColumnPerValue = true };
        var values = new float[PlotColumnCount + 1];
        values[0] = 1;
        var pixels = ShowPlot(values, options);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.False(IsPlotLine(pixels, PlotTopLeft));
    }

    [Fact]
    public void APlotShowsNoValueWhereTheMouseIsOnAGap()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new UiPlotOptions { HasColumnPerValue = true };
        _ = ShowPlot([0, 1], options);
        _ = Move(new Vector2(PlotBottomLeft.X + 10, 43));
        _ = ShowPlot([0, 1], options);
        var onAGap = ShowPlot([0, 1], options);
        _ = Move(new Vector2(PlotTopRight.X, 43));
        _ = ShowPlot([0, 1], options);
        var onAValue = ShowPlot([0, 1], options);

        Assert.Equal(0, CountPlotTextPixels(onAGap));
        Assert.True(CountPlotTextPixels(onAValue) > 0);
    }

    [Fact]
    public void APlotShowsWhereTheMouseIs()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowPlot([0, 1], default);
        _ = Move(new Vector2(40, 43));
        _ = ShowPlot([0, 1], default);

        var pixels = ShowPlot([0, 1], default);

        Assert.True(IsHoveredPlotLine(pixels, new Vector2(40, 46)));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
    }

    [Fact]
    public void AWidgetOutsideOfAWindowIsAProblem()
    {
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);

        Assert.False(Ui.Button("Go"u8));

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void AWindowInsideAWindowIsAProblem()
    {
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);

        Assert.True(Ui.BeginWindow("Outer"u8, WindowOptions));
        Assert.False(Ui.BeginWindow("Inner"u8, WindowOptions));
        Ui.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void EndingAWindowThatIsntOpenIsAProblem()
    {
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);

        Ui.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void AnIndentedWidgetStartsFurtherRight()
    {
        InitializeOrSkip();
        _ = ShowIndentedButton();

        Click(ButtonCenter);
        Assert.False(ShowIndentedButton());
        Click(InsideIndentedButton);
        Assert.True(ShowIndentedButton());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void UnindentingMoreThanIndentingIsAProblem()
    {
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        Ui.Unindent();
        Ui.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void EndingAWindowStillIndentedIsAProblem()
    {
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        Ui.Indent();
        Ui.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void TheWheelScrollsAWindowTallerThanTheScreen()
    {
        InitializeOrSkip();
        _ = ShowButtons(ManyButtons, WindowOptions);
        _ = ShowButtons(ManyButtons, WindowOptions);
        Assert.Equal(0, ClickAfterAFrame(ManyButtons, WindowOptions, InsideFirstButton));

        _ = Move(InsideFirstButton);
        Turn(-1);
        _ = ShowButtons(ManyButtons, WindowOptions);

        Assert.Equal(2, ClickAfterAFrame(ManyButtons, WindowOptions, InsideFirstButton));
    }

    [Fact]
    public void TheWheelLeavesAWindowThatFitsWhereItIs()
    {
        InitializeOrSkip();
        _ = ShowButtons(FewButtons, WindowOptions);
        _ = ShowButtons(FewButtons, WindowOptions);

        _ = Move(ButtonCenter);
        Turn(-1);
        _ = ShowButtons(FewButtons, WindowOptions);

        Assert.Equal(0, ClickAfterAFrame(FewButtons, WindowOptions, ButtonCenter));
    }

    [Fact]
    public void DraggingTheScrollbarScrollsToTheEnd()
    {
        InitializeOrSkip();
        var options = new UiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(60, 80)
        };
        _ = ShowButtons(ManyButtons, options);
        _ = ShowButtons(ManyButtons, options);

        _ = Move(new Vector2(67, 30));
        Press();
        _ = ShowButtons(ManyButtons, options);
        _ = Move(new Vector2(67, 89));
        _ = ShowButtons(ManyButtons, options);
        Release();
        _ = ShowButtons(ManyButtons, options);

        Assert.Equal(ManyButtons - 1, ClickAfterAFrame(ManyButtons, options, new Vector2(20, 82)));
    }

    [Fact]
    public void AFittedWindowStopsAboveTheBottomOfTheScreen()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowButtons(ManyButtons, WindowOptions);
        _ = ShowButtons(ManyButtons, WindowOptions);

        var pixels = DrawAndRead();

        Assert.True(IsWindow(pixels, new Vector2(20, 100)));
        Assert.False(IsWindow(pixels, new Vector2(20, 120)));
    }

    [Fact]
    public void DraggingAFittedWindowDownKeepsItsHeight()
    {
        InitializeOrSkip();
        _ = ShowButtons(ManyButtons, WindowOptions);
        _ = ShowButtons(ManyButtons, WindowOptions);

        _ = Move(TitleCenter);
        Press();
        _ = ShowButtons(ManyButtons, WindowOptions);
        _ = Move(TitleCenter + new Vector2(0, 20));
        _ = ShowButtons(ManyButtons, WindowOptions);
        Release();
        _ = ShowButtons(ManyButtons, WindowOptions);
        _ = ShowButtons(ManyButtons, WindowOptions);

        Assert.True(Move(new Vector2(20, 120)));
    }

    [Fact]
    public void ShowingWidgetsMakesNoGarbage()
    {
        InitializeOrSkip();
        var isOn = false;
        var value = 0.5f;
        ShowEverything(ref isOn, ref value);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            ShowEverything(ref isOn, ref value);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static Vector2 _mousePosition;

    private static bool Move(Vector2 position)
    {
        _mousePosition = position;
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static void Press()
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Left,
            MousePosition = _mousePosition
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void Release()
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseButtonUp,
            MouseButton = MouseButton.Left,
            MousePosition = _mousePosition
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void Turn(float notches)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = new Vector2(0, notches),
            MousePosition = _mousePosition
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static int ClickAfterAFrame(
        int count,
        in UiWindowOptions options,
        Vector2 position)
    {
        _ = Move(position);
        _ = ShowButtons(count, options);
        Click(position);
        return ShowButtons(count, options);
    }

    private static int ShowButtons(int count, in UiWindowOptions options)
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Buttons"u8, options));
        var clicked = -1;
        for (var i = 0; i < count; i++)
        {
            Ui.PushId(i);
            if (Ui.Button("Go"u8))
            {
                clicked = i;
            }

            Ui.PopId();
        }

        Ui.EndWindow();
        return clicked;
    }

    private static bool ShowIndentedButton()
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.Indent();
        var isClicked = Ui.Button("Go"u8);
        Ui.Unindent();
        Ui.EndWindow();
        return isClicked;
    }

    private static void Click(Vector2 position)
    {
        _ = Move(position);
        Press();
        Release();
    }

    private static bool ShowWindow()
    {
        Ui.BeginFrame(Size, Size, 1);
        var isOpen = Ui.BeginWindow("Test"u8, WindowOptions);
        if (isOpen)
        {
            Ui.Text("Hello"u8);
            Ui.EndWindow();
        }

        return isOpen;
    }

    private static bool ShowButton()
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        var isClicked = Ui.Button("Go"u8);
        Ui.EndWindow();
        return isClicked;
    }

    private static bool ShowTwoButtons(out bool isSecondClicked)
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.PushId(0);
        var isFirstClicked = Ui.Button("Go"u8);
        Ui.PopId();
        Ui.PushId(1);
        isSecondClicked = Ui.Button("Go"u8);
        Ui.PopId();
        Ui.EndWindow();
        return isFirstClicked;
    }

    private static bool ShowCheckbox(ref bool isOn)
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        var isChanged = Ui.Checkbox("On"u8, ref isOn);
        Ui.EndWindow();
        return isChanged;
    }

    private static bool ShowSlider(ref float value)
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        var isChanged = Ui.Slider(
            "Value"u8,
            ref value,
            0,
            10);
        Ui.EndWindow();
        return isChanged;
    }

    private static bool ShowWholeSlider(ref int value)
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        var isChanged = Ui.Slider(
            "Value"u8,
            ref value,
            0,
            4);
        Ui.EndWindow();
        return isChanged;
    }

    private static bool ShowHeader()
    {
        Ui.BeginFrame(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        var isOpen = Ui.CollapsingHeader("More"u8);
        Ui.EndWindow();
        return isOpen;
    }

    private static void ShowEverything(ref bool isOn, ref float value)
    {
        Ui.BeginFrame(Size, Size, 1);
        if (Ui.BeginWindow("Everything"u8, WindowOptions))
        {
            Ui.Text("Frame {0}"u8, 1);
            _ = Ui.Button("Go"u8);
            Ui.SameLine();
            _ = Ui.Checkbox("On"u8, ref isOn);
            _ = Ui.Slider(
                "Value"u8,
                ref value,
                0,
                1);
            Ui.Separator();
            Ui.PlotLines("Values"u8, PlotValues);
            if (Ui.CollapsingHeader("More"u8))
            {
                Ui.Indent();
                Ui.Text("Inside"u8);
                Ui.Unindent();
            }

            Ui.EndWindow();
        }
    }

    private static bool IsPlotLine(uint[] pixels, Vector2 position)
    {
        var red = pixels[((int)position.Y * Size) + (int)position.X] & 0xFF;
        return red is > 140 and < 170;
    }

    private static int CountPlotTextPixels(uint[] pixels)
    {
        var count = 0;
        for (var y = (int)PlotTopLeft.Y; y <= (int)PlotBottomLeft.Y; y++)
        {
            for (var x = (int)PlotTopLeft.X; x <= (int)PlotTopRight.X; x++)
            {
                var pixel = pixels[(y * Size) + x];
                var green = (pixel >> 8) & 0xFF;
                if ((pixel & 0xFF) > 240 && green > 240)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static bool IsHoveredPlotLine(uint[] pixels, Vector2 position)
    {
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        var green = (pixel >> 8) & 0xFF;
        return (pixel & 0xFF) > 240 && green is > 95 and < 125;
    }

    private uint[] ShowPlot(DequeFixed<float> values)
    {
        Ui.BeginFrame(Size, Size, 1);
        var windowOptions = new UiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(100, 80)
        };
        Assert.True(Ui.BeginWindow("Plot"u8, windowOptions));
        var plotOptions = new UiPlotOptions
        {
            Size = new Vector2(60, 30)
        };
        Ui.PlotLines(
            "##plot"u8,
            values,
            plotOptions);
        Ui.EndWindow();
        return DrawAndRead();
    }

    private uint[] ShowPlot(float[] values, in UiPlotOptions options)
    {
        Ui.BeginFrame(Size, Size, 1);
        var windowOptions = new UiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(100, 80)
        };
        Assert.True(Ui.BeginWindow("Plot"u8, windowOptions));
        var plotOptions = new UiPlotOptions
        {
            Minimum = options.Minimum,
            Maximum = options.Maximum,
            Size = new Vector2(60, 30),
            Offset = options.Offset,
            HasColumnPerValue = options.HasColumnPerValue
        };
        Ui.PlotLines(
            "##plot"u8,
            values,
            plotOptions);
        Ui.EndWindow();
        return DrawAndRead();
    }

    private static bool IsRed(uint[] pixels, Vector2 position)
    {
        return (pixels[((int)position.Y * Size) + (int)position.X] & 0xFF) > 200;
    }

    private uint[] ShowWindowWithShapeAfterIt()
    {
        Ui.BeginFrame(Size, Size, 1);
        var options = new UiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(60, 80)
        };
        Assert.True(Ui.BeginWindow("Window"u8, options));
        Ui.EndWindow();
        var shape = new UiRectangle
        {
            Position = new Vector2(0, 50),
            Size = new Vector2(Size, 20)
        };
        Ui.AddRectangle(shape, new Vector4(1, 0, 0, 1));
        return DrawAndRead();
    }

    private static bool IsWindow(uint[] pixels, Vector2 position)
    {
        return (pixels[((int)position.Y * Size) + (int)position.X] & 0xFFFFFF) != 0;
    }

    private uint[] ShowFittedWindow()
    {
        Ui.BeginFrame(Size, Size, 1);
        var options = new UiWindowOptions
        {
            Position = new Vector2(10, 10)
        };
        Assert.True(Ui.BeginWindow("Fitted"u8, options));
        Ui.Text("Fits its text"u8);
        Ui.EndWindow();
        return DrawAndRead();
    }

    private static bool IsBorder(uint[] pixels, Vector2 position)
    {
        var red = pixels[((int)position.Y * Size) + (int)position.X] & 0xFF;
        return red is > 50 and < 80;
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
    }

    private uint[] ShowOverlappingWindows()
    {
        Ui.BeginFrame(Size, Size, 1);
        var first = new UiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(60, 80)
        };
        var second = new UiWindowOptions
        {
            Position = new Vector2(40, 40),
            Size = new Vector2(60, 60)
        };
        Assert.True(Ui.BeginWindow("First"u8, first));
        Ui.EndWindow();
        Assert.True(Ui.BeginWindow("Second"u8, second));
        Ui.EndWindow();
        return DrawAndRead();
    }

    private uint[] DrawAndRead()
    {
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
