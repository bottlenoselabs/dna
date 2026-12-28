// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiDropdownTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int ManyOptions = 20;
    private const int WindowsInAFrame = 63;
    private const int LowScreenHeight = 64;
    private const int ValueLeft = 30;
    private const int ValueRight = 122;
    private const int ArrowLeft = 126;
    private const int ValueTop = 56;
    private const int ValueBottom = 68;

    private static readonly EditorUiWindowOptions WindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly EditorUiWindowOptions LowWindowOptions = new() { Position = new Vector2(10, 150) };
    private static readonly EditorUiWindowOptions RightWindowOptions = new() { Position = new Vector2(100, 10) };
    private static readonly EditorUiWindowOptions MiddleWindowOptions = new() { Position = new Vector2(10, 100) };
    private static readonly EditorUiWindowOptions HighWindowOptions = new() { Position = new Vector2(10, -4) };
    private static readonly byte[] WiderThanTheScreen = Encoding.UTF8.GetBytes(new string('W', 60));
    private static readonly byte[][] Names = ["One"u8.ToArray(), "Two"u8.ToArray(), "Three"u8.ToArray()];
    private static readonly byte[][] ManyNames = [.. Enumerable.Range(0, ManyOptions).Select(index => Encoding.UTF8.GetBytes($"Row {index}"))];
    private static readonly byte[] LongName = Encoding.UTF8.GetBytes(new string('W', 16));
    private static readonly Vector2 OnTheDropdown = new(60, 62);
    private static readonly Vector2 OnTheDropdownsArrow = new(128, 60);
    private static readonly Vector2 BesideTheDropdownsArrow = new(130, 58);
    private static readonly Vector2 OnTheFirstOption = new(100, 93);
    private static readonly Vector2 OnTheSecondOption = new(100, 117);
    private static readonly Vector2 OnTheThirdOption = new(100, 141);
    private static readonly Vector2 OnTheSecondOptionsMark = new(44, 117);
    private static readonly Vector2 OnTheFirstOptionsMark = new(44, 93);
    private static readonly Vector2 InTheListBesideItsOptions = new(24, 79);
    private static readonly Vector2 Outside = new(200, 200);
    private static readonly Vector2 OnTheButtonBesideTheDropdown = new(200, 62);
    private static readonly Vector2 OnTheTopOfTheButtonUnderTheDropdown = new(35, 78);
    private static readonly Vector2 OnTheOtherWindowUnderTheList = new(120, 120);
    private static readonly Vector2 OnTheOtherWindowsButtonUnderTheList = new(120, 140);
    private static readonly Vector2 OnTheFirstOptionAboveTheLowWindow = new(100, 123);
    private static readonly Vector2 RightOfTheDropdown = new(200, 93);
    private static readonly Vector2 LeftOfTheRightWindow = new(40, 117);
    private static readonly Vector2 OnTheListLeftOfTheOtherWindow = new(95, 141);
    private static readonly Vector2 OnTheLastRowOfATallList = new(60, 235);
    private static readonly Vector2 InsideTheFirstWindowWithoutAPosition = new(20, 20);
    private static readonly Vector2 UnderTheDropdown = new(60, 75);
    private static readonly Vector2 OnTheListsBorder = new(60, 76);
    private static readonly Vector2 InsideTheListsBorder = new(60, 77);
    private static readonly Vector2 AtTheTopOfTheSecondOption = new(100, 105);
    private static readonly Vector2 AtTheBottomOfTheSecondOption = new(100, 128);
    private static readonly Vector2 AtTheRightOfTheSecondOption = new(134, 117);
    private static readonly Vector2 RightOfTheList = new(146, 117);
    private static readonly Vector2 UnderTheMiddleWindow = new(95, 200);
    private static readonly Vector2 AboveTheMiddleWindow = new(95, 80);
    private static readonly Vector2 OnTheOnlyRowOfAListWithoutRoom = new(100, 7);
    private static readonly Vector2 OnTheScrollbarBesideTheFirstOption = new(136, 93);
    private static readonly Vector2 InTheListsPaddingOverItsOptions = new(60, 80);
    private static readonly Vector2 OnTheFirstRowUnderTheListsPadding = new(60, 82);
    private static readonly Vector2 AtTheLeftOfAListWiderThanTheScreen = new(10, 117);

    private static Vector2 _mousePosition;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public EditorUiDropdownTests()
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
    public void GivenAClosedList_WhenItsDropdownIsClickedTwice_ThenItOpensAndCloses()
    {
        InitializeOrSkip();
        var current = 0;
        _ = ShowDropdown(ref current);

        Assert.False(ShowDropdown(ref current));
        Click(OnTheDropdown);
        Assert.True(ShowDropdown(ref current));
        Assert.True(ShowDropdown(ref current));
        Click(OnTheDropdown);
        Assert.False(ShowDropdown(ref current));
        Assert.False(ShowDropdown(ref current));
        Assert.Equal(0, current);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenAnOptionIsClicked_ThenItIsChosenAndTheListCloses()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);

        Click(OnTheSecondOption);
        Assert.True(ShowDropdown(ref current));
        Assert.Equal(1, current);
        Assert.False(Move(OnTheSecondOption));
        Assert.False(ShowDropdown(ref current));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenItsDropdownIsPressed_ThenItClosesOnceTheMouseIsReleased()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);

        _ = Move(OnTheDropdown);
        Press();
        Assert.True(ShowDropdown(ref current));
        Release();
        Assert.False(ShowDropdown(ref current));
        Assert.False(ShowDropdown(ref current));
    }

    [Fact]
    public void GivenAnOpenList_WhenAnOptionIsPressedAndTheMouseIsReleasedOnAnother_ThenNoneIsChosen()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);

        _ = Move(OnTheSecondOption);
        Press();
        Assert.True(ShowDropdown(ref current));
        _ = Move(OnTheThirdOption);
        Release();
        Assert.True(ShowDropdown(ref current));
        Assert.True(ShowDropdown(ref current));
        Assert.Equal(0, current);
    }

    [Theory]
    [InlineData(200, 200)]
    [InlineData(50, 24)]
    public void GivenAnOpenList_WhenTheMouseIsPressedOutsideOfIt_ThenItCloses(float x, float y)
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);

        _ = Move(new Vector2(x, y));
        Press();

        Assert.False(ShowDropdown(ref current));
        Assert.Equal(0, current);
    }

    [Fact]
    public void GivenAnOpenList_WhenItIsClickedBesideItsOptions_ThenItStaysOpen()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);

        Click(InTheListBesideItsOptions);

        Assert.True(ShowDropdown(ref current));
        Assert.True(ShowDropdown(ref current));
        Assert.Equal(0, current);
    }

    [Fact]
    public void GivenAnOpenList_WhenEscapeIsPressed_ThenItClosesAndOnlyThatEscapeIsTheUis()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);
        var escape = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.Escape,
            MousePosition = Outside
        };
        var enter = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.Enter,
            MousePosition = Outside
        };

        Assert.False(Ui.HandleEvent(enter));
        Assert.True(ShowDropdown(ref current));
        Assert.True(Ui.HandleEvent(escape));
        Assert.False(Move(OnTheThirdOption));
        Assert.False(ShowDropdown(ref current));
        Assert.False(Ui.HandleEvent(escape));
        Assert.Equal(0, current);
    }

    [Fact]
    public void GivenAnOpenList_WhenItsDropdownIsNotShown_ThenItCloses()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);

        ShowWindowWithoutTheDropdown();

        Assert.False(ShowDropdown(ref current));
    }

    [Fact]
    public void GivenAnOpenList_WhenAnotherDropdownIsClicked_ThenThatOneOpensAndTheFirstCloses()
    {
        InitializeOrSkip();
        _ = ShowTwoDropdowns(out _, out _);
        _ = ShowTwoDropdowns(out _, out _);
        Click(OnTheDropdown);
        Assert.True(ShowTwoDropdowns(out var isSecondOpen, out _));
        Assert.False(isSecondOpen);

        Click(OnTheButtonBesideTheDropdown);

        Assert.False(ShowTwoDropdowns(out isSecondOpen, out _));
        Assert.True(isSecondOpen);
        Assert.False(ShowTwoDropdowns(out isSecondOpen, out _));
        Assert.True(isSecondOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenAnotherDropdownIsClicked_ThenThatOneHasItsOwnList()
    {
        InitializeOrSkip();
        _ = ShowTwoDropdowns(out _, out _);
        _ = ShowTwoDropdowns(out _, out _);
        Click(OnTheButtonBesideTheDropdown);
        _ = ShowTwoDropdowns(out _, out _);
        _ = ShowTwoDropdowns(out var isSecondOpen, out _);
        Assert.True(isSecondOpen);

        Click(OnTheDropdown);
        Assert.True(ShowTwoDropdowns(out isSecondOpen, out _));
        Assert.False(isSecondOpen);
        Assert.True(ShowTwoDropdowns(out _, out _));
        Click(OnTheFirstOption);

        Assert.True(ShowTwoDropdowns(out _, out var isFirstChosen));
        Assert.True(isFirstChosen);
    }

    [Fact]
    public void GivenAnOpenList_WhenAnotherDropdownIsClicked_ThenItsListIsNotDrawnWhileItIsMeasured()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowTwoDropdowns(out _, out _);
        _ = ShowTwoDropdowns(out _, out _);
        Click(OnTheButtonBesideTheDropdown);
        _ = ShowTwoDropdowns(out _, out _);
        _ = ShowTwoDropdowns(out _, out _);

        Click(OnTheDropdown);
        Assert.True(ShowTwoDropdowns(out _, out _));
        var measured = DrawAndRead();
        Assert.True(ShowTwoDropdowns(out _, out _));
        var open = DrawAndRead();

        Assert.True(IsColor(measured, OnTheFirstOption, default));
        Assert.True(IsColor(open, OnTheFirstOption, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenADropdown_WhenItsListOpensAndCloses_ThenTheUiSaysThatTheMouseIsOnItOnlyWhileOpen()
    {
        InitializeOrSkip();
        var current = 0;
        _ = ShowDropdown(ref current);
        _ = ShowDropdown(ref current);

        Assert.False(Move(OnTheThirdOption));
        OpenDropdown(ref current);
        Assert.True(Move(OnTheThirdOption));
        Click(OnTheDropdown);
        _ = ShowDropdown(ref current);
        Assert.False(Move(OnTheThirdOption));
    }

    [Fact]
    public void GivenAnOpenListOverAWindow_WhenTheListIsClicked_ThenTheButtonUnderItIsNotClicked()
    {
        InitializeOrSkip();
        var current = 0;
        _ = ShowDropdownOverAWindow(ref current, out _);
        _ = ShowDropdownOverAWindow(ref current, out _);
        Click(OnTheOtherWindowsButtonUnderTheList);
        Assert.False(ShowDropdownOverAWindow(ref current, out var isButtonClicked));
        Assert.True(isButtonClicked);

        Click(OnTheDropdown);
        _ = ShowDropdownOverAWindow(ref current, out _);
        _ = ShowDropdownOverAWindow(ref current, out _);
        Click(OnTheOtherWindowsButtonUnderTheList);

        Assert.True(ShowDropdownOverAWindow(ref current, out isButtonClicked));
        Assert.False(isButtonClicked);
        Assert.Equal(2, current);
    }

    [Fact]
    public void GivenTwoWindows_WhenAListOpens_ThenItIsDrawnOverBothAndOutsideOfItsOwn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 0;
        _ = ShowDropdownOverAWindow(ref current, out _);
        _ = ShowDropdownOverAWindow(ref current, out _);
        var closed = DrawAndRead();

        Click(OnTheDropdown);
        _ = ShowDropdownOverAWindow(ref current, out _);
        var measured = DrawAndRead();
        _ = ShowDropdownOverAWindow(ref current, out _);
        var open = DrawAndRead();

        Assert.True(IsColor(closed, OnTheOtherWindowUnderTheList, UiColors.BackgroundPanel));
        Assert.True(IsColor(measured, OnTheOtherWindowUnderTheList, UiColors.BackgroundPanel));
        Assert.True(IsColor(open, OnTheOtherWindowUnderTheList, UiColors.BackgroundRaised));
        Assert.True(IsColor(closed, OnTheListLeftOfTheOtherWindow, default));
        Assert.True(IsColor(open, OnTheListLeftOfTheOtherWindow, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAButtonUnderADropdown_WhenTheListOpens_ThenItIsDrawnOverTheButton()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 0;
        _ = ShowDropdownWithAButtonUnderIt(ref current);
        _ = ShowDropdownWithAButtonUnderIt(ref current);
        var closed = DrawAndRead();

        Click(OnTheDropdown);
        _ = ShowDropdownWithAButtonUnderIt(ref current);
        _ = ShowDropdownWithAButtonUnderIt(ref current);
        var open = DrawAndRead();

        Assert.True(IsColor(closed, OnTheTopOfTheButtonUnderTheDropdown, UiColors.BorderStrong));
        Assert.True(IsColor(open, OnTheTopOfTheButtonUnderTheDropdown, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAButtonAfterAnOpenList_WhenItsPlaceInTheWindowIsClicked_ThenTheButtonIsClicked()
    {
        InitializeOrSkip();
        var current = 0;
        _ = ShowDropdownWithAButtonBesideIt(ref current, out _);
        _ = ShowDropdownWithAButtonBesideIt(ref current, out _);
        Click(OnTheDropdown);
        _ = ShowDropdownWithAButtonBesideIt(ref current, out _);
        Assert.True(ShowDropdownWithAButtonBesideIt(ref current, out _));

        Click(OnTheButtonBesideTheDropdown);

        _ = ShowDropdownWithAButtonBesideIt(ref current, out var isButtonClicked);
        Assert.True(isButtonClicked);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenItIsDrawn_ThenTheCurrentOptionHasACheckMark()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 1;
        OpenDropdown(ref current);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheSecondOptionsMark, UiColors.Text));
        Assert.True(IsColor(pixels, OnTheFirstOptionsMark, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAnOpenList_WhenTheMouseIsOnAnOption_ThenThatOptionIsFilledWithTheAccent()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 1;
        OpenDropdown(ref current);

        _ = Move(OnTheSecondOption);
        _ = ShowDropdown(ref current);
        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheSecondOption, UiColors.Accent));
        Assert.True(IsColor(pixels, OnTheSecondOptionsMark, UiColors.OnAccent));
        Assert.True(IsColor(pixels, OnTheFirstOption, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, OnTheThirdOption, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, AtTheTopOfTheSecondOption, UiColors.Accent));
        Assert.True(IsColor(pixels, AtTheTopOfTheSecondOption - Vector2.UnitY, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, AtTheBottomOfTheSecondOption, UiColors.Accent));
        Assert.True(IsColor(pixels, AtTheBottomOfTheSecondOption + Vector2.UnitY, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, AtTheRightOfTheSecondOption, UiColors.Accent));
    }

    [Fact]
    public void WhenADropdownIsDrawn_ThenItHasItsValueAndAnArrowDown()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowDropdownWithValue("One"u8);
        _ = ShowDropdownWithValue("One"u8);
        var withValue = DrawAndRead();
        _ = ShowDropdownWithValue(default);
        var withoutValue = DrawAndRead();

        Assert.True(CountTextPixels(withValue, ValueLeft, ValueRight) > 0);
        Assert.Equal(0, CountTextPixels(withoutValue, ValueLeft, ValueRight));
        Assert.True(IsInk(withValue, OnTheDropdownsArrow));
        Assert.False(IsInk(withValue, BesideTheDropdownsArrow));
    }

    [Fact]
    public void GivenALongValue_WhenADropdownIsDrawn_ThenTheValueStopsBeforeTheArrow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowDropdownWithValue(LongName);
        _ = ShowDropdownWithValue(LongName);

        var pixels = DrawAndRead();

        Assert.True(CountTextPixels(pixels, ValueRight - 12, ValueRight) > 0);
        Assert.Equal(0, CountTextPixels(pixels, ValueRight, ArrowLeft));
        Assert.True(IsInk(pixels, OnTheDropdownsArrow));
    }

    [Fact]
    public void GivenAnOpenListThatDoesNotFitUnderItsDropdown_WhenItIsDrawn_ThenItIsAboveTheDropdown()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 2;
        _ = ShowDropdown(ref current, LowWindowOptions);
        _ = ShowDropdown(ref current, LowWindowOptions);
        Click(OnTheDropdown + (LowWindowOptions.Position - WindowOptions.Position));
        _ = ShowDropdown(ref current, LowWindowOptions);
        _ = ShowDropdown(ref current, LowWindowOptions);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheFirstOptionAboveTheLowWindow, UiColors.BackgroundRaised));
        Click(OnTheFirstOptionAboveTheLowWindow);
        Assert.True(ShowDropdown(ref current, LowWindowOptions));
        Assert.Equal(0, current);
    }

    [Fact]
    public void GivenAnOpenListThatFitsButHasMoreRoomAbove_WhenItIsDrawn_ThenItIsUnderItsDropdown()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 0;
        _ = ShowDropdown(ref current, MiddleWindowOptions);
        _ = ShowDropdown(ref current, MiddleWindowOptions);
        Click(OnTheDropdown + (MiddleWindowOptions.Position - WindowOptions.Position));
        _ = ShowDropdown(ref current, MiddleWindowOptions);
        _ = ShowDropdown(ref current, MiddleWindowOptions);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, UnderTheMiddleWindow, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, AboveTheMiddleWindow, default));
    }

    [Fact]
    public void GivenAnOpenListWithoutRoom_WhenItsOnlyRowIsClicked_ThenThatOptionIsChosen()
    {
        InitializeOrSkip();
        var current = 2;
        _ = ShowDropdownOnALowScreen(ref current);
        _ = ShowDropdownOnALowScreen(ref current);
        Click(OnTheDropdown + (HighWindowOptions.Position - WindowOptions.Position));
        _ = ShowDropdownOnALowScreen(ref current);
        _ = ShowDropdownOnALowScreen(ref current);

        Click(OnTheOnlyRowOfAListWithoutRoom);

        Assert.True(ShowDropdownOnALowScreen(ref current));
        Assert.Equal(0, current);
    }

    [Fact]
    public void GivenAnOpenListWiderThanTheScreen_WhenItIsDrawn_ThenItStartsAtTheScreensLeft()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowDropdownWithALongOption(WindowOptions, WiderThanTheScreen);
        ShowDropdownWithALongOption(WindowOptions, WiderThanTheScreen);
        Click(OnTheDropdown);
        ShowDropdownWithALongOption(WindowOptions, WiderThanTheScreen);
        ShowDropdownWithALongOption(WindowOptions, WiderThanTheScreen);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, AtTheLeftOfAListWiderThanTheScreen, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(1, AtTheLeftOfAListWiderThanTheScreen.Y), default));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALongOption_WhenTheListOpens_ThenItIsAsWideAsThatOption()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowDropdownWithALongOption(WindowOptions, LongName);
        ShowDropdownWithALongOption(WindowOptions, LongName);

        Click(OnTheDropdown);
        ShowDropdownWithALongOption(WindowOptions, LongName);
        var measured = DrawAndRead();
        ShowDropdownWithALongOption(WindowOptions, LongName);
        var open = DrawAndRead();

        Assert.True(IsColor(measured, RightOfTheDropdown, default));
        Assert.True(IsColor(measured, OnTheFirstOption, default));
        Assert.True(IsColor(open, RightOfTheDropdown, UiColors.BackgroundRaised));
        Assert.True(IsColor(open, OnTheFirstOption, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAnOpenList_WhenItIsDrawn_ThenItIsTwoPixelsUnderItsDropdownAndAsWide()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);

        var pixels = DrawAndRead();

        Assert.True(IsDarker(pixels, UnderTheDropdown, UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, OnTheListsBorder, UiColors.BorderStrong));
        Assert.True(IsColor(pixels, InsideTheListsBorder, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, AtTheRightOfTheSecondOption, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, RightOfTheList, default));
    }

    [Fact]
    public void GivenAnOpenListAtTheScreensRight_WhenItIsDrawn_ThenItStaysOnTheScreen()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowDropdownWithALongOption(RightWindowOptions, LongName);
        ShowDropdownWithALongOption(RightWindowOptions, LongName);
        Click(OnTheDropdown + (RightWindowOptions.Position - WindowOptions.Position));
        ShowDropdownWithALongOption(RightWindowOptions, LongName);
        ShowDropdownWithALongOption(RightWindowOptions, LongName);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, LeftOfTheRightWindow, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(Size - 2, OnTheFirstOption.Y), default));
    }

    [Fact]
    public void GivenAnOpenListTallerThanTheScreen_WhenTheWheelTurns_ThenItScrolls()
    {
        InitializeOrSkip();
        var current = 0;
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);
        Click(OnTheDropdown);
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);

        _ = Move(OnTheFirstOption);
        Turn(-1);
        Assert.True(ShowManyOptions(ref current));
        Click(OnTheFirstOption);

        Assert.True(ShowManyOptions(ref current));
        Assert.Equal(2, current);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenListTallerThanTheScreen_WhenItIsScrolledToItsEnd_ThenItsLastOptionIsAtItsBottom()
    {
        InitializeOrSkip();
        var current = 0;
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);
        Click(OnTheDropdown);
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);

        _ = Move(OnTheLastRowOfATallList);
        Turn(-100);
        Assert.True(ShowManyOptions(ref current));
        Click(OnTheLastRowOfATallList);

        Assert.True(ShowManyOptions(ref current));
        Assert.Equal(ManyOptions - 1, current);
    }

    [Fact]
    public void GivenAnOpenListTallerThanTheScreen_WhenTheMouseIsOnAnOption_ThenTheOptionStopsBeforeTheScrollbar()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 0;
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);
        Click(OnTheDropdown);
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);

        _ = Move(new Vector2(60, OnTheFirstOption.Y));
        _ = ShowManyOptions(ref current);
        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheFirstOption, UiColors.Accent));
        Assert.True(IsColor(pixels, OnTheScrollbarBesideTheFirstOption, UiColors.BorderStrong));
    }

    [Fact]
    public void GivenAnOpenListTallerThanTheScreen_WhenAnOptionIsScrolledToItsEdge_ThenItIsCutOffAtThePadding()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 0;
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);
        Click(OnTheDropdown);
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);

        _ = Move(new Vector2(60, OnTheFirstOption.Y));
        Turn(-100);
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);
        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheFirstRowUnderTheListsPadding, UiColors.Accent));
        Assert.True(IsColor(pixels, InTheListsPaddingOverItsOptions, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAnOpenListTallerThanTheScreen_WhenItIsDrawn_ThenItEndsAboveTheScreensBottom()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var current = 0;
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);
        Click(OnTheDropdown);
        _ = ShowManyOptions(ref current);
        _ = ShowManyOptions(ref current);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(OnTheFirstOption.X, Size - 8), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(OnTheFirstOption.X, Size - 2), default));
    }

    [Fact]
    public void GivenNoOpenList_WhenAnOptionIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        Assert.False(EditorUi.DropdownOption("One"u8, false));

        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenADropdownThatIsNotOpen_WhenItIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        Assert.False(EditorUi.BeginDropdown("Count"u8, "One"u8));

        EditorUi.EndDropdown();

        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenADropdownBeginsInsideOfIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        Assert.True(EditorUi.BeginDropdown("Count"u8, "One"u8));

        Assert.False(EditorUi.BeginDropdown("Inner"u8, "One"u8));

        EditorUi.EndDropdown();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenList_WhenItsWindowIsEndedBeforeIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        Assert.True(EditorUi.BeginDropdown("Count"u8, "One"u8));

        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.EndDropdown();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenWindowsBeginMoreTimesInAFrameThanTheUiHolds_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);

        for (var i = 0; i < WindowsInAFrame; i++)
        {
            Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
            EditorUi.EndWindow();
            Assert.Empty(LogMessages.Messages);
        }

        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.EndWindow();


        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.Contains("layers", LogMessages.Messages[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTheFirstWindowWithoutAPosition_WhenItIsDrawn_ThenItStartsSixteenPixelsFromTheCorner()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var options = new EditorUiWindowOptions { Size = new Vector2(60, 60) };
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, options));
        EditorUi.EndWindow();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, InsideTheFirstWindowWithoutAPosition, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(15, 30), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(16, 30), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(46, 15), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(46, 16), UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAnOpenList_WhenItIsShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        var current = 0;
        OpenDropdown(ref current);
        _ = Move(OnTheSecondOption);
        Assert.True(ShowDropdown(ref current));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            _ = ShowDropdown(ref current);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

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

    private static void Click(Vector2 position)
    {
        _ = Move(position);
        Press();
        Release();
    }

    private static void OpenDropdown(ref int current)
    {
        _ = ShowDropdown(ref current);
        _ = ShowDropdown(ref current);
        Click(OnTheDropdown);
        Assert.True(ShowDropdown(ref current));
        Assert.True(ShowDropdown(ref current));
    }

    private static bool ShowDropdown(ref int current)
    {
        return ShowDropdown(ref current, WindowOptions);
    }

    private static bool ShowDropdown(ref int current, in EditorUiWindowOptions options)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, options));
        var isOpen = ShowOptions(ref current, Names);
        EditorUi.EndWindow();
        return isOpen;
    }

    private static bool ShowManyOptions(ref int current)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = ShowOptions(ref current, ManyNames);
        EditorUi.EndWindow();
        return isOpen;
    }

    private static bool ShowOptions(ref int current, byte[][] names)
    {
        if (!EditorUi.BeginDropdown("Count"u8, names[current]))
        {
            return false;
        }

        for (var i = 0; i < names.Length; i++)
        {
            if (EditorUi.DropdownOption(names[i], i == current))
            {
                current = i;
            }
        }

        EditorUi.EndDropdown();
        return true;
    }

    private static bool ShowDropdownWithValue(ReadOnlySpan<byte> value)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = EditorUi.BeginDropdown("Count"u8, value);
        if (isOpen)
        {
            EditorUi.EndDropdown();
        }

        EditorUi.EndWindow();
        return isOpen;
    }

    private static void ShowDropdownWithALongOption(in EditorUiWindowOptions options, byte[] longName)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, options));
        if (EditorUi.BeginDropdown("Count"u8, "One"u8))
        {
            _ = EditorUi.DropdownOption("One"u8, true);
            _ = EditorUi.DropdownOption(longName, false);
            EditorUi.EndDropdown();
        }

        EditorUi.EndWindow();
    }

    private static bool ShowDropdownOnALowScreen(ref int current)
    {
        EditorUiTestFrame.Begin(Size, LowScreenHeight, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, HighWindowOptions));
        var isOpen = ShowOptions(ref current, Names);
        EditorUi.EndWindow();
        return isOpen;
    }

    private static void ShowWindowWithoutTheDropdown()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.Text("Hello"u8);
        EditorUi.EndWindow();
    }

    private static bool ShowTwoDropdowns(out bool isSecondOpen, out bool isFirstChosen)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        isFirstChosen = false;
        var isFirstOpen = EditorUi.BeginDropdown("A"u8, "One"u8);
        if (isFirstOpen)
        {
            isFirstChosen = EditorUi.DropdownOption("One"u8, true);
            EditorUi.EndDropdown();
        }

        EditorUi.SameLine();
        isSecondOpen = EditorUi.BeginDropdown("B"u8, "Two"u8);
        if (isSecondOpen)
        {
            _ = EditorUi.DropdownOption("Two"u8, true);
            EditorUi.EndDropdown();
        }

        EditorUi.EndWindow();
        return isFirstOpen;
    }

    private static bool ShowDropdownOverAWindow(ref int current, out bool isButtonClicked)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = ShowOptions(ref current, Names);
        EditorUi.EndWindow();
        var other = new EditorUiWindowOptions
        {
            Position = new Vector2(100, 90),
            Size = new Vector2(100, 100)
        };
        Assert.True(EditorUi.BeginWindow("Other"u8, other));
        isButtonClicked = EditorUi.Button("Go"u8);
        EditorUi.EndWindow();
        return isOpen;
    }

    private static bool ShowDropdownWithAButtonUnderIt(ref int current)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = ShowOptions(ref current, Names);
        _ = EditorUi.Button("Go"u8);
        EditorUi.EndWindow();
        return isOpen;
    }

    private static bool ShowDropdownWithAButtonBesideIt(ref int current, out bool isButtonClicked)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = ShowOptions(ref current, Names);
        EditorUi.SameLine();
        isButtonClicked = EditorUi.Button("Go"u8);
        EditorUi.EndWindow();
        return isOpen;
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

    private static bool IsDarker(
        uint[] pixels,
        Vector2 position,
        Vector4 color)
    {
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        var isRedDarker = (pixel & 0xFF) < (uint)MathF.Round(color.X * 255);
        var isGreenDarker = ((pixel >> 8) & 0xFF) < (uint)MathF.Round(color.Y * 255);
        var isBlueDarker = ((pixel >> 16) & 0xFF) < (uint)MathF.Round(color.Z * 255);
        return isRedDarker && isGreenDarker && isBlueDarker;
    }

    private static bool IsInk(uint[] pixels, Vector2 position)
    {
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        var color = new Vector4(pixel & 0xFF, (pixel >> 8) & 0xFF, (pixel >> 16) & 0xFF, byte.MaxValue) / byte.MaxValue;
        return Vector4.DistanceSquared(color, UiColors.Text) < Vector4.DistanceSquared(color, UiColors.BackgroundRaised);
    }

    private static int CountTextPixels(
        uint[] pixels,
        int left,
        int right)
    {
        var count = 0;
        for (var y = ValueTop; y < ValueBottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                if (IsInk(pixels, new Vector2(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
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
