// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiFocusTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int NoButton = -1;
    private const int FewButtons = 3;
    private const int ManyButtons = 6;
    private const int FirstButtonOfTheSecondWindow = 2;
    private const int LastButtonOfTheSecondWindow = 3;
    private const int ATitle = -2;

    private static readonly StudioUiWindowOptions WindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly StudioUiWindowOptions SecondWindowOptions = new() { Position = new Vector2(10, 120) };

    private static readonly StudioUiWindowOptions LowWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(120, 100)
    };

    private static readonly StudioUiWindowOptions UnderWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(120, 120)
    };

    private static readonly StudioUiWindowOptions OverWindowOptions = new()
    {
        Position = new Vector2(60, 20),
        Size = new Vector2(120, 120)
    };

    private static readonly byte[][] Labels = ["A"u8.ToArray(), "B"u8.ToArray(), "C"u8.ToArray(), "D"u8.ToArray(), "E"u8.ToArray(), "F"u8.ToArray()];
    private static readonly int[] StopsAfterTheFirstWindowsTitle = [0, 1, ATitle, 2, 3, ATitle, 0];
    private static readonly Vector2 Outside = new(200, 200);
    private static readonly Vector2 OnTheLastRowOfTheLowWindow = new(30, 80);
    private static readonly Vector2 OnTheFirstRowOfTheLowWindow = new(30, 60);
    private static readonly Vector2 OnTheTitleOfTheWindowOver = new(125, 44);
    private static readonly Vector2 LeftOfTheOutline = new(18, 62);
    private static readonly Vector2 OnTheOutlinesOuterPixel = new(19, 62);
    private static readonly Vector2 OnTheOutlinesInnerPixel = new(20, 62);
    private static readonly Vector2 BetweenTheOutlineAndTheWidget = new(21, 62);
    private static readonly Vector2 OnTheWidgetsBorder = new(22, 62);
    private static readonly Vector2 AboveTheOutline = new(30, 46);
    private static readonly Vector2 OnTheOutlinesTopPixel = new(30, 47);
    private static readonly Vector2 OnTheOutlinesLowerTopPixel = new(30, 48);
    private static readonly Vector2 UnderTheOutlinesTop = new(30, 49);
    private static readonly Vector2 AboveTheBoxesOutline = new(29, 51);
    private static readonly Vector2 OnTheBoxesOutlinesTopPixel = new(29, 52);
    private static readonly Vector2 OnTheBoxesOutlinesLowerTopPixel = new(29, 53);
    private static readonly Vector2 UnderTheBoxesOutlinesTop = new(29, 54);
    private static readonly Vector2 RightOfTheDropdown = new(142, 62);
    private static readonly Vector2 OnTheOutlineRightOfTheDropdown = new(143, 62);
    private static readonly Vector2 OnTheOutlinesLastPixelRightOfTheDropdown = new(144, 62);
    private static readonly Vector2 RightOfTheDropdownsOutline = new(145, 62);
    private static readonly Vector2 LeftOfTheHeader = new(21, 64);
    private static readonly Vector2 OnTheHeadersOuterPixel = new(22, 64);
    private static readonly Vector2 OnTheHeadersSecondPixel = new(23, 64);
    private static readonly Vector2 InsideTheHeadersOutline = new(24, 64);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public StudioUiFocusTests()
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
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    [InlineData(Key.Space)]
    [InlineData(Key.Escape)]
    [InlineData(Key.LeftShift)]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.DownArrow)]
    [InlineData(Key.Home)]
    [InlineData(Key.End)]
    [InlineData(Key.W)]
    public void GivenNoFocus_WhenAKeyIsPressed_ThenItIsTheGames(Key key)
    {
        InitializeOrSkip();
        _ = ShowButtons(FewButtons);

        Assert.False(Down(key));
        Assert.False(Repeat(key));
        Assert.False(Up(key));

        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoFocus_WhenTabIsPressed_ThenTheFirstWindowsTitleIsFocusedAndTheKeyIsTheUis()
    {
        InitializeOrSkip();
        _ = ShowButtons(FewButtons);

        Assert.True(Down(Key.Tab));
        Assert.False(Up(Key.Tab));

        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.True(Down(Key.Enter));
        Assert.False(ShowWindowIfItsOpen());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoWindow_WhenTabIsPressed_ThenItIsTheGames()
    {
        InitializeOrSkip();

        Assert.False(Down(Key.Tab));
        ShowNoWindow();
        Assert.False(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        ShowNoWindow();
        Assert.False(Down(Key.Tab));
        ShowNoWindow();

        Assert.False(Down(Key.Enter));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTheFirstWidgetIsFocused_WhenTabIsPressed_ThenFocusGoesThroughTheRestAndTheTitleBackToIt()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        for (var index = 1; index < FewButtons; index++)
        {
            Assert.True(Down(Key.Tab));
            Assert.Equal(NoButton, ShowButtons(FewButtons));
            Assert.Equal(index, PressFocused());
        }

        Assert.True(Down(Key.Tab));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.True(Down(Key.Tab));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.Equal(0, PressFocused());
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.LeftShift)]
    [InlineData(Key.RightShift)]
    public void GivenTheFirstWidgetIsFocused_WhenTabIsPressedWithShift_ThenFocusGoesBackwardsFromTheTitle(Key shift)
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.False(Down(shift));
        Assert.True(Down(Key.Tab));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
        for (var index = FewButtons - 1; index >= 0; index--)
        {
            Assert.True(Down(Key.Tab));
            Assert.Equal(NoButton, ShowButtons(FewButtons));
            Assert.Equal(index, PressFocused());
        }

        Assert.False(Up(shift));
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.Equal(1, PressFocused());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedWidget_WhenTabIsPressedWhileShiftIsHeld_ThenFocusMovesBackwards()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);

        Assert.False(Down(Key.LeftShift));
        Assert.False(Repeat(Key.LeftShift));
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);

        Assert.Equal(0, PressFocused());
    }

    [Fact]
    public void GivenAFocusedWidget_WhenTabIsHeld_ThenFocusKeepsMoving()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Repeat(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.True(Repeat(Key.Tab));
        _ = ShowButtons(FewButtons);

        Assert.Equal(2, PressFocused());
    }

    [Fact]
    public void GivenAFocusedWidget_WhenTabIsPressedTwiceBetweenTwoFrames_ThenFocusMovesOnce()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Down(Key.Tab));
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);

        Assert.Equal(1, PressFocused());
    }

    [Fact]
    public void GivenFocusThatMoved_WhenTabIsPressedWithShiftBeforeTheNextFrame_ThenItIsNotMovedBack()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Down(Key.Tab));
        Assert.False(Down(Key.LeftShift));
        Assert.True(Down(Key.Tab));
        Assert.False(Up(Key.LeftShift));
        _ = ShowButtons(FewButtons);

        Assert.Equal(1, PressFocused());
    }

    [Fact]
    public void GivenTwoWindows_WhenTabIsPressed_ThenFocusGoesThroughEachOnesTitleAndWidgetsInOrder()
    {
        InitializeOrSkip();
        _ = ShowTwoWindows();
        Assert.True(Down(Key.Tab));
        _ = ShowTwoWindows();

        foreach (var stop in StopsAfterTheFirstWindowsTitle)
        {
            Assert.True(Down(Key.Tab));
            Assert.Equal(NoButton, ShowTwoWindows());
            if (stop != ATitle)
            {
                Assert.True(Down(Key.Enter));
                Assert.Equal(stop, ShowTwoWindows());
            }
        }

        Assert.False(Down(Key.LeftShift));
        Assert.True(Down(Key.Tab));
        _ = ShowTwoWindows();
        Assert.True(Down(Key.Tab));
        _ = ShowTwoWindows();
        Assert.True(Down(Key.Enter));
        Assert.Equal(LastButtonOfTheSecondWindow, ShowTwoWindows());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTextBetweenTwoButtons_WhenTabIsPressed_ThenFocusSkipsWhatCannotBeFocused()
    {
        InitializeOrSkip();
        _ = ShowButtonsAroundText();
        Assert.True(Down(Key.Tab));
        _ = ShowButtonsAroundText();
        Assert.True(Down(Key.Tab));
        _ = ShowButtonsAroundText();

        Assert.True(Down(Key.Tab));
        _ = ShowButtonsAroundText();
        Assert.True(Down(Key.Enter));

        Assert.Equal(1, ShowButtonsAroundText());
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    [InlineData(Key.Space)]
    public void GivenAFocusedButton_WhenEnterOrSpaceIsPressedAndHeld_ThenItIsPressedOnceAndTheKeyIsTheUis(Key key)
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Down(key));
        Assert.Equal(0, ShowButtons(FewButtons));
        Assert.True(Repeat(key));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.False(Up(key));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.True(Down(key));
        Assert.Equal(0, ShowButtons(FewButtons));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedButton_WhenEnterIsPressedBeforeFocusMoves_ThenTheButtonIsPressed()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Down(Key.Enter));
        Assert.True(Down(Key.Tab));

        Assert.Equal(0, ShowButtons(FewButtons));
        Assert.Equal(1, PressFocused());
    }

    [Fact]
    public void GivenAFocusedCheckbox_WhenEnterOrSpaceIsPressed_ThenItChanges()
    {
        InitializeOrSkip();
        var isOn = false;
        _ = ShowCheckbox(ref isOn);
        Assert.True(Down(Key.Tab));
        _ = ShowCheckbox(ref isOn);
        Assert.True(Down(Key.Tab));
        Assert.False(ShowCheckbox(ref isOn));

        Assert.True(Down(Key.Enter));
        Assert.True(ShowCheckbox(ref isOn));
        Assert.True(isOn);
        Assert.False(ShowCheckbox(ref isOn));
        Assert.True(Down(Key.Space));
        Assert.True(ShowCheckbox(ref isOn));

        Assert.False(isOn);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedHeader_WhenEnterIsPressedTwice_ThenItOpensAndCloses()
    {
        InitializeOrSkip();
        FocusTheHeader();

        Assert.True(Down(Key.Enter));
        Assert.True(ShowHeader());
        Assert.True(ShowHeader());
        Assert.True(Down(Key.Enter));

        Assert.False(ShowHeader());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenHeader_WhenTabIsPressed_ThenFocusGoesIntoIt()
    {
        InitializeOrSkip();
        _ = ShowHeaderWithAButton(out _);
        Assert.True(Down(Key.Tab));
        _ = ShowHeaderWithAButton(out _);
        Assert.True(Down(Key.Tab));
        _ = ShowHeaderWithAButton(out _);
        Assert.True(Down(Key.Enter));
        Assert.True(ShowHeaderWithAButton(out _));

        Assert.True(Down(Key.Tab));
        _ = ShowHeaderWithAButton(out _);
        Assert.True(Down(Key.Enter));
        Assert.True(ShowHeaderWithAButton(out var isButtonClicked));

        Assert.True(isButtonClicked);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    [InlineData(Key.Space)]
    public void GivenAFocusedDropdown_WhenEnterOrSpaceIsPressed_ThenItsListOpens(Key key)
    {
        InitializeOrSkip();
        FocusTheDropdown();

        Assert.True(Down(key));

        Assert.True(ShowDropdown());
        Assert.True(ShowDropdown());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenEscapeIsPressedRepeatedly_ThenItClosesTheListThenEndsFocusThenIsTheGames()
    {
        InitializeOrSkip();
        FocusTheDropdown();
        Assert.True(Down(Key.Enter));
        Assert.True(ShowDropdown());

        Assert.True(Down(Key.Escape));
        Assert.False(ShowDropdown());
        Assert.True(Down(Key.Enter));
        Assert.True(ShowDropdown());
        Assert.True(Down(Key.Escape));
        Assert.False(ShowDropdown());
        Assert.True(Down(Key.Escape));
        Assert.False(ShowDropdown());

        Assert.False(Down(Key.Escape));
        Assert.False(Down(Key.Enter));
        Assert.False(ShowDropdown());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenFocusMoves_ThenTheListCloses()
    {
        InitializeOrSkip();
        _ = ShowDropdownAndAButton();
        Assert.True(Down(Key.Tab));
        _ = ShowDropdownAndAButton();
        Assert.True(Down(Key.Tab));
        _ = ShowDropdownAndAButton();
        Assert.True(Down(Key.Enter));
        Assert.True(ShowDropdownAndAButton());

        Assert.True(Down(Key.Tab));

        Assert.False(ShowDropdownAndAButton());
        Assert.False(ShowDropdownAndAButton());
    }

    [Theory]
    [InlineData(MouseButton.Left, 30, 62)]
    [InlineData(MouseButton.Right, 30, 62)]
    [InlineData(MouseButton.Left, 200, 200)]
    public void GivenAFocusedWidget_WhenAMouseButtonIsPressed_ThenFocusEnds(
        MouseButton button,
        float x,
        float y)
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        var press = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = button,
            MousePosition = new Vector2(x, y)
        };
        var release = press with { Type = InputEventType.MouseButtonUp };

        _ = Ui.HandleEvent(press);
        _ = Ui.HandleEvent(release);
        _ = ShowButtons(FewButtons);

        Assert.False(Down(Key.Enter));
        Assert.False(Down(Key.Escape));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.Equal(0, PressFocused());
    }

    [Theory]
    [InlineData(Key.W)]
    [InlineData(Key.F1)]
    [InlineData(Key.PageDown)]
    [InlineData(Key.Backspace)]
    [InlineData(Key.LeftShift)]
    [InlineData(Key.LeftControl)]
    [InlineData(Key.LeftAlt)]
    public void GivenAFocusedWidget_WhenAKeyTheUiDoesNotUseIsPressed_ThenItIsTheGames(Key key)
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.False(Down(key));
        Assert.False(Repeat(key));
        Assert.False(Up(key));

        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.Equal(0, PressFocused());
    }

    [Theory]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.RightArrow)]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.DownArrow)]
    [InlineData(Key.Home)]
    [InlineData(Key.End)]
    public void GivenAFocusedButton_WhenAnArrowHomeOrEndIsPressed_ThenItIsTheUisAndDoesNothing(Key key)
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Down(key));
        Assert.True(Repeat(key));
        Assert.False(Up(key));

        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.Equal(0, PressFocused());
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.Tab)]
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    [InlineData(Key.Space)]
    [InlineData(Key.Escape)]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.RightArrow)]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.DownArrow)]
    [InlineData(Key.Home)]
    [InlineData(Key.End)]
    public void GivenAFocusedWidget_WhenAKeyIsReleased_ThenItIsTheGames(Key key)
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.False(Up(key));

        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.Equal(0, PressFocused());
    }

    [Fact]
    public void GivenAFocusedWidget_WhenEscapeIsHeld_ThenItIsTheUisAndDoesNothing()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Repeat(Key.Escape));

        Assert.Equal(0, PressFocused());
    }

    [Fact]
    public void WhenAGameChoosesAnotherFocusKey_ThenThatKeyStartsFocusAndTabDoesNot()
    {
        InitializeOrSkip();
        Assert.Equal(Key.Tab, Ui.FocusKey);
        _ = ShowButtons(FewButtons);

        Ui.FocusKey = Key.LeftAlt;

        Assert.Equal(Key.LeftAlt, Ui.FocusKey);
        Assert.False(Down(Key.Tab));
        Assert.False(Repeat(Key.LeftAlt));
        Assert.True(Down(Key.LeftAlt));
        _ = ShowButtons(FewButtons);
        Assert.False(Down(Key.LeftAlt));
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.Equal(0, PressFocused());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGameTurnsTheFocusKeyOff_ThenNoKeyStartsFocus()
    {
        InitializeOrSkip();
        _ = ShowButtons(FewButtons);

        Ui.FocusKey = Key.None;

        Assert.False(Down(Key.Tab));
        Assert.False(Down(Key.None));
        _ = ShowButtons(FewButtons);
        Assert.False(Down(Key.Enter));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
    }

    [Fact]
    public void GivenAUiThatWasShutDown_WhenItIsInitializedAgain_ThenNothingIsFocusedAndTabStartsFocus()
    {
        InitializeOrSkip();
        Ui.FocusKey = Key.LeftAlt;
        StartFocusWith(Key.LeftAlt);
        Assert.False(Down(Key.LeftShift));
        Assert.True(Down(Key.Enter));
        StudioUi.Shutdown();
        Ui.Shutdown();

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);

        Assert.Equal(Key.Tab, Ui.FocusKey);
        Assert.False(Down(Key.Tab));
        Assert.False(Down(Key.LeftAlt));
        _ = ShowButtons(FewButtons);
        Assert.False(Down(Key.Enter));
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.Equal(0, PressFocused());
    }

    [Fact]
    public void GivenAFocusedWidget_WhenItIsNotShown_ThenFocusEnds()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);

        _ = ShowButtons(FewButtons - 1);

        Assert.False(Down(Key.Enter));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.Equal(0, PressFocused());
    }

    [Fact]
    public void GivenAFocusedWidget_WhenItIsHiddenAndShownAgain_ThenFocusDoesNotComeBack()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);

        _ = ShowButtons(FewButtons - 1);
        _ = ShowButtons(FewButtons);

        Assert.False(Down(Key.Enter));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
    }

    [Fact]
    public void GivenTwoOverlappingWindows_WhenAWidgetTakesFocus_ThenItsWindowComesToTheTop()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowTwoWindowsOverEachOther();
        ShowTwoWindowsOverEachOther();
        var before = DrawAndRead();

        Assert.True(Down(Key.Tab));
        ShowTwoWindowsOverEachOther();
        var focused = DrawAndRead();
        Assert.True(Down(Key.Tab));
        ShowTwoWindowsOverEachOther();
        Assert.True(Down(Key.Tab));
        ShowTwoWindowsOverEachOther();
        var moved = DrawAndRead();

        Assert.True(IsColor(before, OnTheTitleOfTheWindowOver, UiColors.BackgroundRaised));
        Assert.True(IsColor(focused, OnTheTitleOfTheWindowOver, UiColors.BackgroundPanel));
        Assert.True(IsColor(moved, OnTheTitleOfTheWindowOver, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAWindowTooLowForItsWidgets_WhenOneTakesFocus_ThenItIsScrolledIntoTheWindow()
    {
        InitializeOrSkip();
        _ = ShowLowWindow();
        _ = ShowLowWindow();
        Assert.True(Down(Key.Tab));
        _ = ShowLowWindow();
        Assert.True(Down(Key.Tab));
        _ = ShowLowWindow();

        Assert.True(Down(Key.Tab));
        _ = ShowLowWindow();
        Assert.True(Down(Key.Tab));
        _ = ShowLowWindow();
        _ = ShowLowWindow();
        Assert.Equal(2, ClickInTheLowWindow(OnTheLastRowOfTheLowWindow));

        StartFocusInTheLowWindow();
        Assert.False(Down(Key.LeftShift));
        Assert.True(Down(Key.Tab));
        _ = ShowLowWindow();
        _ = ShowLowWindow();
        Assert.Equal(ManyButtons - 1, ClickInTheLowWindow(OnTheLastRowOfTheLowWindow));

        StartFocusInTheLowWindow();
        _ = ShowLowWindow();
        Assert.Equal(ManyButtons - 1, ClickInTheLowWindow(OnTheLastRowOfTheLowWindow));

        StartFocusInTheLowWindow();
        Assert.True(Down(Key.Tab));
        _ = ShowLowWindow();
        _ = ShowLowWindow();
        Assert.Equal(0, ClickInTheLowWindow(OnTheFirstRowOfTheLowWindow));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAButton_WhenItIsFocused_ThenItHasAnAccentOutlineTwoPixelsWideOnePixelOutsideOfIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowButtons(FewButtons);
        _ = ShowButtons(FewButtons);
        var before = DrawAndRead();

        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        var focused = DrawAndRead();
        Assert.True(Down(Key.Escape));
        _ = ShowButtons(FewButtons);
        var after = DrawAndRead();

        Assert.True(IsColor(before, OnTheOutlinesOuterPixel, UiColors.BackgroundPanel));
        Assert.True(IsColor(before, OnTheOutlinesInnerPixel, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, LeftOfTheOutline, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, OnTheOutlinesOuterPixel, UiColors.Accent));
        Assert.True(IsColor(focused, OnTheOutlinesInnerPixel, UiColors.Accent));
        Assert.True(IsColor(focused, BetweenTheOutlineAndTheWidget, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, OnTheWidgetsBorder, UiColors.BorderStrong));
        Assert.True(IsColor(focused, AboveTheOutline, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, OnTheOutlinesTopPixel, UiColors.Accent));
        Assert.True(IsColor(focused, OnTheOutlinesLowerTopPixel, UiColors.Accent));
        Assert.True(IsColor(focused, UnderTheOutlinesTop, UiColors.BackgroundPanel));
        Assert.True(IsColor(after, OnTheOutlinesOuterPixel, UiColors.BackgroundPanel));
        Assert.True(IsColor(after, OnTheOutlinesInnerPixel, UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAFocusedButton_WhenFocusMovesToTheNext_ThenTheFirstHasNoOutline()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);

        Assert.True(Down(Key.Tab));
        _ = ShowButtons(FewButtons);
        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheOutlinesOuterPixel, UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, OnTheOutlinesInnerPixel, UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAFocusedCheckbox_WhenItIsDrawnOffAndOn_ThenItHasAnOutlineAroundItsBox()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var isOn = false;
        _ = ShowCheckbox(ref isOn);
        Assert.True(Down(Key.Tab));
        _ = ShowCheckbox(ref isOn);
        Assert.True(Down(Key.Tab));
        _ = ShowCheckbox(ref isOn);
        var off = DrawAndRead();

        isOn = true;
        _ = ShowCheckbox(ref isOn);
        var on = DrawAndRead();

        Assert.True(IsColor(off, LeftOfTheOutline, UiColors.BackgroundPanel));
        Assert.True(IsColor(off, OnTheOutlinesOuterPixel, UiColors.Accent));
        Assert.True(IsColor(off, OnTheOutlinesInnerPixel, UiColors.Accent));
        Assert.True(IsColor(off, BetweenTheOutlineAndTheWidget, UiColors.BackgroundPanel));
        Assert.True(IsColor(off, OnTheWidgetsBorder, UiColors.BorderStrong));
        Assert.True(IsColor(on, OnTheOutlinesOuterPixel, UiColors.Accent));
        Assert.True(IsColor(on, OnTheOutlinesInnerPixel, UiColors.Accent));
        Assert.True(IsColor(on, BetweenTheOutlineAndTheWidget, UiColors.BackgroundPanel));
        Assert.True(IsColor(on, OnTheWidgetsBorder, UiColors.Accent));
        Assert.True(IsColor(on, AboveTheBoxesOutline, UiColors.BackgroundPanel));
        Assert.True(IsColor(on, OnTheBoxesOutlinesTopPixel, UiColors.Accent));
        Assert.True(IsColor(on, OnTheBoxesOutlinesLowerTopPixel, UiColors.Accent));
        Assert.True(IsColor(on, UnderTheBoxesOutlinesTop, UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAFocusedDropdown_WhenItIsDrawn_ThenItHasAnOutlineAroundItsButton()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        FocusTheDropdown();

        _ = ShowDropdown();
        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheOutlinesOuterPixel, UiColors.Accent));
        Assert.True(IsColor(pixels, OnTheOutlinesInnerPixel, UiColors.Accent));
        Assert.True(IsColor(pixels, BetweenTheOutlineAndTheWidget, UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, RightOfTheDropdown, UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, OnTheOutlineRightOfTheDropdown, UiColors.Accent));
        Assert.True(IsColor(pixels, OnTheOutlinesLastPixelRightOfTheDropdown, UiColors.Accent));
        Assert.True(IsColor(pixels, RightOfTheDropdownsOutline, UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAFocusedHeader_WhenItIsDrawn_ThenItHasAnOutlineInsideOfIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        FocusTheHeader();

        _ = ShowHeader();
        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, LeftOfTheHeader, UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, OnTheHeadersOuterPixel, UiColors.Accent));
        Assert.True(IsColor(pixels, OnTheHeadersSecondPixel, UiColors.Accent));
        Assert.True(IsColor(pixels, InsideTheHeadersOutline, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAFocusedWidget_WhenFocusMovesAndKeysPress_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        FocusTheFirstButton(FewButtons);
        _ = PressFocused();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            _ = Down(Key.Tab);
            _ = Down(Key.Enter);
            _ = Down(Key.RightArrow);
            _ = ShowWindowIfItsOpen();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static bool Down(Key key)
    {
        return Send(InputEventType.KeyDown, key);
    }

    private static bool Repeat(Key key)
    {
        return Send(InputEventType.KeyRepeat, key);
    }

    private static bool Up(Key key)
    {
        return Send(InputEventType.KeyUp, key);
    }

    private static bool Send(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static void Click(Vector2 position)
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
        var release = press with { Type = InputEventType.MouseButtonUp };
        _ = Ui.HandleEvent(move);
        _ = Ui.HandleEvent(press);
        _ = Ui.HandleEvent(release);
    }

    private static void FocusTheFirstButton(int buttonCount)
    {
        _ = ShowButtons(buttonCount);
        Assert.True(Down(Key.Tab));
        Assert.Equal(NoButton, ShowButtons(buttonCount));
        Assert.True(Down(Key.Tab));
        Assert.Equal(NoButton, ShowButtons(buttonCount));
    }

    private static void FocusTheHeader()
    {
        _ = ShowHeader();
        Assert.True(Down(Key.Tab));
        _ = ShowHeader();
        Assert.True(Down(Key.Tab));
        Assert.False(ShowHeader());
    }

    private static void FocusTheDropdown()
    {
        _ = ShowDropdown();
        Assert.True(Down(Key.Tab));
        _ = ShowDropdown();
        Assert.True(Down(Key.Tab));
        Assert.False(ShowDropdown());
    }

    private static void StartFocusWith(Key key)
    {
        _ = ShowButtons(FewButtons);
        Assert.True(Down(key));
        Assert.Equal(NoButton, ShowButtons(FewButtons));
    }

    private static void StartFocusInTheLowWindow()
    {
        _ = ShowLowWindow();
        Assert.False(Up(Key.LeftShift));
        Assert.True(Down(Key.Tab));
        _ = ShowLowWindow();
    }

    private static int PressFocused()
    {
        Assert.True(Down(Key.Enter));
        return ShowButtons(FewButtons);
    }

    private static int ClickInTheLowWindow(Vector2 position)
    {
        Click(position);
        return ShowLowWindow();
    }

    private static int ShowButtons(int count)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var clicked = ShowButtons(0, count);
        StudioUi.EndWindow();
        return clicked;
    }

    private static int ShowButtons(int first, int count)
    {
        var clicked = NoButton;
        for (var index = first; index < first + count; index++)
        {
            if (StudioUi.Button(Labels[index]))
            {
                clicked = index;
            }
        }

        return clicked;
    }

    private static int ShowLowWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, LowWindowOptions));
        var clicked = ShowButtons(0, ManyButtons);
        StudioUi.EndWindow();
        return clicked;
    }

    private static int ShowTwoWindows()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var clickedInFirst = ShowButtons(0, FirstButtonOfTheSecondWindow);
        StudioUi.EndWindow();
        Assert.True(StudioUi.BeginWindow("Second"u8, SecondWindowOptions));
        var clickedInSecond = ShowButtons(FirstButtonOfTheSecondWindow, 2);
        StudioUi.EndWindow();
        return clickedInFirst == NoButton ? clickedInSecond : clickedInFirst;
    }

    private static void ShowTwoWindowsOverEachOther()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Under"u8, UnderWindowOptions));
        _ = StudioUi.Button("A"u8);
        StudioUi.EndWindow();
        Assert.True(StudioUi.BeginWindow("Over"u8, OverWindowOptions));
        _ = StudioUi.Button("B"u8);
        StudioUi.EndWindow();
    }

    private static int ShowButtonsAroundText()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var clicked = ShowButtons(0, 1);
        StudioUi.Text("Hello"u8);
        StudioUi.Separator();
        if (StudioUi.Button(Labels[1]))
        {
            clicked = 1;
        }

        StudioUi.EndWindow();
        return clicked;
    }

    private static void ShowNoWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
    }

    private static bool ShowWindowIfItsOpen()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        var isOpen = StudioUi.BeginWindow("Test"u8, WindowOptions);
        if (isOpen)
        {
            _ = ShowButtons(0, FewButtons);
            StudioUi.EndWindow();
        }

        return isOpen;
    }

    private static bool ShowCheckbox(ref bool isOn)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = StudioUi.Checkbox("On"u8, ref isOn);
        StudioUi.EndWindow();
        return isChanged;
    }

    private static bool ShowHeader()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = StudioUiTestFrame.ShowCollapsedPanel("More"u8);
        StudioUi.EndWindow();
        return isOpen;
    }

    private static bool ShowHeaderWithAButton(out bool isButtonClicked)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = StudioUi.BeginPanel("More"u8, StudioUiTestFrame.CollapsedPanel);
        isButtonClicked = false;
        if (isOpen)
        {
            isButtonClicked = StudioUi.Button("Go"u8);
            StudioUi.EndPanel();
        }

        StudioUi.EndWindow();
        return isOpen;
    }

    private static bool ShowDropdown()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = ShowOptions();
        StudioUi.EndWindow();
        return isOpen;
    }

    private static bool ShowDropdownAndAButton()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = ShowOptions();
        _ = StudioUi.Button("Go"u8);
        StudioUi.EndWindow();
        return isOpen;
    }

    private static bool ShowOptions()
    {
        if (!StudioUi.BeginDropdown("Count"u8, "One"u8))
        {
            return false;
        }

        _ = StudioUi.DropdownOption("One"u8, true);
        _ = StudioUi.DropdownOption("Two"u8, false);
        StudioUi.EndDropdown();
        return true;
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
