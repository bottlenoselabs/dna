// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiTooltipCallTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const float ContentLeft = 22;
    private const float FirstRowMiddle = 62;
    private const float Gap = 6;
    private const float Top = 74 + Gap;
    private const float Middle = Top + 13;
    private const float TopUnderText = 66 + Gap;
    private const float TopUnderTheSecondText = 86 + Gap;
    private const float SecondRowMiddle = 90;
    private const float TopUnderTheSecondRow = 102 + Gap;
    private const float TopUnderTheFirstOption = 105 + Gap;
    private const float TopUnderTextInTheSecondRow = 94 + Gap;
    private const float TextLeft = 9;
    private const float ScreenMargin = 4;
    private const float CheckboxSize = 14;
    private const float Spacing = 8;
    private const float SliderMiddle = ContentLeft + 84;
    private const float DropdownMiddle = ContentLeft + 60;
    private const float FormControlLeft = ContentLeft + 72 + UiSizes.LabelGap;
    private const float FormControlMiddle = (FormControlLeft + 234) / 2;
    private const float InTheLabelsTooltip = 20;
    private const double Rest = 0.5;
    private const double AlmostRest = 0.49;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly EditorUiWindowOptions OtherWindowOptions = new()
    {
        Position = new Vector2(10, 214),
        Size = new Vector2(236, 40)
    };

    private static readonly Vector2 Outside = new(250, 250);
    private static readonly Vector2 OnTheCheckbox = new(29, FirstRowMiddle);
    private static readonly Vector2 OnTheSecondCheckbox = new(29, SecondRowMiddle);
    private static readonly Vector2 OnTheSlidersRail = new(60, FirstRowMiddle);
    private static readonly Vector2 OnTheSlidersLabel = new(210, FirstRowMiddle);
    private static readonly Vector2 OnTheText = new(30, 58);
    private static readonly Vector2 OnTheSecondText = new(30, 78);
    private static readonly Vector2 OnTheTextInTheSecondRow = new(30, 86);
    private static readonly Vector2 OnTheFieldsValue = new(FormControlLeft + 4, FirstRowMiddle);
    private static readonly Vector2 OnTheFormsLabel = new(58, FirstRowMiddle);
    private static readonly Vector2 OnTheFormsControl = new(150, FirstRowMiddle);
    private static readonly Vector2 OnTheDropdown = new(60, FirstRowMiddle);
    private static readonly Vector2 OnTheFirstOption = new(100, 93);
    private static readonly Vector2 OnTheButton = new(27, FirstRowMiddle);
    private static readonly TimeSpan OneFrame = EditorUiTestFrame.Time;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;
    private bool _isOn;
    private bool _isSecondOn;
    private float _volume;

    public EditorUiTooltipCallTests()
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

    [Theory]
    [InlineData(AlmostRest, false)]
    [InlineData(Rest, true)]
    public void GivenATooltipAfterACheckbox_WhenTheMouseRestsOnTheCheckbox_ThenItShowsAfterHalfASecond(double seconds, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOn(OnTheCheckbox, ShowCheckbox, seconds);

        Assert.Equal(isShown, IsTooltipAt(DrawAndRead(), GetCheckboxMiddle("Clouds"u8), Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATooltipAfterACheckbox_WhenItIsDrawn_ThenItIsUnderTheMiddleOfTheBoxAndItsLabel()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var width = GetTooltipWidth("Show clouds"u8);
        var left = MathF.Floor(GetCheckboxMiddle("Clouds"u8) - (width / 2));
        var right = left + width - 1;
        RestOn(OnTheCheckbox, ShowCheckbox, Rest);

        var pixels = DrawAndRead();

        Assert.True(left > ScreenMargin);
        Assert.False(IsColor(pixels, new Vector2(left - 1, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(left, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(left + 1, Middle), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(right - 1, Middle), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(right, Middle), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(right + 1, Middle), UiColors.BorderStrong));
    }

    [Fact]
    public void GivenATooltipAfterACheckbox_WhenTheCheckboxGetsKeyboardFocus_ThenItShowsAtOnce()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowCheckbox(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowCheckbox(OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), GetCheckboxMiddle("Clouds"u8), Top));

        Assert.True(Down(Key.Tab));
        ShowCheckbox(OneFrame);

        Assert.True(IsTooltipAt(DrawAndRead(), GetCheckboxMiddle("Clouds"u8), Top));
    }

    [Fact]
    public void GivenATooltipAfterACheckbox_WhenTheCheckboxIsPressed_ThenItIsHiddenUntilTheMouseLeaves()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var middle = GetCheckboxMiddle("Clouds"u8);
        RestOn(OnTheCheckbox, ShowCheckbox, Rest);
        Assert.True(IsTooltipAt(DrawAndRead(), middle, Top));

        Press(OnTheCheckbox);
        ShowCheckbox(OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), middle, Top));
        Release(OnTheCheckbox);
        ShowCheckbox(OneFrame);
        ShowCheckbox(TimeSpan.FromSeconds(Rest));
        Assert.False(IsTooltipAt(DrawAndRead(), middle, Top));

        Move(Outside);
        ShowCheckbox(OneFrame);
        Move(OnTheCheckbox);
        ShowCheckbox(OneFrame);
        ShowCheckbox(TimeSpan.FromSeconds(Rest));
        Assert.True(IsTooltipAt(DrawAndRead(), middle, Top));
    }

    [Fact]
    public void GivenTwoCheckboxesWithTheSameTooltip_WhenTheMouseMovesToTheNext_ThenTheTooltipWaitsAgain()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var first = GetCheckboxMiddle("Clouds"u8);
        var second = GetCheckboxMiddle("Wind"u8);
        RestOn(OnTheCheckbox, ShowTwoCheckboxes, Rest);
        Assert.True(IsTooltipAt(DrawAndRead(), first, Top));

        Move(OnTheSecondCheckbox);
        ShowTwoCheckboxes(OneFrame);
        var moved = DrawAndRead();
        Assert.False(IsTooltipAt(moved, first, Top));
        Assert.False(IsTooltipAt(moved, second, TopUnderTheSecondRow));

        ShowTwoCheckboxes(TimeSpan.FromSeconds(Rest));
        Assert.True(IsTooltipAt(DrawAndRead(), second, TopUnderTheSecondRow));
    }

    [Fact]
    public void GivenTwoTextsWithDifferentTooltips_WhenTheMouseMovesToTheNext_ThenTheTooltipWaitsAgain()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var first = ContentLeft + (Ui.MeasureText("12 meters a second"u8).X / 2);
        var second = ContentLeft + (Ui.MeasureText("From the west"u8).X / 2);
        RestOn(OnTheText, ShowTwoTexts, Rest);
        Assert.True(IsTooltipAt(DrawAndRead(), first, TopUnderText));

        Move(OnTheSecondText);
        ShowTwoTexts(OneFrame);
        var moved = DrawAndRead();
        Assert.False(IsTooltipAt(moved, first, TopUnderText));
        Assert.False(IsTooltipAt(moved, second, TopUnderTheSecondText));

        ShowTwoTexts(TimeSpan.FromSeconds(Rest));
        Assert.True(IsTooltipAt(DrawAndRead(), second, TopUnderTheSecondText));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void GivenATooltipAfterASlider_WhenTheMouseRestsOnTheSlider_ThenItShowsOnTheRailAndNotOnTheLabel(bool isOnTheRail, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOn(isOnTheRail ? OnTheSlidersRail : OnTheSlidersLabel, ShowSlider, Rest);

        Assert.Equal(isShown, IsTooltipAt(DrawAndRead(), SliderMiddle, Top));
    }

    [Theory]
    [InlineData(AlmostRest, false)]
    [InlineData(Rest, true)]
    public void GivenATooltipAfterText_WhenTheMouseRestsOnTheText_ThenItShowsAfterHalfASecond(double seconds, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOn(OnTheText, ShowText, seconds);

        var middle = ContentLeft + (Ui.MeasureText("12 meters a second"u8).X / 2);
        Assert.Equal(isShown, IsTooltipAt(DrawAndRead(), middle, TopUnderText));
    }

    [Fact]
    public void GivenATooltipAfterAButtonWithACaption_WhenTheMouseRestsOnTheButton_ThenItShows()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOn(OnTheButton, ShowButtonWithACaption, Rest);

        var middle = ContentLeft + ((Ui.MeasureText("Go"u8).X + (Spacing * 2)) / 2);
        Assert.True(IsTooltipAt(DrawAndRead(), middle, Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void GivenATooltipAfterAField_WhenTheMouseRestsOnTheField_ThenItShowsOnTheValueAndNotOnTheLabel(bool isOnTheValue, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOn(isOnTheValue ? OnTheFieldsValue : OnTheFormsLabel, ShowField, Rest);

        var pixels = DrawAndRead();

        var middle = FormControlLeft + (Ui.MeasureText("1204"u8, UiTextStyle.Value).X / 2);
        var left = MathF.Floor(middle - (GetTooltipWidth("Steps since the start"u8) / 2));
        Assert.Equal(isShown, IsTooltipAt(pixels, middle, Top));
        Assert.Equal(isShown, IsColor(pixels, new Vector2(left, Middle), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(left - 1, Middle), UiColors.BorderStrong));
    }

    [Fact]
    public void GivenAFormsLabelThatDoesNotFit_WhenTheMouseRestsOnItAndOnItsControl_ThenEachHasItsOwnTooltip()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Assert.True(ScreenMargin + GetTooltipWidth("A label that doesn't fit"u8) < FormControlMiddle);
        Assert.True(FormControlMiddle - (GetTooltipWidth("Sound volume"u8) / 2) > InTheLabelsTooltip);

        RestOn(OnTheFormsLabel, ShowSliderInAForm, Rest);
        var onTheLabel = DrawAndRead();

        Move(Outside);
        ShowSliderInAForm(OneFrame);
        Move(OnTheFormsControl);
        ShowSliderInAForm(OneFrame);
        ShowSliderInAForm(TimeSpan.FromSeconds(Rest));
        var onTheControl = DrawAndRead();

        Assert.True(IsTooltipAt(onTheLabel, InTheLabelsTooltip, Top));
        Assert.False(IsTooltipAt(onTheLabel, FormControlMiddle, Top));
        Assert.False(IsTooltipAt(onTheControl, InTheLabelsTooltip, Top));
        Assert.True(IsTooltipAt(onTheControl, FormControlMiddle, Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACheckboxAfterAnIconOnlyButton_WhenTheMouseRestsOnTheCheckbox_ThenItsOwnTooltipShows()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var checkboxLeft = ContentLeft + UiSizes.RowHeight + Spacing;
        var middle = checkboxLeft + ((CheckboxSize + Spacing + Ui.MeasureText("Clouds"u8).X) / 2);

        RestOn(new Vector2(checkboxLeft + 7, FirstRowMiddle), ShowCheckboxAfterAnIconOnlyButton, Rest);

        Assert.True(IsTooltipAt(DrawAndRead(), middle, Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATooltipAfterText_WhenTheWidgetBeforeTheTextGetsFocus_ThenItDoesNotShow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var middle = ContentLeft + (Ui.MeasureText("12 meters a second"u8).X / 2);
        ShowCheckboxBeforeText(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowCheckboxBeforeText(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowCheckboxBeforeText(OneFrame);
        ShowCheckboxBeforeText(OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), middle, TopUnderTextInTheSecondRow));

        Move(OnTheTextInTheSecondRow);
        ShowCheckboxBeforeText(OneFrame);
        ShowCheckboxBeforeText(TimeSpan.FromSeconds(Rest));
        Assert.True(IsTooltipAt(DrawAndRead(), middle, TopUnderTextInTheSecondRow));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void GivenSameLineBeforeATooltip_WhenTheMouseRestsOnAWidget_ThenTheTooltipIsStillForTheOneBefore(bool isOnTheCheckbox, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var checkboxRight = ContentLeft + CheckboxSize + Spacing + Ui.MeasureText("Clouds"u8).X;
        var onTheButtonAfterIt = new Vector2(checkboxRight + Spacing + 6, FirstRowMiddle);

        RestOn(isOnTheCheckbox ? OnTheCheckbox : onTheButtonAfterIt, ShowCheckboxBeforeAButton, Rest);

        Assert.Equal(isShown, IsTooltipAt(DrawAndRead(), GetCheckboxMiddle("Clouds"u8), Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATooltipAfterADropdown_WhenTheMouseRestsOnItsButton_ThenItShows()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOn(OnTheDropdown, ShowDropdown, Rest);

        Assert.True(IsTooltipAt(DrawAndRead(), DropdownMiddle, Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedDropdownWithATooltip_WhenItsListOpensAndCloses_ThenTheTooltipIsHiddenWhileOpen()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowDropdown(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowDropdown(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowDropdown(OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), DropdownMiddle, Top));

        Assert.True(Down(Key.DownArrow));
        ShowDropdown(OneFrame);
        ShowDropdown(OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), DropdownMiddle, Top));

        Assert.True(Down(Key.Escape));
        ShowDropdown(OneFrame);
        ShowDropdown(OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), DropdownMiddle, Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(AlmostRest, false)]
    [InlineData(Rest, true)]
    public void GivenATooltipAfterAnOption_WhenTheMouseRestsOnThatOption_ThenItShowsAfterHalfASecond(double seconds, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowDropdown(OneFrame);
        ShowDropdown(OneFrame);
        Move(OnTheDropdown);
        Press(OnTheDropdown);
        ShowDropdown(OneFrame);
        Release(OnTheDropdown);
        ShowDropdown(OneFrame);
        ShowDropdown(OneFrame);

        Move(OnTheFirstOption);
        ShowDropdown(OneFrame);
        ShowDropdown(TimeSpan.FromSeconds(seconds));

        Assert.Equal(isShown, IsTooltipAt(DrawAndRead(), DropdownMiddle, TopUnderTheFirstOption));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATooltipWithNoText_WhenTheMouseRestsOnItsWidget_ThenNothingShows()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOn(OnTheCheckbox, ShowCheckboxWithNoText, Rest);

        var pixels = DrawAndRead();

        Assert.False(IsColor(pixels, new Vector2(GetCheckboxMiddle("Clouds"u8), Top), UiColors.BorderStrong));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowWithoutWidgets_WhenATooltipIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame(OneFrame);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.Tooltip("Show clouds"u8);

        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowThatEnded_WhenATooltipIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame(OneFrame);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.EndWindow();
        Assert.Empty(LogMessages.Messages);

        EditorUi.Tooltip("Show clouds"u8);

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWidgetInTheWindowBefore_WhenATooltipIsAddedAtTheStartOfAWindow_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame(OneFrame);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.EndWindow();
        Assert.True(EditorUi.BeginWindow("Other"u8, OtherWindowOptions));

        EditorUi.Tooltip("Show clouds"u8);

        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnIconOnlyButtonThatShowsItsName_WhenATooltipIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame(OneFrame);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);

        EditorUi.Tooltip("Step"u8);

        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWidgetWithATooltip_WhenASecondIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame(OneFrame);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.Tooltip("Show clouds"u8);
        Assert.Empty(LogMessages.Messages);

        EditorUi.Tooltip("Hide clouds"u8);

        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenWidgetsWithTooltips_WhenTheyAreShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        RestOn(OnTheCheckbox, ShowTwoCheckboxes, Rest);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            ShowTwoCheckboxes(OneFrame);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static float GetTooltipWidth(ReadOnlySpan<byte> text)
    {
        return Ui.MeasureText(text).X + (TextLeft * 2);
    }

    private static float GetCheckboxMiddle(ReadOnlySpan<byte> label)
    {
        return ContentLeft + ((CheckboxSize + Spacing + Ui.MeasureText(label).X) / 2);
    }

    private static void RestOn(
        Vector2 position,
        Action<TimeSpan> show,
        double seconds)
    {
        show(OneFrame);
        show(OneFrame);
        Move(position);
        show(OneFrame);
        show(TimeSpan.FromSeconds(seconds));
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

    private static void Move(Vector2 position)
    {
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        _ = Ui.HandleEvent(move);
    }

    private static void Press(Vector2 position)
    {
        var press = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(press);
    }

    private static void Release(Vector2 position)
    {
        var release = new InputEvent
        {
            Type = InputEventType.MouseButtonUp,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(release);
    }

    private static void BeginFrame(TimeSpan elapsedTime)
    {
        Ui.BeginFrame(
            Size,
            Size,
            1,
            elapsedTime);
        EditorUi.BeginFrame();
    }

    private static void ShowText(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.Text("12 meters a second"u8);
        EditorUi.Tooltip("The wind's speed"u8);
        EditorUi.EndWindow();
    }

    private static void ShowTwoTexts(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.Text("12 meters a second"u8);
        EditorUi.Tooltip("The wind's speed"u8);
        EditorUi.Text("From the west"u8);
        EditorUi.Tooltip("Where the wind comes from"u8);
        EditorUi.EndWindow();
    }

    private static void ShowButtonWithACaption(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Go"u8);
        EditorUi.Tooltip("Start the build"u8);
        EditorUi.EndWindow();
    }

    private static void ShowField(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginForm();
        EditorUi.Field("Steps"u8, "1204"u8);
        EditorUi.Tooltip("Steps since the start"u8);
        EditorUi.EndForm();
        EditorUi.EndWindow();
    }

    private static void ShowDropdown(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        if (EditorUi.BeginDropdown("Speed"u8, "1×"u8))
        {
            _ = EditorUi.DropdownOption("1×"u8, true);
            EditorUi.Tooltip("Real time"u8);
            _ = EditorUi.DropdownOption("2×"u8, false);
            EditorUi.EndDropdown();
        }

        EditorUi.Tooltip("Game speed"u8);
        EditorUi.EndWindow();
    }

    private static bool IsTooltipAt(
        uint[] pixels,
        float x,
        float top)
    {
        return IsColor(pixels, new Vector2(x, top), UiColors.BorderStrong) && IsColor(pixels, new Vector2(x, top + 1), UiColors.BackgroundViewport);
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

    private void ShowCheckbox(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.Tooltip("Show clouds"u8);
        EditorUi.EndWindow();
    }

    private void ShowCheckboxWithNoText(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.Tooltip(default);
        EditorUi.EndWindow();
    }

    private void ShowTwoCheckboxes(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.Tooltip("Shown on the planet"u8);
        _ = EditorUi.Checkbox("Wind"u8, ref _isSecondOn);
        EditorUi.Tooltip("Shown on the planet"u8);
        EditorUi.EndWindow();
    }

    private void ShowCheckboxAfterAnIconOnlyButton(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.SameLine();
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.Tooltip("Show clouds"u8);
        EditorUi.EndWindow();
    }

    private void ShowCheckboxBeforeText(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.Text("12 meters a second"u8);
        EditorUi.Tooltip("The wind's speed"u8);
        EditorUi.EndWindow();
    }

    private void ShowCheckboxBeforeAButton(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.SameLine();
        EditorUi.Tooltip("Show clouds"u8);
        _ = EditorUi.Button("Go"u8);
        EditorUi.EndWindow();
    }

    private void ShowSlider(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Slider(
            "Volume"u8,
            ref _volume,
            0,
            1);
        EditorUi.Tooltip("Sound volume"u8);
        EditorUi.EndWindow();
    }

    private void ShowSliderInAForm(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginForm();
        _ = EditorUi.Slider(
            "A label that doesn't fit"u8,
            ref _volume,
            0,
            1);
        EditorUi.Tooltip("Sound volume"u8);
        EditorUi.EndForm();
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
