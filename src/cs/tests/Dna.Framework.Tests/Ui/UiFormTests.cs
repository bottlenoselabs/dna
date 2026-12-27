// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiFormTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int FirstWindowIndex = 4;
    private const float ContentLeft = 22;
    private const float ContentRight = 234;
    private const float LabelWidth = 72;
    private const float ControlLeft = ContentLeft + LabelWidth + UiSizes.LabelGap;
    private const float FirstRowTop = 50;
    private const float FirstRowMiddle = 62;
    private const float RowTextTop = (UiSizes.RowHeight - UiTextStyles.LabelHeight) / 2;
    private const float FittedWidth = 232;
    private const float StartOfSlider = 0.25f;
    private const float Close = 0.0001f;
    private const float InsideOfARowsBorder = 4;
    private const uint PanelRed = 0x1E;
    private const uint RaisedRed = 0x2A;
    private const uint MostlyText = 100;
    private const uint MutedRed = 0x9A;
    private const float LabelLeftOutsideOfAForm = 142 + UiSizes.LabelGap;

    private static readonly UiWindowOptions WideWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly UiWindowOptions NarrowWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(150, 200)
    };

    private static readonly UiWindowOptions FittedWindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly UiFormOptions WiderLabels = new() { LabelWidth = 100 };
    private static readonly Vector2 Outside = new(250, 250);
    private static readonly Vector2 AtTheRightOfTheFirstOption = new(228, 93);
    private static readonly Vector2 AtTheRightOfANarrowWindowsFirstOption = new(222, 93);
    private static readonly Vector2 OnTheNarrowWindowsButton = new(120, 62);
    private static readonly Vector2 AtTheEndOfTheSlidersRail = new(180, 62);
    private static readonly Vector2 AfterTheSlidersRail = new(188, 62);
    private static readonly Vector2 RightOfTheButtonsOutline = new(237, 62);
    private static readonly Vector2 OnTheButtonsOutline = new(235, 62);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;
    private float _value = StartOfSlider;
    private bool _isOn;
    private bool _isOtherOn;

    public UiFormTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(50, false)]
    [InlineData(109, false)]
    [InlineData(110, true)]
    [InlineData(233, true)]
    [InlineData(234, false)]
    public void GivenADropdownInAForm_WhenItsRowIsClicked_ThenItsButtonIsFromTheLabelColumnToTheRightEdge(float x, bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowDropdownInAForm(WideWindowOptions, default));
        Assert.False(ShowDropdownInAForm(WideWindowOptions, default));

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheButton, ShowDropdownInAForm(WideWindowOptions, default));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(137, false)]
    [InlineData(138, true)]
    public void GivenAFormWithALabelWidth_WhenADropdownsRowIsClicked_ThenItsButtonStartsAfterThatWidth(float x, bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowDropdownInAForm(WideWindowOptions, WiderLabels));
        Assert.False(ShowDropdownInAForm(WideWindowOptions, WiderLabels));

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheButton, ShowDropdownInAForm(WideWindowOptions, WiderLabels));
    }

    [Theory]
    [InlineData(125, false)]
    [InlineData(126, true)]
    public void GivenAnIndentedForm_WhenADropdownsRowIsClicked_ThenItsLabelColumnStartsAtTheIndent(float x, bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowDropdownInAnIndentedForm());
        Assert.False(ShowDropdownInAnIndentedForm());

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheButton, ShowDropdownInAnIndentedForm());
    }

    [Theory]
    [InlineData(22, true)]
    [InlineData(141, true)]
    [InlineData(142, false)]
    public void GivenAFormThatEnded_WhenADropdownsRowIsClicked_ThenItsLabelIsOnItsRightAgain(float x, bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowDropdownAfterAForm());
        Assert.False(ShowDropdownAfterAForm());

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheButton, ShowDropdownAfterAForm());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenADropdownOutsideOfAForm_WhenItIsDrawn_ThenItsLabelIsBrighterThanAMutedOneCanBe()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowDropdownAfterAForm();
        _ = ShowDropdownAfterAForm();

        var pixels = DrawAndRead();

        Assert.Equal(PanelRed, FindBrightestRed(pixels, 142, LabelLeftOutsideOfAForm));
        Assert.True(FindBrightestRed(pixels, LabelLeftOutsideOfAForm, ContentRight) > MutedRed);
    }

    [Fact]
    public void GivenAnOpenListInAForm_WhenAnOptionsRightEndIsClicked_ThenTheListIsAsWideAsItsButton()
    {
        InitializeOrSkip();
        _ = ShowDropdownInAForm(WideWindowOptions, default);
        _ = ShowDropdownInAForm(WideWindowOptions, default);
        Click(new Vector2(ControlLeft, FirstRowMiddle));
        Assert.True(ShowDropdownInAForm(WideWindowOptions, default));
        Assert.True(ShowDropdownInAForm(WideWindowOptions, default));

        Click(AtTheRightOfTheFirstOption);

        Assert.True(ShowDropdownInAForm(WideWindowOptions, default));
        Assert.True(_isOn);
    }

    [Fact]
    public void GivenAFormInATooNarrowWindow_WhenAnOptionIsClicked_ThenTheListIsAsWideAsTheSmallestControl()
    {
        InitializeOrSkip();
        _ = ShowDropdownInAForm(NarrowWindowOptions, default);
        _ = ShowDropdownInAForm(NarrowWindowOptions, default);
        Click(OnTheNarrowWindowsButton);
        Assert.True(ShowDropdownInAForm(NarrowWindowOptions, default));
        Assert.True(ShowDropdownInAForm(NarrowWindowOptions, default));

        Click(AtTheRightOfANarrowWindowsFirstOption);

        Assert.True(ShowDropdownInAForm(NarrowWindowOptions, default));
        Assert.True(_isOn);
    }

    [Fact]
    public void GivenALongValueInAForm_WhenItsDropdownIsDrawn_ThenTheValueAndArrowGoToTheButtonsRightEnd()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowDropdownWithALongValue();
        ShowDropdownWithALongValue();

        var pixels = DrawAndRead();

        Assert.True(FindBrightestRed(pixels, 200, 214) > MostlyText);
        Assert.Equal(RaisedRed, FindBrightestRed(pixels, 214, 218));
        Assert.True(FindBrightestRed(pixels, 218, 230) > MostlyText);
        Assert.Equal(RaisedRed, FindBrightestRed(pixels, 230, 233));
    }

    [Fact]
    public void GivenASliderInAForm_WhenItIsDrawn_ThenItsRailAndValueFillItsRow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowSliderInAForm(WideWindowOptions);
        ShowSliderInAForm(WideWindowOptions);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, AtTheEndOfTheSlidersRail, UiColors.BorderStrong));
        Assert.True(IsColor(pixels, AfterTheSlidersRail, UiColors.BackgroundPanel));
        Assert.Equal(PanelRed, FindBrightestRed(pixels, 186, 200));
        Assert.True(FindBrightestRed(pixels, 200, ContentRight) > PanelRed);
        Assert.Equal(PanelRed, FindBrightestRed(pixels, ContentRight, ContentRight + UiSizes.Space2));
    }

    [Theory]
    [InlineData(50, StartOfSlider)]
    [InlineData(116, 0)]
    [InlineData(148, 0.5f)]
    [InlineData(180, 1)]
    [InlineData(190, StartOfSlider)]
    public void GivenASliderInAForm_WhenItsRowIsPressed_ThenItsTrackIsFromTheLabelColumnToItsValue(float x, float expected)
    {
        InitializeOrSkip();
        ShowSliderInAForm(WideWindowOptions);
        ShowSliderInAForm(WideWindowOptions);

        Press(new Vector2(x, FirstRowMiddle));
        ShowSliderInAForm(WideWindowOptions);

        Assert.Equal(expected, _value, Close);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(29, false)]
    [InlineData(109, false)]
    [InlineData(110, true)]
    public void GivenACheckboxInAForm_WhenItsRowIsClicked_ThenItStartsAtTheControlColumn(float x, bool isOnTheCheckbox)
    {
        InitializeOrSkip();
        ShowTwoCheckboxesInAForm();
        ShowTwoCheckboxesInAForm();

        Click(new Vector2(x, FirstRowMiddle));
        ShowTwoCheckboxesInAForm();

        Assert.Equal(isOnTheCheckbox, _isOn);
        Assert.False(_isOtherOn);
    }

    [Fact]
    public void GivenTwoCheckboxesOnALineOfAForm_WhenTheSecondIsClicked_ThenItFollowsTheFirst()
    {
        InitializeOrSkip();
        ShowTwoCheckboxesInAForm();
        ShowTwoCheckboxesInAForm();
        var firstsRight = ControlLeft + 14 + UiSizes.Space2 + Ui.MeasureText("A"u8).X;

        Click(new Vector2(firstsRight + UiSizes.Space2 + 1, FirstRowMiddle));
        ShowTwoCheckboxesInAForm();

        Assert.False(_isOn);
        Assert.True(_isOtherOn);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFittedWindow_WhenAFormIsShown_ThenItStaysAsWideAsTheLabelsAndSmallestControls()
    {
        InitializeOrSkip();

        for (var frame = 0; frame < 5; frame++)
        {
            _ = ShowDropdownInAForm(FittedWindowOptions, default);
        }

        Assert.Equal(FittedWidth, Ui.State.Windows[FirstWindowIndex].Size.X);
        for (var frame = 0; frame < 5; frame++)
        {
            ShowSliderInAForm(FittedWindowOptions);
        }

        Assert.Equal(FittedWidth, Ui.State.Windows[FirstWindowIndex].Size.X);
    }

    [Fact]
    public void GivenAFittedWindow_WhenAFieldWithAWideValueIsShown_ThenTheWindowIsAsWideAsTheValue()
    {
        InitializeOrSkip();
        var valueWidth = Ui.MeasureText("A value that is much wider than the smallest control"u8, UiTextStyle.Value).X;

        for (var frame = 0; frame < 3; frame++)
        {
            UiTestFrame.Begin(Size, Size, 1);
            Assert.True(Ui.BeginWindow("Test"u8, FittedWindowOptions));
            Ui.BeginForm();
            Ui.Field("Steps"u8, "A value that is much wider than the smallest control"u8);
            Ui.EndForm();
            Ui.EndWindow();
        }

        Assert.Equal(FittedWidth - 120 + valueWidth, Ui.State.Windows[FirstWindowIndex].Size.X);
    }

    [Fact]
    public void WhenAFieldIsDrawn_ThenItsLabelIsMutedAndItsValueIsAValueInTheControlColumn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowField("Steps"u8, "1204"u8);
        ShowField("Steps"u8, "1204"u8);
        var field = DrawAndRead();

        ShowWhatAFieldDraws();
        ShowWhatAFieldDraws();
        var expected = DrawAndRead();

        Assert.True(FindBrightestRed(field, ContentLeft, ContentLeft + LabelWidth) > PanelRed);
        Assert.True(FindBrightestRed(field, ControlLeft, ContentRight) > PanelRed);
        Assert.Equal(expected, field);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAFieldsValueIsFormatted_ThenItIsDrawnAsTheSameTextIs()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowField("Steps"u8, "1204 s"u8);
        ShowField("Steps"u8, "1204 s"u8);
        var expected = DrawAndRead();

        ShowFormattedField();
        ShowFormattedField();
        var formatted = DrawAndRead();

        Assert.Equal(expected, formatted);
    }

    [Fact]
    public void WhenAFieldsLabelHasTwoHashes_ThenWhatFollowsThemIsNotShown()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowField("Steps"u8, "1204"u8);
        ShowField("Steps"u8, "1204"u8);
        var expected = DrawAndRead();

        ShowField("Steps##clock"u8, "1204"u8);
        ShowField("Steps##clock"u8, "1204"u8);

        Assert.Equal(expected, DrawAndRead());
    }

    [Fact]
    public void GivenALabelWiderThanItsColumn_WhenItIsDrawn_ThenItIsCutOffAtTheColumnsEnd()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowField("A label that is much wider than its column"u8, ""u8);
        ShowField("A label that is much wider than its column"u8, ""u8);

        var pixels = DrawAndRead();

        Assert.True(FindBrightestRed(pixels, ContentLeft + LabelWidth - 8, ContentLeft + LabelWidth) > PanelRed);
        Assert.Equal(PanelRed, FindBrightestRed(pixels, ContentLeft + LabelWidth, ContentRight));
    }

    [Fact]
    public void GivenALabelWiderThanItsColumn_WhenItIsDrawn_ThenItEndsWithAnEllipsisAfterTheLettersThatFit()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var label = "Größe über alles hinaus"u8;
        var ellipsisWidth = Ui.MeasureText("…"u8).X;
        var startLength = 0;
        for (var length = 1; length < label.Length; length++)
        {
            var isWhole = (label[length] & 0xC0) != 0x80;
            if (isWhole && Ui.MeasureText(label[..length]).X + ellipsisWidth <= LabelWidth)
            {
                startLength = length;
            }
        }

        ShowField(label, ""u8);
        ShowField(label, ""u8);
        var field = DrawAndRead();

        ShowWhatACutLabelDraws(label[..startLength]);
        var expected = DrawAndRead();

        Assert.InRange(startLength, 6, label.Length - 6);
        Assert.True(FindBrightestRed(field, ContentLeft, ContentLeft + LabelWidth) > PanelRed);
        Assert.Equal(expected, field);
    }

    [Fact]
    public void GivenALetterOnePixelTooWideForItsColumn_WhenTheLabelIsDrawn_ThenTheLetterIsLeftOut()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var label = "Game time"u8;
        var start = label[..3];
        var startWithTheNextLetter = label[..4];
        var widthWithTheNextLetter = Ui.MeasureText(startWithTheNextLetter).X + Ui.MeasureText("…"u8).X;
        var options = new UiFormOptions { LabelWidth = widthWithTheNextLetter - 1 };
        ShowFieldWithOptions(label, options);
        ShowFieldWithOptions(label, options);
        var field = DrawAndRead();

        ShowWhatACutLabelDraws(start);
        var expected = DrawAndRead();

        Assert.True(Ui.MeasureText(startWithTheNextLetter).X - Ui.MeasureText(start).X >= 2);
        Assert.Equal(expected, field);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(0.5f, false)]
    public void GivenALabelAboutAsWideAsItsColumn_WhenItIsDrawn_ThenItIsWholeOnlyIfItFits(float narrowerBy, bool isWhole)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new UiFormOptions { LabelWidth = Ui.MeasureText("Game time"u8).X - narrowerBy };
        ShowFieldWithOptions("Game time"u8, options);
        ShowFieldWithOptions("Game time"u8, options);
        var field = DrawAndRead();

        ShowWhatAWholeLabelDraws("Game time"u8);
        var whole = DrawAndRead();

        Assert.Equal(isWhole, whole.AsSpan().SequenceEqual(field));
    }

    [Fact]
    public void GivenAFocusedDropdownInAForm_WhenItIsDrawn_ThenItsOutlineIsAroundItsButton()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowDropdownInAForm(WideWindowOptions, default);
        Assert.True(Down(Key.Tab));
        _ = ShowDropdownInAForm(WideWindowOptions, default);
        Assert.True(Down(Key.Tab));
        _ = ShowDropdownInAForm(WideWindowOptions, default);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheButtonsOutline, UiColors.Accent));
        Assert.True(IsColor(pixels, RightOfTheButtonsOutline, UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAForm_WhenAnotherBeginsInsideOfIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();

        Ui.BeginForm();

        _ = Assert.Single(LogMessages.Messages);
        Ui.EndForm();
        Ui.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoWindow_WhenAFormIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.EndForm();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowWithoutAForm_WhenAFormIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));

        Ui.EndForm();

        _ = Assert.Single(LogMessages.Messages);
        Ui.EndWindow();
    }

    [Fact]
    public void GivenNoWindow_WhenAFormBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.BeginForm();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoWindow_WhenAFieldIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.Field("Steps"u8, "1204"u8);

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowWithoutAForm_WhenAFieldIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));

        Ui.Field("Steps"u8, "1204"u8);

        _ = Assert.Single(LogMessages.Messages);
        Ui.EndWindow();
    }

    [Fact]
    public void GivenAForm_WhenItsWindowEndsBeforeIt_ThenItIsAProblemAndTheNextWindowIsNotInAForm()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();

        Ui.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.True(Ui.BeginWindow("Next"u8, WideWindowOptions));
        Ui.Field("Steps"u8, "1204"u8);
        Assert.Equal(2, LogMessages.Messages.Count);
        Ui.EndWindow();
    }

    [Fact]
    public void GivenAnOpenListInAForm_WhenAFormBeginsAndEndsInsideOfIt_ThenBothAreProblems()
    {
        InitializeOrSkip();
        _ = ShowDropdownInAForm(WideWindowOptions, default);
        _ = ShowDropdownInAForm(WideWindowOptions, default);
        Click(new Vector2(ControlLeft, FirstRowMiddle));
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        Assert.True(Ui.BeginDropdown("Count"u8, "One"u8));

        Ui.BeginForm();
        _ = Assert.Single(LogMessages.Messages);
        Ui.EndForm();

        Assert.Equal(2, LogMessages.Messages.Count);
        Ui.EndDropdown();
        Ui.EndForm();
        Ui.EndWindow();
        Assert.Equal(2, LogMessages.Messages.Count);
    }

    [Fact]
    public void GivenAnOpenListOutsideOfAForm_WhenAFormBeginsInsideOfIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        _ = ShowDropdownAfterAForm();
        _ = ShowDropdownAfterAForm();
        Click(new Vector2(ContentLeft, FirstRowMiddle));
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Assert.True(Ui.BeginDropdown("Count"u8, "One"u8));

        Ui.BeginForm();

        _ = Assert.Single(LogMessages.Messages);
        Ui.EndDropdown();
        Ui.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenADropdownThatFillsItsRowInAForm_WhenSameLineIsAfterIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        _ = ShowDropdown();

        Ui.SameLine();

        _ = Assert.Single(LogMessages.Messages);
        Ui.EndForm();
        Ui.EndWindow();
    }

    [Fact]
    public void GivenASliderThatFillsItsRowInAForm_WhenSameLineIsAfterIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        _ = Ui.Slider(
            "Value"u8,
            ref _value,
            0,
            1);

        Ui.SameLine();

        _ = Assert.Single(LogMessages.Messages);
        Ui.EndForm();
        Ui.EndWindow();
    }

    [Fact]
    public void WhenSameLineIsAfterAFieldOrCheckboxInAFormOrADropdownOutsideOfOne_ThenItIsNotAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        Ui.Field("Steps"u8, "1204"u8);
        Ui.SameLine();
        _ = Ui.Checkbox("A"u8, ref _isOn);
        Ui.SameLine();
        _ = Ui.Button("Go"u8);
        _ = ShowDropdown();
        _ = Ui.Button("Stop"u8);
        Ui.SameLine();
        _ = Ui.Button("Start"u8);
        Ui.EndForm();
        _ = ShowDropdown();
        Ui.SameLine();
        _ = Ui.Button("More"u8);
        Ui.EndWindow();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowThatEndedWithAFullRow_WhenTheNextStartsWithSameLine_ThenItIsNotAProblem()
    {
        InitializeOrSkip();
        _ = ShowDropdownInAForm(WideWindowOptions, default);
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        _ = ShowDropdown();
        Ui.EndForm();
        Ui.EndWindow();
        Assert.True(Ui.BeginWindow("Next"u8, FittedWindowOptions));

        Ui.SameLine();

        _ = Ui.Button("Go"u8);
        Ui.EndWindow();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFormWithWidgets_WhenItIsShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        ShowEverythingInAForm();
        ShowEverythingInAForm();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            ShowEverythingInAForm();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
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

    private static void Press(Vector2 position)
    {
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        var press = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(move);
        _ = Ui.HandleEvent(press);
    }

    private static void Click(Vector2 position)
    {
        var release = new InputEvent
        {
            Type = InputEventType.MouseButtonUp,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        Press(position);
        _ = Ui.HandleEvent(release);
    }

    private static void ShowField(ReadOnlySpan<byte> label, ReadOnlySpan<byte> value)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        Ui.Field(label, value);
        Ui.EndForm();
        Ui.EndWindow();
    }

    private static void ShowFieldWithOptions(ReadOnlySpan<byte> label, in UiFormOptions options)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm(options);
        Ui.Field(label, ""u8);
        Ui.EndForm();
        Ui.EndWindow();
    }

    private static void ShowWhatACutLabelDraws(ReadOnlySpan<byte> start)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        var position = new Vector2(ContentLeft, FirstRowTop + RowTextTop);
        Ui.AddText(position, start, UiColors.TextMuted);
        Ui.AddText(position + new Vector2(Ui.MeasureText(start).X, 0), "…"u8, UiColors.TextMuted);
        Ui.EndWindow();
    }

    private static void ShowWhatAWholeLabelDraws(ReadOnlySpan<byte> label)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.AddText(new Vector2(ContentLeft, FirstRowTop + RowTextTop), label, UiColors.TextMuted);
        Ui.EndWindow();
    }

    private static void ShowFormattedField()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        Ui.Field("Steps"u8, "{0} s"u8, 1204);
        Ui.EndForm();
        Ui.EndWindow();
    }

    private static void ShowWhatAFieldDraws()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.AddText(new Vector2(ContentLeft, FirstRowTop + RowTextTop), "Steps"u8, UiColors.TextMuted);
        Ui.AddText(
            new Vector2(ControlLeft, FirstRowTop + RowTextTop),
            "1204"u8,
            UiTextStyle.Value,
            UiColors.Text);
        Ui.EndWindow();
    }

    private static uint FindBrightestRed(
        uint[] pixels,
        float left,
        float right)
    {
        var brightest = 0u;
        var top = (int)(FirstRowTop + InsideOfARowsBorder);
        var bottom = (int)(FirstRowTop + UiSizes.RowHeight - InsideOfARowsBorder);
        for (var y = top; y < bottom; y++)
        {
            for (var x = (int)left; x < (int)right; x++)
            {
                brightest = Math.Max(brightest, pixels[(y * Size) + x] & 0xFF);
            }
        }

        return brightest;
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

    private bool ShowDropdown()
    {
        if (!Ui.BeginDropdown("Count"u8, "One"u8))
        {
            return false;
        }

        _isOn |= Ui.DropdownOption("One"u8, true);
        _ = Ui.DropdownOption("Two"u8, false);
        Ui.EndDropdown();
        return true;
    }

    private bool ShowDropdownInAForm(in UiWindowOptions windowOptions, in UiFormOptions formOptions)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, windowOptions));
        Ui.BeginForm(formOptions);
        var isOpen = ShowDropdown();
        Ui.EndForm();
        Ui.EndWindow();
        return isOpen;
    }

    private void ShowDropdownWithALongValue()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        if (Ui.BeginDropdown("Count"u8, "A value that is much wider than its button"u8))
        {
            Ui.EndDropdown();
        }

        Ui.EndForm();
        Ui.EndWindow();
    }

    private bool ShowDropdownInAnIndentedForm()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.Indent();
        Ui.BeginForm();
        var isOpen = ShowDropdown();
        Ui.EndForm();
        Ui.Unindent();
        Ui.EndWindow();
        return isOpen;
    }

    private bool ShowDropdownAfterAForm()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        Ui.EndForm();
        var isOpen = ShowDropdown();
        Ui.EndWindow();
        return isOpen;
    }

    private void ShowSliderInAForm(in UiWindowOptions windowOptions)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, windowOptions));
        Ui.BeginForm();
        _ = Ui.Slider(
            "Value"u8,
            ref _value,
            0,
            1);
        Ui.EndForm();
        Ui.EndWindow();
    }

    private void ShowTwoCheckboxesInAForm()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm();
        _ = Ui.Checkbox("A"u8, ref _isOn);
        Ui.SameLine();
        _ = Ui.Checkbox("B"u8, ref _isOtherOn);
        Ui.EndForm();
        Ui.EndWindow();
    }

    private void ShowEverythingInAForm()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WideWindowOptions));
        Ui.BeginForm(WiderLabels);
        Ui.Field("Steps"u8, "{0}"u8, 1204);
        _ = Ui.Checkbox("A"u8, ref _isOn);
        _ = Ui.Slider(
            "Value"u8,
            ref _value,
            0,
            1);
        _ = ShowDropdown();
        Ui.EndForm();
        Ui.EndWindow();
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
