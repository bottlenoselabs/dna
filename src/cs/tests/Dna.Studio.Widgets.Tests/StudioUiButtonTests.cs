// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiButtonTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int FirstWindowIndex = StudioUi.FixedWindowCount;
    private const float WindowPadding = 12;
    private const float ContentLeft = 22;
    private const float ContentRight = 234;
    private const float ContentWidth = ContentRight - ContentLeft;
    private const float FirstRowTop = 50;
    private const float FirstRowMiddle = 62;
    private const float PaddingX = 8;
    private const float RowTextTop = (UiSizes.RowHeight - UiTextStyles.LabelHeight) / 2;
    private const float IconTop = (UiSizes.RowHeight - UiSizes.Icon) / 2;
    private const float LitBrightness = 1.1f;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly StudioUiWindowOptions NarrowWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(60, 200)
    };

    private static readonly StudioUiWindowOptions FittedWindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly Vector2 Outside = new(250, 250);
    private static readonly Vector2 OnTheButton = new(27, FirstRowMiddle);
    private static readonly Vector2 InsideOfTheButton = new(25, FirstRowMiddle);
    private static readonly Vector2 OnTheButtonsBorder = new(22, FirstRowMiddle);
    private static readonly Vector2 AtTheWideButtonsRightEnd = new(230, FirstRowMiddle);
    private static readonly Vector2 OnTheOutline = new(20, FirstRowMiddle);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;
    private bool _isOn;

    public StudioUiButtonTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(StudioUiButtonKind.Default, false)]
    [InlineData(StudioUiButtonKind.Default, true)]
    [InlineData(StudioUiButtonKind.Primary, false)]
    [InlineData(StudioUiButtonKind.Primary, true)]
    [InlineData(StudioUiButtonKind.Ghost, false)]
    [InlineData(StudioUiButtonKind.Ghost, true)]
    [InlineData(StudioUiButtonKind.Danger, false)]
    [InlineData(StudioUiButtonKind.Danger, true)]
    public void GivenAButtonOfAKind_WhenItIsDrawn_ThenItIsInItsKindsColors(StudioUiButtonKind kind, bool isLit)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Move(isLit ? OnTheButton : Outside);
        var fill = GetFill(kind, isLit);
        _ = ShowButton(kind);
        _ = ShowButton(kind);

        var button = DrawAndRead();

        ShowWhatAButtonDraws(
            fill,
            GetBorder(kind, fill),
            GetContent(kind),
            GetTextStyle(kind));
        var expected = DrawAndRead();

        Assert.True(IsColor(button, InsideOfTheButton, fill));
        Assert.Equal(expected, button);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(StudioUiButtonKind.Default, StudioUiButtonKind.Default)]
    [InlineData(StudioUiButtonKind.Primary, StudioUiButtonKind.Default)]
    [InlineData(StudioUiButtonKind.Ghost, StudioUiButtonKind.Ghost)]
    [InlineData(StudioUiButtonKind.Danger, StudioUiButtonKind.Danger)]
    public void GivenADisabledButtonUnderTheMouse_WhenItIsDrawn_ThenItIsDimmedAndUnlit(StudioUiButtonKind kind, StudioUiButtonKind drawnKind)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Move(OnTheButton);
        _ = ShowDisabledButton(kind);
        _ = ShowDisabledButton(kind);

        var button = DrawAndRead();

        var fill = GetFill(drawnKind, false);
        ShowWhatAButtonDraws(
            fill,
            GetBorder(drawnKind, fill),
            UiColors.TextMuted,
            GetTextStyle(kind));
        var expected = DrawAndRead();

        Assert.Equal(expected, button);
    }

    [Fact]
    public void GivenAButtonWithAnIcon_WhenItIsShown_ThenItHasRoomForTheIconBeforeItsLabel()
    {
        InitializeOrSkip();
        BeginWindow();
        _ = StudioUi.Button("Send"u8);
        var plain = StudioUi.State.WindowLayout.LastItem.Rectangle;
        var quadCount = Ui.State.Quads.Count;
        var options = new StudioUiButtonOptions { Icon = UiIcon.Send };

        _ = StudioUi.Button("Send##Icon"u8, options);

        var button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        var quads = Ui.State.Quads.AsSpan()[quadCount..];
        Assert.Equal(plain.Size + new Vector2(UiSizes.Icon + UiSizes.Space1, 0), button.Size);
        Assert.Equal(1 + 1 + "Send".Length, quads.Length);
        Assert.InRange(quads[1].ShapeTopLeft.X, button.Position.X + PaddingX, button.Position.X + PaddingX + UiSizes.Icon);
        Assert.InRange(quads[2].ShapeTopLeft.X, quads[1].ShapeBottomRight.X, button.Position.X + button.Size.X);
        StudioUi.EndWindow();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenATrailingButton_WhenItIsShown_ThenItIsAtTheEndOfItsRow(bool isOnTheSameLine)
    {
        InitializeOrSkip();
        BeginWindow();
        _ = StudioUi.Button("New"u8);
        var first = StudioUi.State.WindowLayout.LastItem.Rectangle;
        if (isOnTheSameLine)
        {
            StudioUi.SameLine();
        }

        var options = new StudioUiButtonOptions { IsTrailing = true };
        _ = StudioUi.Button("Send"u8, options);

        var button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        Assert.InRange(button.Position.X + button.Size.X, ContentRight - 1, ContentRight);
        Assert.Equal(isOnTheSameLine, button.Position.Y == first.Position.Y);
        StudioUi.Text("Next"u8);
        Assert.Equal(ContentLeft, StudioUi.State.WindowLayout.LastItem.Rectangle.Position.X);
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenARowThatIsFull_WhenATrailingButtonIsShown_ThenItIsAfterTheRowsOtherWidgets()
    {
        InitializeOrSkip();
        BeginWindow();
        StudioUi.Text("A text that is as wide as the window that it's in"u8);
        var text = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.SameLine();
        var options = new StudioUiButtonOptions { IsTrailing = true };

        _ = StudioUi.Button("Send"u8, options);

        var button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        Assert.Equal(text.Position.X + text.Size.X + UiSizes.Space2, button.Position.X);
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenADisabledButton_WhenItIsClicked_ThenItIsNotPressed()
    {
        InitializeOrSkip();
        _ = ShowDisabledButton(StudioUiButtonKind.Default);
        _ = ShowDisabledButton(StudioUiButtonKind.Default);

        Click(OnTheButton);

        Assert.False(ShowDisabledButton(StudioUiButtonKind.Default));
        Assert.False(ShowDisabledButton(StudioUiButtonKind.Default));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenADisabledToggleButton_WhenItIsDrawn_ThenItIsDimmed(bool isOn)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _isOn = isOn;
        Move(OnTheButton);
        _ = ShowDisabledToggleButton();
        _ = ShowDisabledToggleButton();

        var button = DrawAndRead();

        var fill = isOn ? UiColors.ToggleOn : UiColors.BackgroundRaised;
        var border = isOn ? UiColors.ToggleOn : UiColors.BorderStrong;
        var content = isOn ? UiColors.BorderStrong : UiColors.TextMuted;
        ShowWhatAButtonDraws(
            fill,
            border,
            content,
            UiTextStyle.Label);
        var expected = DrawAndRead();

        Assert.Equal(expected, button);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenADisabledToggleButton_WhenItIsClicked_ThenItDoesNotChange(bool isOn)
    {
        InitializeOrSkip();
        _isOn = isOn;
        _ = ShowDisabledToggleButton();
        _ = ShowDisabledToggleButton();

        Click(OnTheButton);

        Assert.False(ShowDisabledToggleButton());
        Assert.Equal(isOn, _isOn);
    }

    [Fact]
    public void GivenADisabledButtonBeforeAnEnabledOne_WhenTabAndEnterArePressed_ThenTheEnabledOneIsPressed()
    {
        InitializeOrSkip();
        _ = ShowDisabledThenEnabledButton();
        Assert.True(Down(Key.Tab));
        _ = ShowDisabledThenEnabledButton();
        Assert.True(Down(Key.Tab));
        _ = ShowDisabledThenEnabledButton();

        Assert.True(Down(Key.Enter));

        Assert.True(ShowDisabledThenEnabledButton());
    }

    [Fact]
    public void GivenAButtonThatIsHeld_WhenTheMouseLeavesIt_ThenItStaysLitUntilItIsReleased()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowButton(StudioUiButtonKind.Default);
        _ = ShowButton(StudioUiButtonKind.Default);
        Press(OnTheButton);
        _ = ShowButton(StudioUiButtonKind.Default);

        Move(Outside);
        _ = ShowButton(StudioUiButtonKind.Default);
        var held = DrawAndRead();

        Release(Outside);
        _ = ShowButton(StudioUiButtonKind.Default);
        _ = ShowButton(StudioUiButtonKind.Default);
        var released = DrawAndRead();

        Assert.True(IsColor(held, InsideOfTheButton, UiColors.Divider));
        Assert.True(IsColor(released, InsideOfTheButton, UiColors.BackgroundRaised));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAToggleButtonThatIsOn_WhenItIsDrawn_ThenItIsFilledAsWhatIsOn(bool isLit)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Move(isLit ? OnTheButton : Outside);
        var fill = isLit ? UiColors.Text : UiColors.ToggleOn;
        _isOn = true;
        _ = ShowToggleButton();
        _ = ShowToggleButton();

        var button = DrawAndRead();

        ShowWhatAButtonDraws(
            fill,
            UiColors.ToggleOn,
            UiColors.OnToggle,
            UiTextStyle.Label);
        var expected = DrawAndRead();

        Assert.True(IsColor(button, InsideOfTheButton, fill));
        Assert.True(IsColor(button, OnTheButtonsBorder, UiColors.ToggleOn));
        Assert.Equal(expected, button);
    }

    [Fact]
    public void GivenAToggleButtonThatIsOff_WhenItIsDrawn_ThenItLooksLikeAButton()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowToggleButton();
        _ = ShowToggleButton();

        var toggle = DrawAndRead();

        _ = ShowButton(StudioUiButtonKind.Default);
        var button = DrawAndRead();

        Assert.True(IsColor(toggle, InsideOfTheButton, UiColors.BackgroundRaised));
        Assert.Equal(button, toggle);
    }

    [Fact]
    public void GivenAToggleButtonThatIsOff_WhenItIsClickedTwice_ThenItTurnsOnAndOffAgain()
    {
        InitializeOrSkip();
        Assert.False(ShowToggleButton());
        Assert.False(ShowToggleButton());

        Click(OnTheButton);
        Assert.True(ShowToggleButton());
        Assert.True(_isOn);
        Assert.False(ShowToggleButton());
        Assert.True(_isOn);

        Click(OnTheButton);
        Assert.True(ShowToggleButton());
        Assert.False(_isOn);
    }

    [Fact]
    public void GivenAnIconOnlyToggleButtonThatIsOff_WhenItIsClicked_ThenItTurnsOn()
    {
        InitializeOrSkip();
        Assert.False(ShowIconToggleButton());
        Assert.False(ShowIconToggleButton());

        Click(OnTheButton);

        Assert.True(ShowIconToggleButton());
        Assert.True(_isOn);
    }

    [Fact]
    public void GivenAFocusedToggleButton_WhenEnterIsPressed_ThenItTurnsOn()
    {
        InitializeOrSkip();
        _ = ShowToggleButton();
        Assert.True(Down(Key.Tab));
        _ = ShowToggleButton();
        Assert.True(Down(Key.Tab));
        _ = ShowToggleButton();

        Assert.True(Down(Key.Enter));

        Assert.True(ShowToggleButton());
        Assert.True(_isOn);
    }

    [Theory]
    [InlineData(22, 50, true)]
    [InlineData(45, 73, true)]
    [InlineData(21, 62, false)]
    [InlineData(46, 62, false)]
    [InlineData(34, 49, false)]
    [InlineData(34, 74, false)]
    public void GivenAnIconOnlyButton_WhenAPointNearItsEdgeIsClicked_ThenItIsAsWideAsARowIsHigh(
        float x,
        float y,
        bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowIconButton(StudioUiButtonKind.Default));
        Assert.False(ShowIconButton(StudioUiButtonKind.Default));

        Click(new Vector2(x, y));

        Assert.Equal(isOnTheButton, ShowIconButton(StudioUiButtonKind.Default));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnIconOnlyButton_WhenItIsDrawn_ThenItsIconIsInTheMiddleWithoutItsName()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowIconButtonWithoutAKind();
        ShowIconButtonWithoutAKind();

        var button = DrawAndRead();

        ShowWhatAnIconButtonDraws(UiColors.BackgroundRaised, UiColors.BorderStrong, UiColors.Text);
        var expected = DrawAndRead();

        Assert.True(IsColor(button, OnTheButtonsBorder, UiColors.BorderStrong));
        Assert.Equal(expected, button);
    }

    [Fact]
    public void GivenAnIconOnlyButtonOfAKind_WhenItIsDrawn_ThenItsIconIsInThatKindsColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowIconButton(StudioUiButtonKind.Danger);
        _ = ShowIconButton(StudioUiButtonKind.Danger);

        var button = DrawAndRead();

        ShowWhatAnIconButtonDraws(UiColors.BackgroundRaised, UiColors.BorderStrong, UiColors.Error);
        var expected = DrawAndRead();

        Assert.Equal(expected, button);
    }

    [Fact]
    public void GivenAnIconOnlyToggleButtonThatIsOn_WhenItIsDrawn_ThenItsIconIsInTheColorOnWhatIsOn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _isOn = true;
        _ = ShowIconToggleButton();
        _ = ShowIconToggleButton();

        var button = DrawAndRead();

        ShowWhatAnIconButtonDraws(UiColors.ToggleOn, UiColors.ToggleOn, UiColors.OnToggle);
        var expected = DrawAndRead();

        Assert.True(IsColor(button, InsideOfTheButton, UiColors.ToggleOn));
        Assert.Equal(expected, button);
    }

    [Theory]
    [InlineData(53, false)]
    [InlineData(54, true)]
    public void GivenTwoIconOnlyButtonsOnALine_WhenAPointIsClicked_ThenTheSecondStartsEightPixelsAfterTheFirst(float x, bool isOnTheSecond)
    {
        InitializeOrSkip();
        Assert.False(ShowTwoIconButtons());
        Assert.False(ShowTwoIconButtons());

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheSecond, ShowTwoIconButtons());
    }

    [Fact]
    public void GivenAFittedWindow_WhenAnIconOnlyButtonIsShown_ThenItTakesAsMuchRoomAsARowIsHigh()
    {
        InitializeOrSkip();

        ShowIconButtonInAFittedWindow();
        ShowIconButtonInAFittedWindow();

        Assert.Equal(new Vector2(UiSizes.RowHeight), StudioUi.State.Windows[FirstWindowIndex].ContentSize);
    }

    [Fact]
    public void GivenAFocusedIconOnlyButton_WhenEnterIsPressed_ThenItIsPressed()
    {
        InitializeOrSkip();
        _ = ShowIconButton(StudioUiButtonKind.Default);
        Assert.True(Down(Key.Tab));
        _ = ShowIconButton(StudioUiButtonKind.Default);
        Assert.True(Down(Key.Tab));
        _ = ShowIconButton(StudioUiButtonKind.Default);

        Assert.True(Down(Key.Enter));

        Assert.True(ShowIconButton(StudioUiButtonKind.Default));
    }

    [Theory]
    [InlineData(StudioUiButtonKind.Default, false)]
    [InlineData(StudioUiButtonKind.Ghost, false)]
    [InlineData(StudioUiButtonKind.Danger, false)]
    [InlineData(StudioUiButtonKind.Primary, true)]
    public void GivenAFocusedButton_WhenItIsDrawn_ThenItsOutlineIsInTheAccentColorOrInTheTextColorIfPrimary(StudioUiButtonKind kind, bool isInTheTextColor)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowButton(kind);
        Assert.True(Down(Key.Tab));
        _ = ShowButton(kind);
        Assert.True(Down(Key.Tab));
        _ = ShowButton(kind);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheOutline, isInTheTextColor ? UiColors.Text : UiColors.Accent));
    }

    [Fact]
    public void GivenAFocusedToggleButtonThatIsOn_WhenItIsDrawn_ThenItsOutlineIsInTheAccentColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _isOn = true;
        _ = ShowToggleButton();
        Assert.True(Down(Key.Tab));
        _ = ShowToggleButton();
        Assert.True(Down(Key.Tab));
        _ = ShowToggleButton();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheOutline, UiColors.Accent));
    }

    [Theory]
    [InlineData(21, false)]
    [InlineData(22, true)]
    [InlineData(233, true)]
    [InlineData(234, false)]
    public void GivenAWideButton_WhenAPointNearItsEndIsClicked_ThenItGoesFromTheLeftToItsRowsRightEnd(float x, bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowWideButton(WindowOptions));
        Assert.False(ShowWideButton(WindowOptions));

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheButton, ShowWideButton(WindowOptions));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWideButton_WhenItIsDrawn_ThenItsCaptionIsInItsMiddle()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowWideButton(WindowOptions);
        _ = ShowWideButton(WindowOptions);

        var button = DrawAndRead();

        ShowWhatAWideButtonDraws();
        var expected = DrawAndRead();

        Assert.True(IsColor(button, AtTheWideButtonsRightEnd, UiColors.BackgroundRaised));
        Assert.Equal(expected, button);
    }

    [Fact]
    public void GivenAWideButtonOfAKind_WhenItIsDrawn_ThenItIsFilledInThatKindsColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowWidePrimaryButton();
        ShowWidePrimaryButton();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, InsideOfTheButton, UiColors.Accent));
        Assert.True(IsColor(pixels, AtTheWideButtonsRightEnd, UiColors.Accent));
    }

    [Theory]
    [InlineData(53, false)]
    [InlineData(54, true)]
    [InlineData(233, true)]
    [InlineData(234, false)]
    public void GivenAWideButtonOnAWidgetsLine_WhenAPointNearItsEndIsClicked_ThenItGoesFromTheWidgetToTheRightEnd(float x, bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowWideButtonAfterAnIconButton());
        Assert.False(ShowWideButtonAfterAnIconButton());

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheButton, ShowWideButtonAfterAnIconButton());
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(37, false)]
    [InlineData(38, true)]
    [InlineData(233, true)]
    public void GivenAnIndentedWideButton_WhenAPointNearItsEndIsClicked_ThenItStartsAtTheIndent(float x, bool isOnTheButton)
    {
        InitializeOrSkip();
        Assert.False(ShowIndentedWideButton());
        Assert.False(ShowIndentedWideButton());

        Click(new Vector2(x, FirstRowMiddle));

        Assert.Equal(isOnTheButton, ShowIndentedWideButton());
    }

    [Fact]
    public void GivenAWindowThatIsTooNarrow_WhenAWideButtonIsDrawn_ThenItIsAsWideAsItsCaption()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowWideButton(NarrowWindowOptions);
        _ = ShowWideButton(NarrowWindowOptions);

        var wide = DrawAndRead();

        ShowButtonInANarrowWindow();
        var button = DrawAndRead();

        Assert.True(IsColor(wide, InsideOfTheButton, UiColors.BackgroundRaised));
        Assert.Equal(button, wide);
    }

    [Fact]
    public void GivenAFittedWindow_WhenAWideButtonIsShown_ThenTheWindowIsAsWideAsTheCaptionAndStaysThatWide()
    {
        InitializeOrSkip();
        var width = Ui.MeasureText("Add component"u8).X + (PaddingX * 2) + (WindowPadding * 2);

        _ = ShowWideButton(FittedWindowOptions);
        _ = ShowWideButton(FittedWindowOptions);
        Assert.Equal(width, StudioUi.State.Windows[FirstWindowIndex].Size.X);
        _ = ShowWideButton(FittedWindowOptions);
        _ = ShowWideButton(FittedWindowOptions);

        Assert.Equal(width, StudioUi.State.Windows[FirstWindowIndex].Size.X);
    }

    [Fact]
    public void GivenAWideButtonThatFillsItsRow_WhenSameLineIsCalled_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.WideButton("Add component"u8);

        StudioUi.SameLine();

        _ = Assert.Single(LogMessages.Messages);
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenAButtonOfEachOtherKind_WhenSameLineIsCalledAfterIt_ThenItIsNoProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Go"u8, new StudioUiButtonOptions { Kind = StudioUiButtonKind.Primary });
        StudioUi.SameLine();
        _ = StudioUi.Button("Step Forward"u8, UiIcon.Step);
        StudioUi.SameLine();
        _ = StudioUi.ToggleButton("Grid"u8, ref _isOn);
        StudioUi.SameLine();
        _ = StudioUi.ToggleButton(
            "Pause"u8,
            ref _isOn,
            UiIcon.Pause);
        StudioUi.SameLine();
        StudioUi.Text("Text"u8);
        StudioUi.EndWindow();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenButtonsThatWereShown_WhenTheyAreShownAgain_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        ShowEveryButton();
        Assert.True(Down(Key.Tab));
        ShowEveryButton();
        Assert.True(Down(Key.Tab));
        ShowEveryButton();
        Assert.True(Down(Key.Tab));
        ShowEveryButton();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            ShowEveryButton();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Assert.Empty(LogMessages.Messages);
    }

    private static void BeginWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
    }

    private static Vector4 GetFill(StudioUiButtonKind kind, bool isLit)
    {
        return kind switch
        {
            StudioUiButtonKind.Primary => isLit ? Vector4.Min(UiColors.Accent * LitBrightness, Vector4.One) : UiColors.Accent,
            StudioUiButtonKind.Ghost => isLit ? UiColors.BackgroundRaised : UiColors.BackgroundPanel,
            StudioUiButtonKind.Danger => isLit ? UiColors.BackgroundPanel : UiColors.BackgroundRaised,
            _ => isLit ? UiColors.Divider : UiColors.BackgroundRaised
        };
    }

    private static Vector4 GetBorder(StudioUiButtonKind kind, Vector4 fill)
    {
        return kind is StudioUiButtonKind.Primary or StudioUiButtonKind.Ghost ? fill : UiColors.BorderStrong;
    }

    private static Vector4 GetContent(StudioUiButtonKind kind)
    {
        return kind switch
        {
            StudioUiButtonKind.Primary => UiColors.OnAccent,
            StudioUiButtonKind.Danger => UiColors.Error,
            _ => UiColors.Text
        };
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
        Move(position);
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

    private static void Click(Vector2 position)
    {
        Press(position);
        Release(position);
    }

    private static bool ShowButton(StudioUiButtonKind kind)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isPressed = StudioUi.Button("Go"u8, new StudioUiButtonOptions { Kind = kind });
        StudioUi.EndWindow();
        return isPressed;
    }

    private static bool ShowDisabledButton(StudioUiButtonKind kind)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var options = new StudioUiButtonOptions
        {
            Kind = kind,
            IsDisabled = true
        };
        var isPressed = StudioUi.Button("Go"u8, options);
        StudioUi.EndWindow();
        return isPressed;
    }

    private bool ShowDisabledToggleButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = StudioUi.ToggleButton(
            "Go"u8,
            ref _isOn,
            new StudioUiButtonOptions { IsDisabled = true });
        StudioUi.EndWindow();
        return isChanged;
    }

    private static bool ShowDisabledThenEnabledButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Go"u8, new StudioUiButtonOptions { IsDisabled = true });
        var isPressed = StudioUi.Button("Step Forward"u8, UiIcon.Step);
        StudioUi.EndWindow();
        return isPressed;
    }

    private static void ShowButtonInANarrowWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, NarrowWindowOptions));
        _ = StudioUi.Button("Add component"u8);
        StudioUi.EndWindow();
    }

    private static bool ShowIconButton(StudioUiButtonKind kind)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isPressed = StudioUi.Button(
            "Step Forward"u8,
            UiIcon.Step,
            new StudioUiButtonOptions { Kind = kind });
        StudioUi.EndWindow();
        return isPressed;
    }

    private static void ShowIconButtonWithoutAKind()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Step Forward"u8, UiIcon.Step);
        StudioUi.EndWindow();
    }

    private static void ShowIconButtonInAFittedWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, FittedWindowOptions));
        _ = StudioUi.Button("Step Forward"u8, UiIcon.Step);
        StudioUi.EndWindow();
    }

    private static bool ShowTwoIconButtons()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Pause"u8, UiIcon.Pause);
        StudioUi.SameLine();
        var isPressed = StudioUi.Button("Step Forward"u8, UiIcon.Step);
        StudioUi.EndWindow();
        return isPressed;
    }

    private static bool ShowWideButton(in StudioUiWindowOptions windowOptions)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, windowOptions));
        var isPressed = StudioUi.WideButton("Add component"u8);
        StudioUi.EndWindow();
        return isPressed;
    }

    private static void ShowWidePrimaryButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.WideButton("Add component"u8, new StudioUiButtonOptions { Kind = StudioUiButtonKind.Primary });
        StudioUi.EndWindow();
    }

    private static bool ShowWideButtonAfterAnIconButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Add"u8, UiIcon.Add);
        StudioUi.SameLine();
        var isPressed = StudioUi.WideButton("Add component"u8);
        StudioUi.EndWindow();
        return isPressed;
    }

    private static bool ShowIndentedWideButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        StudioUi.Indent();
        var isPressed = StudioUi.WideButton("Add component"u8);
        StudioUi.Unindent();
        StudioUi.EndWindow();
        return isPressed;
    }

    private static UiTextStyle GetTextStyle(StudioUiButtonKind kind)
    {
        return kind == StudioUiButtonKind.Primary ? UiTextStyle.LabelStrong : UiTextStyle.Label;
    }

    private static void ShowWhatAButtonDraws(
        Vector4 fill,
        Vector4 border,
        Vector4 content,
        UiTextStyle textStyle)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var item = new UiRectangle
        {
            Position = new Vector2(ContentLeft, FirstRowTop),
            Size = new Vector2(Ui.MeasureText("Go"u8, textStyle).X + (PaddingX * 2), UiSizes.RowHeight)
        };
        AddButtonsRectangle(item, fill, border);
        Ui.AddText(
            new Vector2(ContentLeft + PaddingX, FirstRowTop + RowTextTop),
            "Go"u8,
            textStyle,
            content);
        StudioUi.EndWindow();
    }

    private static void ShowWhatAnIconButtonDraws(
        Vector4 fill,
        Vector4 border,
        Vector4 content)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var item = new UiRectangle
        {
            Position = new Vector2(ContentLeft, FirstRowTop),
            Size = new Vector2(UiSizes.RowHeight)
        };
        var icon = new UiRectangle
        {
            Position = new Vector2(ContentLeft + IconTop, FirstRowTop + IconTop),
            Size = new Vector2(UiSizes.Icon)
        };
        AddButtonsRectangle(item, fill, border);
        Ui.AddIcon(icon, UiIcon.Step, content);
        StudioUi.EndWindow();
    }

    private static void ShowWhatAWideButtonDraws()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var item = new UiRectangle
        {
            Position = new Vector2(ContentLeft, FirstRowTop),
            Size = new Vector2(ContentWidth, UiSizes.RowHeight)
        };
        var captionWidth = Ui.MeasureText("Add component"u8).X;
        var captionLeft = ContentLeft + PaddingX + MathF.Floor((ContentWidth - captionWidth - (PaddingX * 2)) / 2);
        AddButtonsRectangle(item, UiColors.BackgroundRaised, UiColors.BorderStrong);
        Ui.AddText(new Vector2(captionLeft, FirstRowTop + RowTextTop), "Add component"u8, UiColors.Text);
        StudioUi.EndWindow();
    }

    private static void AddButtonsRectangle(
        in UiRectangle item,
        Vector4 fill,
        Vector4 border)
    {
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(UiSizes.RadiusMedium),
            BorderWidth = UiSizes.BorderWidth,
            BorderColor = border
        };
        Ui.AddRectangle(item, fill, options);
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

    private bool ShowToggleButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = StudioUi.ToggleButton("Go"u8, ref _isOn);
        StudioUi.EndWindow();
        return isChanged;
    }

    private bool ShowIconToggleButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = StudioUi.ToggleButton(
            "Step Forward"u8,
            ref _isOn,
            UiIcon.Step);
        StudioUi.EndWindow();
        return isChanged;
    }

    private void ShowEveryButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Step Forward"u8, UiIcon.Step);
        StudioUi.SameLine();
        _ = StudioUi.ToggleButton(
            "Pause"u8,
            ref _isOn,
            UiIcon.Pause);
        _ = StudioUi.Button("Build"u8, new StudioUiButtonOptions { Kind = StudioUiButtonKind.Primary });
        StudioUi.SameLine();
        _ = StudioUi.Button("Cancel"u8, new StudioUiButtonOptions { Kind = StudioUiButtonKind.Ghost });
        StudioUi.SameLine();
        _ = StudioUi.Button("Delete"u8, new StudioUiButtonOptions { Kind = StudioUiButtonKind.Danger });
        _ = StudioUi.ToggleButton("Grid"u8, ref _isOn);
        _ = StudioUi.WideButton("Add component"u8);
        StudioUi.EndWindow();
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
        Assert.False(StudioUi.Initialize().IsError);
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
