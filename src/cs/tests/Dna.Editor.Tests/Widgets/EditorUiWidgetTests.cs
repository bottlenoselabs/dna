// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiWidgetTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;

    private static readonly EditorUiWindowOptions WindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly Vector2 ButtonCenter = new(35, 62);
    private static readonly Vector2 InsideFirstButton = new(35, 66);
    private static readonly Vector2 TitleCenter = new(50, 24);
    private static readonly Vector2 ArrowCenter = new(24, 24);
    private static readonly Vector2 Outside = new(120, 120);
    private static readonly Vector2 OnTheWindowsArrowDown = new(20, 22);
    private static readonly Vector2 OnTheWindowsArrowRight = new(22, 20);
    private static readonly Vector2 OnTheHeadersArrowDown = new(32, 62);
    private static readonly Vector2 OnTheHeadersArrowRight = new(34, 60);
    private static readonly Vector2 OnTheCheckMark = new(30, 62);
    private static readonly Vector2 BesideTheCheckMark = new(24, 57);
    private static readonly Vector2 InsideIndentedButton = new(50, 62);
    private static readonly Vector2 InsideTheScreenAtItsBottom = new(35, 230);
    private static readonly Vector2 BelowAFittedWindow = new(35, 250);
    private const int BodyTop = 38;
    private const uint MostlyText = 160;
    private const int ButtonLeft = 22;
    private const int ButtonRight = 49;
    private const int ManyButtons = 20;
    private const int FewButtons = 2;

    private static readonly float[] PlotValues = [0, 2, 1, 3];
    private static readonly Vector2 PlotBottomLeft = new(23, 78);
    private static readonly Vector2 PlotTopLeft = new(23, 51);
    private static readonly Vector2 PlotTopRight = new(80, 51);
    private static readonly Vector2 PlotMiddle = new(52, 65);
    private static readonly Vector2 PlotNearBottomLeft = new(30, 75);
    private static readonly Vector2 PlotThresholdDash = new(24, 64);
    private static readonly Vector2 PlotThresholdGap = new(27, 64);
    private const int PlotColumnCount = 58;
    private const int PlotCornerTextWidth = 12;
    private const uint BrighterThanAPlotLine = 0x80;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public EditorUiWidgetTests()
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
    public void GivenAButton_WhenTheMouseIsPressedAndReleasedOnIt_ThenItIsClickedOnce()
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
    public void GivenAButton_WhenTheMouseIsPressedElsewhereAndReleasedOnIt_ThenItIsNotClicked()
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
    public void GivenTwoButtonsWithTheSameLabel_WhenOneIsClicked_ThenTheirIdsTellThemApart()
    {
        InitializeOrSkip();
        _ = ShowTwoButtons(out _);
        _ = ShowTwoButtons(out _);

        Click(ButtonCenter);

        Assert.True(ShowTwoButtons(out var isSecondClicked));
        Assert.False(isSecondClicked);
    }

    [Fact]
    public void GivenACheckbox_WhenItIsClicked_ThenItChanges()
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

    [Fact]
    public void GivenACheckbox_WhenItIsOn_ThenItShowsACheckMark()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var isOn = false;
        _ = ShowCheckbox(ref isOn);
        _ = ShowCheckbox(ref isOn);
        var off = DrawAndRead();

        isOn = true;
        _ = ShowCheckbox(ref isOn);
        var on = DrawAndRead();

        Assert.True(IsColor(off, OnTheCheckMark, UiColors.BackgroundViewport));
        Assert.True(IsColor(off, BesideTheCheckMark, UiColors.BackgroundViewport));
        Assert.True(IsColor(on, OnTheCheckMark, UiColors.OnAccent));
        Assert.True(IsColor(on, BesideTheCheckMark, UiColors.Accent));
    }

    [Theory]
    [InlineData(22, 0f)]
    [InlineData(82, 5f)]
    [InlineData(141, 10f)]
    public void GivenASlider_WhenItIsPressed_ThenItTakesTheValueThere(float x, float expected)
    {
        InitializeOrSkip();
        var value = 2.5f;
        _ = ShowSlider(ref value);
        _ = ShowSlider(ref value);

        _ = Move(new Vector2(x, ButtonCenter.Y));
        Press();
        _ = ShowSlider(ref value);

        Assert.Equal(expected, value, 0.01f);
    }

    [Fact]
    public void GivenASlider_WhenAnotherIsShown_ThenItsNumberIsAValueThatEndsAtTheSamePlace()
    {
        InitializeOrSkip();
        var value = 2.5f;
        var whole = 2;
        var two = (uint)UiFont.GetCell(UiTextStyle.Value, new Rune('2'));
        var widthOfACharacter = Ui.MeasureText("2"u8, UiTextStyle.Value).X;
        _ = ShowSlider(ref value);
        _ = ShowSlider(ref value);
        var firstOfFour = Assert.Single(Ui.State.Quads.AsSpan().ToArray(), quad => quad.Kind == UiQuadKind.Glyph && quad.Index == two);
        _ = ShowWholeSlider(ref whole);

        _ = ShowWholeSlider(ref whole);

        var onlyOne = Assert.Single(Ui.State.Quads.AsSpan().ToArray(), quad => quad.Kind == UiQuadKind.Glyph && quad.Index == two);
        Assert.Equal(firstOfFour.ShapeTopLeft.X + (3 * widthOfACharacter), onlyOne.ShapeTopLeft.X);
        Assert.Equal(firstOfFour.ShapeTopLeft.Y, onlyOne.ShapeTopLeft.Y);
    }

    [Fact]
    public void GivenAHeldSlider_WhenTheMouseMoves_ThenItFollowsTheMouseUntilTheRelease()
    {
        InitializeOrSkip();
        var value = 0;
        _ = ShowWholeSlider(ref value);
        _ = ShowWholeSlider(ref value);
        _ = Move(new Vector2(22, ButtonCenter.Y));
        Press();
        _ = ShowWholeSlider(ref value);
        Assert.Equal(0, value);

        _ = Move(new Vector2(82, 200));
        Assert.True(ShowWholeSlider(ref value));
        Assert.Equal(2, value);
        Release();
        _ = ShowWholeSlider(ref value);
        _ = Move(new Vector2(141, ButtonCenter.Y));
        _ = ShowWholeSlider(ref value);

        Assert.Equal(2, value);
    }

    [Fact]
    public void GivenAWindow_WhenItsTitleIsDragged_ThenItMoves()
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
    public void GivenAnOpenWindow_WhenItsArrowIsClickedTwice_ThenItCollapsesAndOpens()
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
    public void GivenAnOpenWindow_WhenItIsCollapsed_ThenItsArrowPointsRightAndNoLongerDown()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowWindow();
        _ = ShowWindow();
        var open = DrawAndRead();

        Click(ArrowCenter);
        _ = ShowWindow();
        _ = Move(Outside);
        _ = ShowWindow();
        var collapsed = DrawAndRead();

        Assert.True(IsInk(open, OnTheWindowsArrowDown));
        Assert.False(IsInk(open, OnTheWindowsArrowRight));
        Assert.False(IsInk(collapsed, OnTheWindowsArrowDown));
        Assert.True(IsInk(collapsed, OnTheWindowsArrowRight));
    }

    [Fact]
    public void GivenAClosedPanel_WhenItsHeaderIsClickedTwice_ThenItOpensAndCloses()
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
    public void GivenAClosedPanel_WhenItIsOpened_ThenItsArrowPointsDownAndNoLongerRight()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowHeader();
        _ = ShowHeader();
        var closed = DrawAndRead();

        Click(ButtonCenter);
        _ = ShowHeader();
        _ = ShowHeader();
        var open = DrawAndRead();

        Assert.True(IsInk(closed, OnTheHeadersArrowRight));
        Assert.False(IsInk(closed, OnTheHeadersArrowDown));
        Assert.False(IsInk(open, OnTheHeadersArrowRight));
        Assert.True(IsInk(open, OnTheHeadersArrowDown));
    }

    [Fact]
    public void GivenAWindow_WhenTheMouseMoves_ThenTheUiSaysWhetherItIsOnTheWindow()
    {
        InitializeOrSkip();
        _ = ShowButton();
        _ = ShowButton();

        Assert.True(Move(ButtonCenter));
        Assert.True(Move(TitleCenter));
        Assert.False(Move(Outside));
    }

    [Fact]
    public void GivenTheMouseOnAWindow_WhenAKeyIsPressed_ThenItIsTheGames()
    {
        InitializeOrSkip();
        _ = ShowButton();
        _ = ShowButton();
        var keyDown = new InputEvent
        {
            Type = InputEventType.KeyDown,
            MousePosition = ButtonCenter
        };

        Assert.False(Ui.HandleEvent(keyDown));
    }

    [Fact]
    public void GivenTwoOverlappingWindows_WhenTheLowerIsClicked_ThenItIsDrawnOnTop()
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
    public void GivenAWindow_WhenAShapeIsAddedAfterIt_ThenTheShapeIsDrawnUnderTheWindow()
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
    public void WhenAFittedWindowIsShown_ThenItIsDrawnFromItsSecondFrame()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var insideTheWindow = new Vector2(20, 20);

        Assert.False(IsWindow(ShowFittedWindow(), insideTheWindow));
        Assert.True(IsWindow(ShowFittedWindow(), insideTheWindow));
    }

    [Fact]
    public void WhenAPlotIsDrawn_ThenItsLineGoesThroughItsValues()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var pixels = ShowPlot([0, 1], default);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
        Assert.False(IsPlotLine(pixels, PlotTopLeft));
    }

    [Fact]
    public void GivenAPlotWithARangeInItsOptions_WhenItIsDrawn_ThenItsLineIsInThatRange()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiPlotOptions
        {
            Minimum = 0,
            Maximum = 2
        };

        var pixels = ShowPlot([0, 1], options);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.True(IsPlotLine(pixels, new Vector2(PlotTopRight.X, PlotMiddle.Y)));
        Assert.False(IsPlotLine(pixels, PlotTopRight));
    }

    [Fact]
    public void GivenAPlotWithAnOffset_WhenItIsDrawn_ThenItStartsAtTheOffset()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiPlotOptions { Offset = 1 };

        var pixels = ShowPlot([1, 0], options);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
    }

    [Fact]
    public void GivenADequeThatLostItsFirstValue_WhenItIsPlotted_ThenThePlotStartsAtItsFront()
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
    public void WhenAValueThatIsNotANumberIsPlotted_ThenThePlotHasAGap()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var pixels = ShowPlot([0, float.NaN, 1], default);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.False(IsPlotLine(pixels, PlotMiddle));
        Assert.True(IsPlotLine(pixels, PlotTopRight));
    }

    [Fact]
    public void GivenAPlotWithAColumnPerValue_WhenItIsDrawn_ThenItEndsAtTheRightAndNothingIsBeforeItsFirst()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiPlotOptions { HasColumnPerValue = true };

        var pixels = ShowPlot([0, 1], options);

        Assert.True(IsPlotLine(pixels, PlotTopRight));
        Assert.True(IsPlotLine(pixels, new Vector2(PlotTopRight.X - 1, PlotBottomLeft.Y)));
        Assert.False(IsPlotLine(pixels, new Vector2(PlotTopRight.X - 2, PlotBottomLeft.Y)));
        Assert.False(IsPlotLine(pixels, PlotBottomLeft));
    }

    [Fact]
    public void GivenAPlotWithMoreValuesThanColumns_WhenItIsDrawn_ThenTheFirstValuesAreLeftOut()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiPlotOptions { HasColumnPerValue = true };
        var values = new float[PlotColumnCount + 1];
        values[0] = 1;

        var pixels = ShowPlot(values, options);

        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
        Assert.False(IsPlotLine(pixels, PlotTopLeft));
    }

    [Fact]
    public void GivenAPlotWithAGap_WhenTheMouseIsOnTheGap_ThenNoValueIsShown()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiPlotOptions { HasColumnPerValue = true };
        _ = ShowPlot([0, 1], options);

        _ = Move(new Vector2(PlotBottomLeft.X + 10, PlotMiddle.Y));
        _ = ShowPlot([0, 1], options);
        var onAGap = ShowPlot([0, 1], options);
        _ = Move(new Vector2(PlotTopRight.X, PlotMiddle.Y));
        _ = ShowPlot([0, 1], options);
        var onAValue = ShowPlot([0, 1], options);

        Assert.Equal(0, CountPlotTextPixels(onAGap));
        Assert.True(CountPlotTextPixels(onAValue) > 0);
    }

    [Fact]
    public void GivenAPlotWithANameAndAnOverlay_WhenItIsDrawn_ThenTheyAreAtItsTopLeftAndTopRight()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiPlotOptions { Overlay = "9"u8 };

        var named = ShowPlot(
            "V"u8,
            [0, 0],
            options);
        var plain = ShowPlot([0, 0], default);

        Assert.True(CountTextPixels(named, PlotTopLeft) > 0);
        Assert.True(CountTextPixels(named, PlotTopRight - new Vector2(PlotCornerTextWidth, 0)) > 0);
        Assert.Equal(0, CountTextPixels(plain, PlotTopLeft));
        Assert.Equal(0, CountTextPixels(plain, PlotTopRight - new Vector2(PlotCornerTextWidth, 0)));
    }

    [Fact]
    public void WhenAPlotOfBarsIsDrawn_ThenItFillsUnderEachValue()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var bars = new EditorUiPlotOptions { Kind = EditorUiPlotKind.Bars };

        var barPixels = ShowPlot([0, 1], bars);
        var linePixels = ShowPlot([0, 1], default);

        Assert.True(IsPlotLine(barPixels, new Vector2(PlotTopRight.X, PlotBottomLeft.Y)));
        Assert.True(IsPlotLine(barPixels, PlotTopRight));
        Assert.False(IsPlotLine(linePixels, new Vector2(PlotTopRight.X, PlotBottomLeft.Y)));
    }

    [Fact]
    public void GivenAThresholdWithALabel_WhenItsPlotIsDrawn_ThenItIsADashedLineInTheWarningColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var labelled = new EditorUiPlotOptions
        {
            Threshold = 0.5f,
            ThresholdLabel = "B"u8
        };
        var unlabelled = new EditorUiPlotOptions { Threshold = 0.5f };

        var labelledPixels = ShowPlot([0, 1], labelled);
        var unlabelledPixels = ShowPlot([0, 1], unlabelled);

        Assert.True(IsColor(labelledPixels, PlotThresholdDash, UiColors.Warning));
        Assert.False(IsColor(labelledPixels, PlotThresholdGap, UiColors.Warning));
        Assert.False(IsColor(unlabelledPixels, PlotThresholdDash, UiColors.Warning));
    }

    [Fact]
    public void GivenAThresholdAboveTheValues_WhenItsPlotIsDrawn_ThenTheRangeIsWider()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiPlotOptions
        {
            Threshold = 2,
            ThresholdLabel = "B"u8
        };

        var pixels = ShowPlot([0, 1], options);

        Assert.True(IsPlotLine(pixels, new Vector2(PlotTopRight.X, PlotThresholdDash.Y)));
        Assert.False(IsPlotLine(pixels, PlotTopRight));
        Assert.True(IsColor(pixels, PlotTopRight, UiColors.Warning));
    }

    [Fact]
    public void GivenAPlot_WhenTheMouseIsOnIt_ThenThePlotShowsWhereItIs()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowPlot([0, 1], default);
        _ = Move(PlotNearBottomLeft);
        _ = ShowPlot([0, 1], default);

        var pixels = ShowPlot([0, 1], default);

        Assert.True(IsColor(pixels, PlotNearBottomLeft, UiColors.Text));
        Assert.True(IsPlotLine(pixels, PlotBottomLeft));
    }

    [Fact]
    public void GivenNoWindow_WhenAWidgetIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);

        Assert.False(EditorUi.Button("Go"u8));

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindow_WhenAnotherBeginsInsideOfIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);

        Assert.True(EditorUi.BeginWindow("Outer"u8, WindowOptions));
        Assert.False(EditorUi.BeginWindow("Inner"u8, WindowOptions));
        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoWindow_WhenAWindowIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);

        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAsManyIdsAsTheUiHolds_WhenOneMoreIsPushed_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        for (var i = 0; i < Ui.MaximumIdDepth; i++)
        {
            Ui.PushId(i);
        }

        Assert.Empty(LogMessages.Messages);

        Ui.PushId(Ui.MaximumIdDepth);

        Assert.Contains("Ui.PushId was called", LogMessages.Messages[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnIndentedButton_WhenItIsClicked_ThenItIsFurtherRight()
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
    public void GivenAWindowThatIsNotIndented_WhenItIsUnindented_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.Unindent();
        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowThatIsStillIndented_WhenItEnds_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.Indent();
        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowTallerThanTheScreen_WhenTheWheelTurns_ThenItScrolls()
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
    public void GivenAWindowThatFits_WhenTheWheelTurns_ThenItStaysWhereItIs()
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
    public void GivenAWindowWithAScrollbar_WhenTheScrollbarIsDraggedDown_ThenTheWindowScrollsToTheEnd()
    {
        InitializeOrSkip();
        var options = new EditorUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(80, 120)
        };
        _ = ShowButtons(ManyButtons, options);
        _ = ShowButtons(ManyButtons, options);

        _ = Move(new Vector2(86, 60));
        Press();
        _ = ShowButtons(ManyButtons, options);
        _ = Move(new Vector2(86, 129));
        _ = ShowButtons(ManyButtons, options);
        Release();
        _ = ShowButtons(ManyButtons, options);

        Assert.Equal(ManyButtons - 1, ClickAfterAFrame(ManyButtons, options, new Vector2(35, 106)));
    }

    [Fact]
    public void GivenAFittedWindowTallerThanTheScreen_WhenItIsDrawn_ThenItStopsAboveTheScreensBottom()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowButtons(ManyButtons, WindowOptions);
        _ = ShowButtons(ManyButtons, WindowOptions);

        var pixels = DrawAndRead();

        Assert.True(IsWindow(pixels, InsideTheScreenAtItsBottom));
        Assert.False(IsWindow(pixels, BelowAFittedWindow));
    }

    [Fact]
    public void GivenAFittedWindowTallerThanTheScreen_WhenItIsDraggedDown_ThenItKeepsItsHeight()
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

        Assert.True(Move(BelowAFittedWindow));
    }

    [Fact]
    public void GivenAButton_WhenTextIsOnTheSameLine_ThenItIsLevelWithTheButtonsLabel()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowButtonWithTextBesideIt();

        var pixels = ShowButtonWithTextBesideIt();

        var labelTop = FindTopOfText(pixels, ButtonLeft, ButtonRight);
        Assert.True(labelTop > BodyTop);
        Assert.Equal(labelTop, FindTopOfText(pixels, ButtonRight, Size));
    }

    [Fact]
    public void GivenAWindowWithWidgets_WhenItIsShown_ThenNoGarbageIsMade()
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
        in EditorUiWindowOptions options,
        Vector2 position)
    {
        _ = Move(position);
        _ = ShowButtons(count, options);
        Click(position);
        return ShowButtons(count, options);
    }

    private static int ShowButtons(int count, in EditorUiWindowOptions options)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Buttons"u8, options));
        var clicked = -1;
        for (var i = 0; i < count; i++)
        {
            Ui.PushId(i);
            if (EditorUi.Button("Go"u8))
            {
                clicked = i;
            }

            Ui.PopId();
        }

        EditorUi.EndWindow();
        return clicked;
    }

    private static bool ShowIndentedButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.Indent();
        var isClicked = EditorUi.Button("Go"u8);
        EditorUi.Unindent();
        EditorUi.EndWindow();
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        var isOpen = EditorUi.BeginWindow("Test"u8, WindowOptions);
        if (isOpen)
        {
            EditorUi.Text("Hello"u8);
            EditorUi.EndWindow();
        }

        return isOpen;
    }

    private static bool ShowButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isClicked = EditorUi.Button("Go"u8);
        EditorUi.EndWindow();
        return isClicked;
    }

    private static bool ShowTwoButtons(out bool isSecondClicked)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        Ui.PushId(0);
        var isFirstClicked = EditorUi.Button("Go"u8);
        Ui.PopId();
        Ui.PushId(1);
        isSecondClicked = EditorUi.Button("Go"u8);
        Ui.PopId();
        EditorUi.EndWindow();
        return isFirstClicked;
    }

    private static bool ShowCheckbox(ref bool isOn)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.Checkbox("On"u8, ref isOn);
        EditorUi.EndWindow();
        return isChanged;
    }

    private static bool ShowSlider(ref float value)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.Slider(
            "Value"u8,
            ref value,
            0,
            10);
        EditorUi.EndWindow();
        return isChanged;
    }

    private static bool ShowWholeSlider(ref int value)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.Slider(
            "Value"u8,
            ref value,
            0,
            4);
        EditorUi.EndWindow();
        return isChanged;
    }

    private static bool ShowHeader()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = EditorUiTestFrame.ShowCollapsedPanel("More"u8);
        EditorUi.EndWindow();
        return isOpen;
    }

    private static void ShowEverything(ref bool isOn, ref float value)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        if (EditorUi.BeginWindow("Everything"u8, WindowOptions))
        {
            EditorUi.Text("Frame {0}"u8, 1);
            _ = EditorUi.Button("Go"u8);
            EditorUi.SameLine();
            _ = EditorUi.Checkbox("On"u8, ref isOn);
            _ = EditorUi.Slider(
                "Value"u8,
                ref value,
                0,
                1);
            EditorUi.Separator();
            EditorUi.Plot("Values"u8, PlotValues);
            if (EditorUi.BeginPanel("More"u8, EditorUiTestFrame.CollapsedPanel))
            {
                EditorUi.Text("Inside"u8);
                EditorUi.EndPanel();
            }

            EditorUi.EndWindow();
        }
    }

    private static bool IsColor(
        uint[] pixels,
        Vector2 position,
        Vector4 color)
    {
        var red = (uint)MathF.Round(color.X * 255);
        var green = (uint)MathF.Round(color.Y * 255);
        var blue = (uint)MathF.Round(color.Z * 255);
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        return (pixel & 0xFFFFFF) == (red | (green << 8) | (blue << 16));
    }

    private static bool IsInk(uint[] pixels, Vector2 position)
    {
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        var color = new Vector4(pixel & 0xFF, (pixel >> 8) & 0xFF, (pixel >> 16) & 0xFF, byte.MaxValue) / byte.MaxValue;
        return Vector4.DistanceSquared(color, UiColors.TextMuted) < Vector4.DistanceSquared(color, UiColors.BackgroundRaised);
    }

    private static bool IsText(uint[] pixels, Vector2 position)
    {
        var red = pixels[((int)position.Y * Size) + (int)position.X] & 0xFF;
        return red > MostlyText;
    }

    private static bool IsPlotLine(uint[] pixels, Vector2 position)
    {
        return IsColor(pixels, position, UiColors.Accent);
    }

    private static int CountTextPixels(uint[] pixels, Vector2 topLeft)
    {
        var count = 0;
        for (var y = (int)topLeft.Y; y < (int)topLeft.Y + UiTextStyles.LabelHeight; y++)
        {
            for (var x = (int)topLeft.X; x < (int)topLeft.X + PlotCornerTextWidth; x++)
            {
                if (IsBrighterThanAPlotLine(pixels, new Vector2(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static bool IsBrighterThanAPlotLine(uint[] pixels, Vector2 position)
    {
        var red = pixels[((int)position.Y * Size) + (int)position.X] & 0xFF;
        return red > BrighterThanAPlotLine;
    }

    private static int CountPlotTextPixels(uint[] pixels)
    {
        var count = 0;
        for (var y = (int)PlotTopLeft.Y; y <= (int)PlotBottomLeft.Y; y++)
        {
            for (var x = (int)PlotTopLeft.X; x < (int)PlotTopRight.X; x++)
            {
                if (IsText(pixels, new Vector2(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int FindTopOfText(
        uint[] pixels,
        int left,
        int right)
    {
        for (var y = BodyTop; y < Size; y++)
        {
            for (var x = left; x < right; x++)
            {
                if (IsText(pixels, new Vector2(x, y)))
                {
                    return y;
                }
            }
        }

        return -1;
    }

    private uint[] ShowButtonWithTextBesideIt()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("H"u8);
        EditorUi.SameLine();
        EditorUi.Text("H"u8);
        EditorUi.EndWindow();
        return DrawAndRead();
    }

    private uint[] ShowPlot(DequeFixed<float> values)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        var windowOptions = new EditorUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(100, 90)
        };
        Assert.True(EditorUi.BeginWindow("Plot"u8, windowOptions));
        var plotOptions = new EditorUiPlotOptions
        {
            Size = new Vector2(60, 30)
        };
        EditorUi.Plot(
            "##plot"u8,
            values,
            plotOptions);
        EditorUi.EndWindow();
        return DrawAndRead();
    }

    private uint[] ShowPlot(float[] values, in EditorUiPlotOptions options)
    {
        return ShowPlot(
            "##plot"u8,
            values,
            options);
    }

    private uint[] ShowPlot(
        ReadOnlySpan<byte> label,
        float[] values,
        in EditorUiPlotOptions options)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        var windowOptions = new EditorUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(100, 90)
        };
        Assert.True(EditorUi.BeginWindow("Plot"u8, windowOptions));
        var plotOptions = new EditorUiPlotOptions
        {
            Minimum = options.Minimum,
            Maximum = options.Maximum,
            Size = new Vector2(60, 30),
            Offset = options.Offset,
            HasColumnPerValue = options.HasColumnPerValue,
            Kind = options.Kind,
            Overlay = options.Overlay,
            Threshold = options.Threshold,
            ThresholdLabel = options.ThresholdLabel
        };
        EditorUi.Plot(
            label,
            values,
            plotOptions);
        EditorUi.EndWindow();
        return DrawAndRead();
    }

    private static bool IsRed(uint[] pixels, Vector2 position)
    {
        return (pixels[((int)position.Y * Size) + (int)position.X] & 0xFF) > 200;
    }

    private uint[] ShowWindowWithShapeAfterIt()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        var options = new EditorUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(60, 80)
        };
        Assert.True(EditorUi.BeginWindow("Window"u8, options));
        EditorUi.EndWindow();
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        var options = new EditorUiWindowOptions
        {
            Position = new Vector2(10, 10)
        };
        Assert.True(EditorUi.BeginWindow("Fitted"u8, options));
        EditorUi.Text("Fits its text"u8);
        EditorUi.EndWindow();
        return DrawAndRead();
    }

    private static bool IsBorder(uint[] pixels, Vector2 position)
    {
        return IsColor(pixels, position, UiColors.BorderStrong);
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

    private uint[] ShowOverlappingWindows()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        var first = new EditorUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(60, 80)
        };
        var second = new EditorUiWindowOptions
        {
            Position = new Vector2(40, 40),
            Size = new Vector2(60, 60)
        };
        Assert.True(EditorUi.BeginWindow("First"u8, first));
        EditorUi.EndWindow();
        Assert.True(EditorUi.BeginWindow("Second"u8, second));
        EditorUi.EndWindow();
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
