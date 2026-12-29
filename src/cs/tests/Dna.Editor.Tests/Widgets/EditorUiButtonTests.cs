// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiButtonTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int FirstWindowIndex = EditorUi.FixedWindowCount;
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

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly EditorUiWindowOptions NarrowWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(60, 200)
    };

    private static readonly EditorUiWindowOptions FittedWindowOptions = new() { Position = new Vector2(10, 10) };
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

    public EditorUiButtonTests()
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
    [InlineData(EditorUiButtonKind.Default, false)]
    [InlineData(EditorUiButtonKind.Default, true)]
    [InlineData(EditorUiButtonKind.Primary, false)]
    [InlineData(EditorUiButtonKind.Primary, true)]
    [InlineData(EditorUiButtonKind.Ghost, false)]
    [InlineData(EditorUiButtonKind.Ghost, true)]
    [InlineData(EditorUiButtonKind.Danger, false)]
    [InlineData(EditorUiButtonKind.Danger, true)]
    public void GivenAButtonOfAKind_WhenItIsDrawn_ThenItIsInItsKindsColors(EditorUiButtonKind kind, bool isLit)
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
    [InlineData(EditorUiButtonKind.Default, EditorUiButtonKind.Default)]
    [InlineData(EditorUiButtonKind.Primary, EditorUiButtonKind.Default)]
    [InlineData(EditorUiButtonKind.Ghost, EditorUiButtonKind.Ghost)]
    [InlineData(EditorUiButtonKind.Danger, EditorUiButtonKind.Danger)]
    public void GivenADisabledButtonUnderTheMouse_WhenItIsDrawn_ThenItIsDimmedAndUnlit(EditorUiButtonKind kind, EditorUiButtonKind drawnKind)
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
        _ = EditorUi.Button("Send"u8);
        var plain = EditorUi.State.WindowLayout.LastItem.Rectangle;
        var quadCount = Ui.State.Quads.Count;
        var options = new EditorUiButtonOptions { Icon = UiIcon.Send };

        _ = EditorUi.Button("Send##Icon"u8, options);

        var button = EditorUi.State.WindowLayout.LastItem.Rectangle;
        var quads = Ui.State.Quads.AsSpan()[quadCount..];
        Assert.Equal(plain.Size + new Vector2(UiSizes.Icon + UiSizes.Space1, 0), button.Size);
        Assert.Equal(1 + 1 + "Send".Length, quads.Length);
        Assert.InRange(quads[1].ShapeTopLeft.X, button.Position.X + PaddingX, button.Position.X + PaddingX + UiSizes.Icon);
        Assert.InRange(quads[2].ShapeTopLeft.X, quads[1].ShapeBottomRight.X, button.Position.X + button.Size.X);
        EditorUi.EndWindow();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenATrailingButton_WhenItIsShown_ThenItIsAtTheEndOfItsRow(bool isOnTheSameLine)
    {
        InitializeOrSkip();
        BeginWindow();
        _ = EditorUi.Button("New"u8);
        var first = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (isOnTheSameLine)
        {
            EditorUi.SameLine();
        }

        var options = new EditorUiButtonOptions { IsTrailing = true };
        _ = EditorUi.Button("Send"u8, options);

        var button = EditorUi.State.WindowLayout.LastItem.Rectangle;
        Assert.InRange(button.Position.X + button.Size.X, ContentRight - 1, ContentRight);
        Assert.Equal(isOnTheSameLine, button.Position.Y == first.Position.Y);
        EditorUi.Text("Next"u8);
        Assert.Equal(ContentLeft, EditorUi.State.WindowLayout.LastItem.Rectangle.Position.X);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenARowThatIsFull_WhenATrailingButtonIsShown_ThenItIsAfterTheRowsOtherWidgets()
    {
        InitializeOrSkip();
        BeginWindow();
        EditorUi.Text("A text that is as wide as the window that it's in"u8);
        var text = EditorUi.State.WindowLayout.LastItem.Rectangle;
        EditorUi.SameLine();
        var options = new EditorUiButtonOptions { IsTrailing = true };

        _ = EditorUi.Button("Send"u8, options);

        var button = EditorUi.State.WindowLayout.LastItem.Rectangle;
        Assert.Equal(text.Position.X + text.Size.X + UiSizes.Space2, button.Position.X);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenADisabledButton_WhenItIsClicked_ThenItIsNotPressed()
    {
        InitializeOrSkip();
        _ = ShowDisabledButton(EditorUiButtonKind.Default);
        _ = ShowDisabledButton(EditorUiButtonKind.Default);

        Click(OnTheButton);

        Assert.False(ShowDisabledButton(EditorUiButtonKind.Default));
        Assert.False(ShowDisabledButton(EditorUiButtonKind.Default));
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
        _ = ShowButton(EditorUiButtonKind.Default);
        _ = ShowButton(EditorUiButtonKind.Default);
        Press(OnTheButton);
        _ = ShowButton(EditorUiButtonKind.Default);

        Move(Outside);
        _ = ShowButton(EditorUiButtonKind.Default);
        var held = DrawAndRead();

        Release(Outside);
        _ = ShowButton(EditorUiButtonKind.Default);
        _ = ShowButton(EditorUiButtonKind.Default);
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

        _ = ShowButton(EditorUiButtonKind.Default);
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
        Assert.False(ShowIconButton(EditorUiButtonKind.Default));
        Assert.False(ShowIconButton(EditorUiButtonKind.Default));

        Click(new Vector2(x, y));

        Assert.Equal(isOnTheButton, ShowIconButton(EditorUiButtonKind.Default));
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
        _ = ShowIconButton(EditorUiButtonKind.Danger);
        _ = ShowIconButton(EditorUiButtonKind.Danger);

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

        Assert.Equal(new Vector2(UiSizes.RowHeight), EditorUi.State.Windows[FirstWindowIndex].ContentSize);
    }

    [Fact]
    public void GivenAFocusedIconOnlyButton_WhenEnterIsPressed_ThenItIsPressed()
    {
        InitializeOrSkip();
        _ = ShowIconButton(EditorUiButtonKind.Default);
        Assert.True(Down(Key.Tab));
        _ = ShowIconButton(EditorUiButtonKind.Default);
        Assert.True(Down(Key.Tab));
        _ = ShowIconButton(EditorUiButtonKind.Default);

        Assert.True(Down(Key.Enter));

        Assert.True(ShowIconButton(EditorUiButtonKind.Default));
    }

    [Theory]
    [InlineData(EditorUiButtonKind.Default, false)]
    [InlineData(EditorUiButtonKind.Ghost, false)]
    [InlineData(EditorUiButtonKind.Danger, false)]
    [InlineData(EditorUiButtonKind.Primary, true)]
    public void GivenAFocusedButton_WhenItIsDrawn_ThenItsOutlineIsInTheAccentColorOrInTheTextColorIfPrimary(EditorUiButtonKind kind, bool isInTheTextColor)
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
        Assert.Equal(width, EditorUi.State.Windows[FirstWindowIndex].Size.X);
        _ = ShowWideButton(FittedWindowOptions);
        _ = ShowWideButton(FittedWindowOptions);

        Assert.Equal(width, EditorUi.State.Windows[FirstWindowIndex].Size.X);
    }

    [Fact]
    public void GivenAWideButtonThatFillsItsRow_WhenSameLineIsCalled_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.WideButton("Add component"u8);

        EditorUi.SameLine();

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenAButtonOfEachOtherKind_WhenSameLineIsCalledAfterIt_ThenItIsNoProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Go"u8, new EditorUiButtonOptions { Kind = EditorUiButtonKind.Primary });
        EditorUi.SameLine();
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.SameLine();
        _ = EditorUi.ToggleButton("Grid"u8, ref _isOn);
        EditorUi.SameLine();
        _ = EditorUi.ToggleButton(
            "Pause"u8,
            ref _isOn,
            UiIcon.Pause);
        EditorUi.SameLine();
        EditorUi.Text("Text"u8);
        EditorUi.EndWindow();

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
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
    }

    private static Vector4 GetFill(EditorUiButtonKind kind, bool isLit)
    {
        return kind switch
        {
            EditorUiButtonKind.Primary => isLit ? Vector4.Min(UiColors.Accent * LitBrightness, Vector4.One) : UiColors.Accent,
            EditorUiButtonKind.Ghost => isLit ? UiColors.BackgroundRaised : UiColors.BackgroundPanel,
            EditorUiButtonKind.Danger => isLit ? UiColors.BackgroundPanel : UiColors.BackgroundRaised,
            _ => isLit ? UiColors.Divider : UiColors.BackgroundRaised
        };
    }

    private static Vector4 GetBorder(EditorUiButtonKind kind, Vector4 fill)
    {
        return kind is EditorUiButtonKind.Primary or EditorUiButtonKind.Ghost ? fill : UiColors.BorderStrong;
    }

    private static Vector4 GetContent(EditorUiButtonKind kind)
    {
        return kind switch
        {
            EditorUiButtonKind.Primary => UiColors.OnAccent,
            EditorUiButtonKind.Danger => UiColors.Error,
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

    private static bool ShowButton(EditorUiButtonKind kind)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isPressed = EditorUi.Button("Go"u8, new EditorUiButtonOptions { Kind = kind });
        EditorUi.EndWindow();
        return isPressed;
    }

    private static bool ShowDisabledButton(EditorUiButtonKind kind)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var options = new EditorUiButtonOptions
        {
            Kind = kind,
            IsDisabled = true
        };
        var isPressed = EditorUi.Button("Go"u8, options);
        EditorUi.EndWindow();
        return isPressed;
    }

    private bool ShowDisabledToggleButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.ToggleButton(
            "Go"u8,
            ref _isOn,
            new EditorUiButtonOptions { IsDisabled = true });
        EditorUi.EndWindow();
        return isChanged;
    }

    private static bool ShowDisabledThenEnabledButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Go"u8, new EditorUiButtonOptions { IsDisabled = true });
        var isPressed = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.EndWindow();
        return isPressed;
    }

    private static void ShowButtonInANarrowWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, NarrowWindowOptions));
        _ = EditorUi.Button("Add component"u8);
        EditorUi.EndWindow();
    }

    private static bool ShowIconButton(EditorUiButtonKind kind)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isPressed = EditorUi.Button(
            "Step Forward"u8,
            UiIcon.Step,
            new EditorUiButtonOptions { Kind = kind });
        EditorUi.EndWindow();
        return isPressed;
    }

    private static void ShowIconButtonWithoutAKind()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.EndWindow();
    }

    private static void ShowIconButtonInAFittedWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, FittedWindowOptions));
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.EndWindow();
    }

    private static bool ShowTwoIconButtons()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Pause"u8, UiIcon.Pause);
        EditorUi.SameLine();
        var isPressed = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.EndWindow();
        return isPressed;
    }

    private static bool ShowWideButton(in EditorUiWindowOptions windowOptions)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, windowOptions));
        var isPressed = EditorUi.WideButton("Add component"u8);
        EditorUi.EndWindow();
        return isPressed;
    }

    private static void ShowWidePrimaryButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.WideButton("Add component"u8, new EditorUiButtonOptions { Kind = EditorUiButtonKind.Primary });
        EditorUi.EndWindow();
    }

    private static bool ShowWideButtonAfterAnIconButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Add"u8, UiIcon.Add);
        EditorUi.SameLine();
        var isPressed = EditorUi.WideButton("Add component"u8);
        EditorUi.EndWindow();
        return isPressed;
    }

    private static bool ShowIndentedWideButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.Indent();
        var isPressed = EditorUi.WideButton("Add component"u8);
        EditorUi.Unindent();
        EditorUi.EndWindow();
        return isPressed;
    }

    private static UiTextStyle GetTextStyle(EditorUiButtonKind kind)
    {
        return kind == EditorUiButtonKind.Primary ? UiTextStyle.LabelStrong : UiTextStyle.Label;
    }

    private static void ShowWhatAButtonDraws(
        Vector4 fill,
        Vector4 border,
        Vector4 content,
        UiTextStyle textStyle)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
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
        EditorUi.EndWindow();
    }

    private static void ShowWhatAnIconButtonDraws(
        Vector4 fill,
        Vector4 border,
        Vector4 content)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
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
        EditorUi.EndWindow();
    }

    private static void ShowWhatAWideButtonDraws()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var item = new UiRectangle
        {
            Position = new Vector2(ContentLeft, FirstRowTop),
            Size = new Vector2(ContentWidth, UiSizes.RowHeight)
        };
        var captionWidth = Ui.MeasureText("Add component"u8).X;
        var captionLeft = ContentLeft + PaddingX + MathF.Floor((ContentWidth - captionWidth - (PaddingX * 2)) / 2);
        AddButtonsRectangle(item, UiColors.BackgroundRaised, UiColors.BorderStrong);
        Ui.AddText(new Vector2(captionLeft, FirstRowTop + RowTextTop), "Add component"u8, UiColors.Text);
        EditorUi.EndWindow();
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.ToggleButton("Go"u8, ref _isOn);
        EditorUi.EndWindow();
        return isChanged;
    }

    private bool ShowIconToggleButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.ToggleButton(
            "Step Forward"u8,
            ref _isOn,
            UiIcon.Step);
        EditorUi.EndWindow();
        return isChanged;
    }

    private void ShowEveryButton()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Step Forward"u8, UiIcon.Step);
        EditorUi.SameLine();
        _ = EditorUi.ToggleButton(
            "Pause"u8,
            ref _isOn,
            UiIcon.Pause);
        _ = EditorUi.Button("Build"u8, new EditorUiButtonOptions { Kind = EditorUiButtonKind.Primary });
        EditorUi.SameLine();
        _ = EditorUi.Button("Cancel"u8, new EditorUiButtonOptions { Kind = EditorUiButtonKind.Ghost });
        EditorUi.SameLine();
        _ = EditorUi.Button("Delete"u8, new EditorUiButtonOptions { Kind = EditorUiButtonKind.Danger });
        _ = EditorUi.ToggleButton("Grid"u8, ref _isOn);
        _ = EditorUi.WideButton("Add component"u8);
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
