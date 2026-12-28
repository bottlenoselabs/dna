// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiTooltipTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const float ButtonMiddle = 124;
    private const float SecondButtonMiddle = ButtonMiddle + 32;
    private const float ButtonBottom = 74;
    private const float Gap = 6;
    private const float Top = ButtonBottom + Gap;
    private const float Height = 26;
    private const float Bottom = Top + Height - 1;
    private const float Middle = Top + (Height / 2);
    private const int CornerRadius = 4;
    private const float TextLeft = 9;
    private const float TextTop = 7;
    private const uint PanelRed = 0x1E;
    private const float ScreenMargin = 4;
    private const float LabelColumnMiddle = 58;
    private const double Rest = 0.5;
    private const double AlmostRest = 0.49;

    private static readonly EditorUiWindowOptions WindowOptions = new() { Position = new Vector2(100, 10) };
    private static readonly EditorUiWindowOptions LeftWindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly EditorUiWindowOptions RightWindowOptions = new() { Position = new Vector2(190, 10) };
    private static readonly EditorUiWindowOptions OverWindowOptions = new()
    {
        Position = new Vector2(60, 78),
        Size = new Vector2(150, 60)
    };

    private static readonly EditorUiWindowOptions FormWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly Vector2 Outside = new(250, 250);
    private static readonly Vector2 OnTheButton = new(ButtonMiddle, 62);
    private static readonly Vector2 OnTheSecondButton = new(SecondButtonMiddle, 62);
    private static readonly Vector2 OnTheLabel = new(LabelColumnMiddle, 62);
    private static readonly Vector2 OnTheFieldsValue = new(150, 62);
    private static readonly Vector2 InTheShadowUnderTheLabelsTooltip = new(LabelColumnMiddle, Bottom + 4);
    private static readonly UiRectangle WhereTheSecondLineOfTextIsUnderTheWindow = new()
    {
        Position = new Vector2(112, 110),
        Size = new Vector2(30, 16)
    };
    private static readonly TimeSpan OneFrame = EditorUiTestFrame.Time;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public EditorUiTooltipTests()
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
    public void GivenAnIconOnlyButton_WhenTheMouseRestsOnIt_ThenItsTooltipShowsAfterHalfASecond(double seconds, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButton(WindowOptions, OneFrame);
        ShowButton(WindowOptions, OneFrame);
        Move(OnTheButton);
        ShowButton(WindowOptions, OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));

        ShowButton(WindowOptions, TimeSpan.FromSeconds(seconds));

        Assert.Equal(isShown, IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenADisabledIconOnlyButton_WhenTheMouseRestsOnIt_ThenItsTooltipStillShows()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowDisabledButton(OneFrame);
        ShowDisabledButton(OneFrame);
        Move(OnTheButton);
        ShowDisabledButton(OneFrame);

        ShowDisabledButton(TimeSpan.FromSeconds(Rest));

        Assert.True(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Fact]
    public void GivenATooltip_WhenTheMouseLeavesAndComesBack_ThenItGoesAwayAndWaitsAgain()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        RestOnTheButton();
        Assert.True(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));

        Move(Outside);
        ShowButton(WindowOptions, OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));

        Move(OnTheButton);
        ShowButton(WindowOptions, OneFrame);
        ShowButton(WindowOptions, TimeSpan.FromSeconds(AlmostRest));
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
        ShowButton(WindowOptions, OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Fact]
    public void GivenTwoButtons_WhenTheMouseMovesToTheNext_ThenTheTooltipWaitsAgain()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(OneFrame);
        Move(OnTheButton);
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(TimeSpan.FromSeconds(AlmostRest));

        Move(OnTheSecondButton);
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(TimeSpan.FromSeconds(AlmostRest));
        Assert.False(IsTooltipAt(DrawAndRead(), SecondButtonMiddle, Top));

        ShowTwoButtons(OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), SecondButtonMiddle, Top));
    }

    [Fact]
    public void GivenATooltip_WhenItsButtonIsPressed_ThenItIsHiddenUntilTheMouseLeaves()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        RestOnTheButton();

        Press(OnTheButton);
        ShowButton(WindowOptions, OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
        Release(OnTheButton);
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));

        Move(Outside);
        ShowButton(WindowOptions, OneFrame);
        Move(OnTheButton);
        ShowButton(WindowOptions, OneFrame);
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
        Assert.True(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Fact]
    public void GivenATooltipThatDoesNotShowYet_WhenItsButtonIsClicked_ThenItStaysAway()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButton(WindowOptions, OneFrame);
        ShowButton(WindowOptions, OneFrame);
        Move(OnTheButton);
        ShowButton(WindowOptions, OneFrame);

        Press(OnTheButton);
        Release(OnTheButton);
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));

        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Fact]
    public void GivenAButton_WhenItGetsKeyboardFocusAndEscapeIsPressed_ThenItsTooltipShowsAtOnceAndGoesAway()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButton(WindowOptions, OneFrame);
        Assert.True(Down(Key.Tab));
        ShowButton(WindowOptions, OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));

        Assert.True(Down(Key.Tab));
        ShowButton(WindowOptions, OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));

        Assert.True(Down(Key.Escape));
        ShowButton(WindowOptions, OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Fact]
    public void GivenFocusesTooltip_WhenTheMouseIsOnALaterControlWithATooltip_ThenItIsHidden()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var onlyInPauses = MathF.Floor(ButtonMiddle - (GetTooltipWidth("Pause"u8) / 2)) + CornerRadius + 1;
        Assert.True(onlyInPauses < MathF.Floor(SecondButtonMiddle - (GetTooltipWidth("Step Forward"u8) / 2)));
        ShowTwoButtons(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowTwoButtons(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowTwoButtons(OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), onlyInPauses, Top));

        Move(OnTheSecondButton);
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(OneFrame);
        Assert.False(IsColor(DrawAndRead(), new Vector2(onlyInPauses, Top), UiColors.BorderStrong));
        ShowTwoButtons(TimeSpan.FromSeconds(Rest));
        var rested = DrawAndRead();
        Assert.True(IsTooltipAt(rested, SecondButtonMiddle, Top));
        Assert.False(IsColor(rested, new Vector2(onlyInPauses, Top), UiColors.BorderStrong));

        Move(Outside);
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), onlyInPauses, Top));
    }

    [Fact]
    public void GivenFocusesTooltip_WhenTheMouseIsOnAnEarlierControlWithATooltip_ThenItIsHidden()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var stepsWidth = GetTooltipWidth("Step Forward"u8);
        var onlyInSteps = MathF.Floor(SecondButtonMiddle - (stepsWidth / 2)) + stepsWidth - CornerRadius - 2;
        Assert.True(onlyInSteps > ButtonMiddle + (GetTooltipWidth("Pause"u8) / 2));
        ShowTwoButtons(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowTwoButtons(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowTwoButtons(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowTwoButtons(OneFrame);
        Assert.True(IsTooltipAt(DrawAndRead(), onlyInSteps, Top));

        Move(OnTheButton);
        ShowTwoButtons(OneFrame);

        Assert.False(IsColor(DrawAndRead(), new Vector2(onlyInSteps, Top), UiColors.BorderStrong));
    }

    [Fact]
    public void GivenFocusesTooltip_WhenTheMouseMovesToTheControlWithFocus_ThenItStays()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowTwoButtons(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowTwoButtons(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowTwoButtons(OneFrame);

        Move(OnTheButton);
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(OneFrame);

        Assert.True(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Fact]
    public void GivenATooltip_WhenItIsDrawn_ThenItIsUnderItsControlsMiddleAndNotCutOffByItsWindow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var width = GetTooltipWidth("Step Forward"u8);
        var left = MathF.Floor(ButtonMiddle - (width / 2));
        var right = left + width - 1;
        RestOnTheButton();

        var pixels = DrawAndRead();

        Assert.True(left < WindowOptions.Position.X);
        Assert.False(IsColor(pixels, new Vector2(ButtonMiddle, Top - 1), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(ButtonMiddle, Top), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(ButtonMiddle, Top + 1), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(ButtonMiddle, Bottom - 1), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(ButtonMiddle, Bottom), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(ButtonMiddle, Bottom + 1), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(left - 1, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(left, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(left + 1, Middle), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(right - 1, Middle), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(right, Middle), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(right + 1, Middle), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(left, Top), UiColors.BorderStrong));
    }

    [Fact]
    public void GivenATooltipWithAnOddWidth_WhenItIsDrawn_ThenItStartsOnAWholePixel()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var width = GetTooltipWidth("Pause"u8);
        var left = MathF.Floor(ButtonMiddle - (width / 2));
        var right = left + width - 1;
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(OneFrame);
        Move(OnTheButton);
        ShowTwoButtons(OneFrame);
        ShowTwoButtons(TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();

        Assert.Equal(1, width % 2);
        Assert.False(IsColor(pixels, new Vector2(left - 1, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(left, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(left + 1, Middle), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(right - 1, Middle), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(right, Middle), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(right + 1, Middle), UiColors.BorderStrong));
    }

    [Fact]
    public void GivenATooltip_WhenItIsDrawn_ThenItIsARoundRectangleWithABorderAndItsNameInside()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var width = GetTooltipWidth("Step Forward"u8);
        var left = MathF.Floor(ButtonMiddle - (width / 2));
        RestOnTheButton();
        var tooltip = DrawAndRead();

        ShowWhatATooltipDraws(left, width);
        var expected = DrawAndRead();

        var betweenItsCorners = new UiRectangle
        {
            Position = new Vector2(left + CornerRadius, Top),
            Size = new Vector2(width - (CornerRadius * 2), Height)
        };
        var besideItsCorners = new UiRectangle
        {
            Position = new Vector2(left, Top + CornerRadius),
            Size = new Vector2(width, Height - (CornerRadius * 2))
        };
        Assert.True(IsTooltipAt(tooltip, ButtonMiddle, Top));
        Assert.True(IsSame(expected, tooltip, betweenItsCorners));
        Assert.True(IsSame(expected, tooltip, besideItsCorners));
    }

    [Fact]
    public void GivenATooltipOverAWindowInFront_WhenItIsDrawn_ThenWhatFollowsItsButtonIsStillUnderThatWindow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButtonUnderAWindow(OneFrame);
        ShowButtonUnderAWindow(OneFrame);
        Move(OnTheButton);
        ShowButtonUnderAWindow(OneFrame);
        ShowButtonUnderAWindow(TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();

        Assert.True(IsTooltipAt(pixels, ButtonMiddle, Top));
        Assert.True(FindBrightestRed(pixels, WhereTheSecondLineOfTextIsUnderTheWindow) <= PanelRed);
    }

    [Fact]
    public void GivenATooltipWiderThanTheScreen_WhenItIsDrawn_ThenItStartsAtTheScreensLeftEdge()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var label = "A label that is so long that its tooltip is wider than the whole screen is"u8;
        Assert.True(GetTooltipWidth(label) > Size);
        ShowField(label, OneFrame);
        ShowField(label, OneFrame);
        Move(OnTheLabel);
        ShowField(label, OneFrame);
        ShowField(label, TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();

        Assert.True(IsTooltipAt(pixels, LabelColumnMiddle, Top));
        Assert.True(IsColor(pixels, new Vector2(ScreenMargin, Middle), UiColors.BorderStrong));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATooltipAtTheScreensLeftEdge_WhenItIsDrawn_ThenItStaysOnTheScreen()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButton(LeftWindowOptions, OneFrame);
        ShowButton(LeftWindowOptions, OneFrame);
        Move(new Vector2(34, 62));
        ShowButton(LeftWindowOptions, OneFrame);
        ShowButton(LeftWindowOptions, TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();

        Assert.False(IsColor(pixels, new Vector2(ScreenMargin - 1, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(ScreenMargin, Middle), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(ScreenMargin + 1, Middle), UiColors.BackgroundViewport));
    }

    [Fact]
    public void GivenATooltipAtTheScreensRightEdge_WhenItIsDrawn_ThenItStaysOnTheScreen()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButton(RightWindowOptions, OneFrame);
        ShowButton(RightWindowOptions, OneFrame);
        Move(new Vector2(214, 62));
        ShowButton(RightWindowOptions, OneFrame);
        ShowButton(RightWindowOptions, TimeSpan.FromSeconds(Rest));
        var right = Size - ScreenMargin - 1;

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(right - 1, Middle), UiColors.BackgroundViewport));
        Assert.True(IsColor(pixels, new Vector2(right, Middle), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(right + 1, Middle), UiColors.BorderStrong));
    }

    [Theory]
    [InlineData(156, 226)]
    [InlineData(157, 165)]
    public void GivenAControlNearTheScreensBottom_WhenItsTooltipIsDrawn_ThenItIsOverItOnlyWithoutRoomUnderIt(float windowTop, float tooltipTop)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var windowOptions = new EditorUiWindowOptions { Position = new Vector2(100, windowTop) };
        ShowButton(windowOptions, OneFrame);
        ShowButton(windowOptions, OneFrame);
        Move(new Vector2(ButtonMiddle, windowTop + 52));
        ShowButton(windowOptions, OneFrame);
        ShowButton(windowOptions, TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();

        Assert.True(IsTooltipAt(pixels, ButtonMiddle, tooltipTop));
        Assert.True(IsColor(pixels, new Vector2(ButtonMiddle, tooltipTop + Height - 1), UiColors.BorderStrong));
        Assert.False(IsColor(pixels, new Vector2(ButtonMiddle, tooltipTop - 1), UiColors.BorderStrong));
    }

    [Fact]
    public void GivenAWindowInFront_WhenATooltipShowsUnderIt_ThenItIsDrawnOverThatWindow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButtonUnderAWindow(OneFrame);
        ShowButtonUnderAWindow(OneFrame);
        Move(OnTheButton);
        ShowButtonUnderAWindow(OneFrame);
        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));

        ShowButtonUnderAWindow(TimeSpan.FromSeconds(Rest));

        Assert.True(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Fact]
    public void GivenAButtonsNameWithTwoHashes_WhenItsTooltipShows_ThenWhatFollowsThemIsLeftOut()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        RestOnTheButton();
        var named = DrawAndRead();

        ShowButtonWithHashes(OneFrame);
        ShowButtonWithHashes(TimeSpan.FromSeconds(Rest));
        var withHashes = DrawAndRead();

        Assert.True(IsTooltipAt(named, ButtonMiddle, Top));
        Assert.Equal(named, withHashes);
    }

    [Fact]
    public void GivenAButtonWithACaption_WhenItHasFocusAndTheMouseRestsOnIt_ThenItHasNoTooltip()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowButtonWithACaption(OneFrame);
        Assert.True(Down(Key.Tab));
        ShowButtonWithACaption(OneFrame);
        Assert.True(Down(Key.Tab));
        Move(new Vector2(120, 62));
        ShowButtonWithACaption(OneFrame);
        ShowButtonWithACaption(TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(120, Top), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(120, Top + 1), UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAUiThatStartedAgain_WhenTheMouseMovesToAButton_ThenItsTooltipWaitsAgain()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        RestOnTheButton();
        EditorUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
        Move(Outside);
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));

        Move(OnTheButton);
        ShowButton(WindowOptions, OneFrame);

        Assert.False(IsTooltipAt(DrawAndRead(), ButtonMiddle, Top));
    }

    [Theory]
    [InlineData(AlmostRest, false)]
    [InlineData(Rest, true)]
    public void GivenAFormsLabelThatDoesNotFit_WhenTheMouseRestsOnIt_ThenATooltipShowsItWholeAfterHalfASecond(double seconds, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var right = ScreenMargin + GetTooltipWidth("A label that doesn't fit"u8) - 1;
        ShowField("A label that doesn't fit"u8, OneFrame);
        ShowField("A label that doesn't fit"u8, OneFrame);
        Move(OnTheLabel);
        ShowField("A label that doesn't fit"u8, OneFrame);

        ShowField("A label that doesn't fit"u8, TimeSpan.FromSeconds(seconds));

        var pixels = DrawAndRead();
        Assert.Equal(isShown, IsTooltipAt(pixels, LabelColumnMiddle, Top));
        Assert.Equal(isShown, IsColor(pixels, new Vector2(ScreenMargin, Middle), UiColors.BorderStrong));
        Assert.Equal(isShown, IsColor(pixels, new Vector2(right, Middle), UiColors.BorderStrong));
        Assert.Equal(isShown, !IsColor(pixels, InTheShadowUnderTheLabelsTooltip, UiColors.BackgroundPanel));
        Assert.False(IsColor(pixels, new Vector2(right + 1, Middle), UiColors.BorderStrong));
    }

    [Fact]
    public void GivenAFormsLabelThatFits_WhenTheMouseRestsOnIt_ThenItHasNoTooltip()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowField("Steps"u8, OneFrame);
        ShowField("Steps"u8, OneFrame);
        Move(OnTheLabel);
        ShowField("Steps"u8, OneFrame);

        ShowField("Steps"u8, TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();
        Assert.True(IsColor(pixels, new Vector2(LabelColumnMiddle, Top), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(LabelColumnMiddle, Top + 1), UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAFormsLabelThatDoesNotFit_WhenTheMouseRestsOnTheFieldsValue_ThenItsTooltipDoesNotShow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowField("A label that doesn't fit"u8, OneFrame);
        ShowField("A label that doesn't fit"u8, OneFrame);
        Move(OnTheFieldsValue);
        ShowField("A label that doesn't fit"u8, OneFrame);

        ShowField("A label that doesn't fit"u8, TimeSpan.FromSeconds(Rest));

        var pixels = DrawAndRead();
        Assert.True(IsColor(pixels, new Vector2(LabelColumnMiddle, Top), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(LabelColumnMiddle, Top + 1), UiColors.BackgroundPanel));
    }

    private static float GetTooltipWidth(ReadOnlySpan<byte> text)
    {
        return Ui.MeasureText(text).X + (TextLeft * 2);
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

    private static void ShowButton(in EditorUiWindowOptions windowOptions, TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, windowOptions));
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.EndWindow();
    }

    private static void ShowDisabledButton(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button(
            "Step Forward"u8,
            UiIcon.Step,
            new EditorUiButtonOptions { IsDisabled = true });
        EditorUi.EndWindow();
    }

    private static void ShowButtonWithHashes(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Step Forward##again"u8, UiIcon.Step);
        EditorUi.EndWindow();
    }

    private static void ShowButtonWithACaption(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Step Forward"u8);
        EditorUi.EndWindow();
    }

    private static void ShowTwoButtons(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Pause"u8, UiIcon.Pause);
        EditorUi.SameLine();
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.EndWindow();
    }

    private static void ShowButtonUnderAWindow(TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.Text("One"u8);
        EditorUi.Text("Two"u8);
        EditorUi.EndWindow();
        Assert.True(EditorUi.BeginWindow("Over"u8, OverWindowOptions));
        EditorUi.EndWindow();
    }

    private static void ShowField(ReadOnlySpan<byte> label, TimeSpan elapsedTime)
    {
        BeginFrame(elapsedTime);
        Assert.True(EditorUi.BeginWindow("Test"u8, FormWindowOptions));
        EditorUi.BeginForm();
        EditorUi.Field(label, "1204"u8);
        EditorUi.EndForm();
        EditorUi.EndWindow();
    }

    private static void RestOnTheButton()
    {
        ShowButton(WindowOptions, OneFrame);
        ShowButton(WindowOptions, OneFrame);
        Move(OnTheButton);
        ShowButton(WindowOptions, OneFrame);
        ShowButton(WindowOptions, TimeSpan.FromSeconds(Rest));
    }

    private static bool IsTooltipAt(
        uint[] pixels,
        float x,
        float top)
    {
        return IsColor(pixels, new Vector2(x, top), UiColors.BorderStrong) && IsColor(pixels, new Vector2(x, top + 1), UiColors.BackgroundViewport);
    }

    private static void ShowWhatATooltipDraws(float left, float width)
    {
        BeginFrame(OneFrame);
        var frame = new UiRectangle
        {
            Position = new Vector2(left, Top),
            Size = new Vector2(width, Height)
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(CornerRadius),
            BorderWidth = UiSizes.BorderWidth,
            BorderColor = UiColors.BorderStrong
        };
        Ui.AddRectangle(frame, UiColors.BackgroundViewport, options);
        Ui.AddText(new Vector2(left + TextLeft, Top + TextTop), "Step Forward"u8, UiColors.Text);
    }

    private static bool IsSame(
        uint[] expected,
        uint[] actual,
        in UiRectangle rectangle)
    {
        var isSame = true;
        for (var y = (int)rectangle.Position.Y; y < (int)(rectangle.Position.Y + rectangle.Size.Y); y++)
        {
            for (var x = (int)rectangle.Position.X; x < (int)(rectangle.Position.X + rectangle.Size.X); x++)
            {
                isSame &= expected[(y * Size) + x] == actual[(y * Size) + x];
            }
        }

        return isSame;
    }

    private static uint FindBrightestRed(uint[] pixels, in UiRectangle rectangle)
    {
        var brightest = 0u;
        for (var y = (int)rectangle.Position.Y; y < (int)(rectangle.Position.Y + rectangle.Size.Y); y++)
        {
            for (var x = (int)rectangle.Position.X; x < (int)(rectangle.Position.X + rectangle.Size.X); x++)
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
