// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiArrowKeyTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int NoOption = -1;
    private const int NoButton = -1;
    private const int ManyOptions = 20;
    private const int ListIndex = 0;
    private const int FirstWindowIndex = EditorUi.FixedWindowCount;
    private const int WholeMaximum = 200;
    private const int TallWindowsButtons = 12;
    private const float InATallListsOptions = 60;
    private const float Close = 0.0001f;

    private static readonly EditorUiWindowOptions WindowOptions = new() { Position = new Vector2(10, 10) };

    private static readonly EditorUiWindowOptions LowWindowOptions = new() { Position = new Vector2(10, 100) };

    private static readonly EditorUiWindowOptions SizedWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(120, 100)
    };

    private static readonly byte[][] Names = ["One"u8.ToArray(), "Two"u8.ToArray(), "Three"u8.ToArray()];
    private static readonly byte[][] NamesWithoutTheSecond = ["One"u8.ToArray(), "Three"u8.ToArray()];
    private static readonly byte[][] ManyNames = [.. Enumerable.Range(0, ManyOptions).Select(index => Encoding.UTF8.GetBytes($"Row {index}"))];
    private static readonly Vector2 Outside = new(200, 200);
    private static readonly Vector2 WhereTheWindowStarts = new(10, 10);
    private static readonly Vector2 OnTheFirstOption = new(130, 93);
    private static readonly Vector2 OnTheSecondOption = new(130, 117);
    private static readonly Vector2 OnTheThirdOption = new(130, 141);
    private static readonly Vector2 OnTheFirstRowOfATallList = new(60, 93);
    private static readonly Vector2 OnTheLastRowOfATallList = new(60, 235);
    private static readonly Vector2 LeftOfTheThumbsOutline = new(16, 62);
    private static readonly Vector2 OnTheThumbsOutlinesOuterEdge = new(18, 62);
    private static readonly Vector2 OnTheThumbsOutline = new(19, 62);
    private static readonly Vector2 OnTheThumbsOutlinesInnerEdge = new(20, 62);
    private static readonly Vector2 BetweenTheOutlineAndTheThumb = new(21, 62);
    private static readonly Vector2 OnTheTopOfTheThumbsOutline = new(28, 53);
    private static readonly Vector2 OutsideOfTheThumbsRoundOutline = new(20, 54);
    private static readonly Vector2 UnderTheTopOfTheThumbsOutline = new(28, 55);
    private static readonly Vector2 OnTheWindowsBorderLeftOfTheTitle = new(9, 24);
    private static readonly Vector2 OnTheTitlesFirstPixel = new(10, 24);
    private static readonly Vector2 OnTheTitlesSecondPixel = new(11, 24);
    private static readonly Vector2 InsideTheTitlesOutline = new(12, 24);
    private static readonly Vector2 OnTheTitlesTopPixel = new(100, 10);
    private static readonly Vector2 OnTheTitlesSecondTopPixel = new(100, 11);
    private static readonly Vector2 UnderTheTitlesTopOutline = new(100, 12);
    private static readonly Vector2 AboveTheTitlesBottomOutline = new(100, 35);
    private static readonly Vector2 OnTheTitlesSecondLastPixel = new(100, 36);
    private static readonly Vector2 OnTheTitlesLastPixel = new(100, 37);
    private static readonly Vector2 UnderTheTitle = new(100, 38);
    private static readonly Vector2 InTheTitlesBottomLeftCorner = new(10, 37);
    private static readonly Vector2 OnTheOutlineInTheTitlesRoundCorner = new(12, 12);
    private static readonly Vector2 InTheTitleBeforeItMoves = new(14, 24);
    private static readonly Vector2 InTheTitleAfterItMoves = new(22, 24);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;
    private float _value;
    private float _otherValue;
    private int _whole;
    private int _current;
    private int _chosen = NoOption;
    private bool _isListOpen;
    private bool _isHeaderOpen;

    public EditorUiArrowKeyTests()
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
    public void GivenAFocusedSlider_WhenRightAndLeftArePressed_ThenItMovesByAHundredthOfItsRange()
    {
        InitializeOrSkip();
        _value = 5;
        FocusTheSlider();

        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowSlider(0, 10));
        Assert.Equal(5.1f, _value, Close);
        Assert.False(ShowSlider(0, 10));
        Assert.Equal(5.1f, _value, Close);
        Assert.True(Down(Key.LeftArrow));
        Assert.True(ShowSlider(0, 10));

        Assert.Equal(5, _value, Close);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.LeftShift)]
    [InlineData(Key.RightShift)]
    public void GivenAFocusedSlider_WhenArrowsArePressedWithShift_ThenItMovesByATenthOfItsRange(Key shift)
    {
        InitializeOrSkip();
        _value = 5;
        FocusTheSlider();

        Assert.False(Down(shift));
        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowSlider(0, 10));
        Assert.Equal(6, _value, Close);
        Assert.True(Down(Key.LeftArrow));
        Assert.True(Down(Key.LeftArrow));
        Assert.True(ShowSlider(0, 10));
        Assert.Equal(4, _value, Close);
        Assert.False(Up(shift));
        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowSlider(0, 10));

        Assert.Equal(4.1f, _value, Close);
    }

    [Fact]
    public void GivenAFocusedSlider_WhenEndAndHomeArePressed_ThenItMovesToItsEnds()
    {
        InitializeOrSkip();
        _value = 5;
        FocusTheSlider();

        Assert.True(Down(Key.End));
        Assert.True(ShowSlider(-2, 10));
        Assert.Equal(10, _value);
        Assert.True(Down(Key.End));
        Assert.False(ShowSlider(-2, 10));
        Assert.True(Down(Key.Home));
        Assert.True(ShowSlider(-2, 10));

        Assert.Equal(-2, _value);
    }

    [Fact]
    public void GivenAFocusedSlider_WhenArrowsArePressedPastItsEnds_ThenItStopsThere()
    {
        InitializeOrSkip();
        _value = 9.95f;
        FocusTheSlider();

        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowSlider(0, 10));
        Assert.Equal(10, _value);
        Assert.True(Down(Key.RightArrow));
        Assert.False(ShowSlider(0, 10));
        Assert.Equal(10, _value);
        Assert.True(Down(Key.Home));
        _ = ShowSlider(0, 10);
        Assert.True(Down(Key.LeftArrow));

        Assert.False(ShowSlider(0, 10));
        Assert.Equal(0, _value);
    }

    [Fact]
    public void GivenAFocusedSlider_WhenAnArrowIsHeldOrPressedTwiceInAFrame_ThenItMovesEachTime()
    {
        InitializeOrSkip();
        _value = 5;
        FocusTheSlider();

        Assert.True(Repeat(Key.RightArrow));
        Assert.True(ShowSlider(0, 10));
        Assert.True(Repeat(Key.RightArrow));
        Assert.True(ShowSlider(0, 10));
        Assert.Equal(5.2f, _value, Close);
        Assert.True(Down(Key.RightArrow));
        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowSlider(0, 10));

        Assert.Equal(5.4f, _value, Close);
    }

    [Theory]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.DownArrow)]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    public void GivenAFocusedSlider_WhenAKeyItDoesNotUseIsPressed_ThenTheKeyIsTheUisAndItDoesNotMove(Key key)
    {
        InitializeOrSkip();
        _value = 5;
        FocusTheSlider();

        Assert.True(Down(key));

        Assert.False(ShowSlider(0, 10));
        Assert.Equal(5, _value);
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(5, 1)]
    public void GivenAFocusedSliderWithoutARange_WhenRightAndEndArePressed_ThenItDoesNotMove(float minimum, float maximum)
    {
        InitializeOrSkip();
        _value = 3;
        _ = ShowSlider(minimum, maximum);
        Assert.True(Down(Key.Tab));
        _ = ShowSlider(minimum, maximum);
        Assert.True(Down(Key.Tab));
        _ = ShowSlider(minimum, maximum);

        Assert.True(Down(Key.RightArrow));
        Assert.False(ShowSlider(minimum, maximum));
        Assert.True(Down(Key.End));

        Assert.False(ShowSlider(minimum, maximum));
        Assert.Equal(3, _value);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedWholeSlider_WhenArrowsArePressed_ThenItMovesByOneAndByTenWithShift()
    {
        InitializeOrSkip();
        _whole = 50;
        _ = ShowWholeSlider();
        Assert.True(Down(Key.Tab));
        _ = ShowWholeSlider();
        Assert.True(Down(Key.Tab));
        _ = ShowWholeSlider();

        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowWholeSlider());
        Assert.Equal(51, _whole);
        Assert.False(Down(Key.LeftShift));
        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowWholeSlider());
        Assert.Equal(61, _whole);
        Assert.False(Up(Key.LeftShift));
        Assert.True(Down(Key.LeftArrow));
        Assert.True(ShowWholeSlider());
        Assert.Equal(60, _whole);
        Assert.True(Down(Key.End));
        Assert.True(ShowWholeSlider());
        Assert.Equal(WholeMaximum, _whole);
        Assert.True(Down(Key.Home));
        Assert.True(ShowWholeSlider());

        Assert.Equal(0, _whole);
    }

    [Fact]
    public void GivenTwoSliders_WhenAnArrowAndThenTabArePressedInAFrame_ThenTheSliderThatHadFocusMoves()
    {
        InitializeOrSkip();
        _value = 5;
        _otherValue = 5;
        ShowTwoSliders();
        Assert.True(Down(Key.Tab));
        ShowTwoSliders();
        Assert.True(Down(Key.Tab));
        ShowTwoSliders();

        Assert.True(Down(Key.RightArrow));
        Assert.True(Down(Key.Tab));
        ShowTwoSliders();
        Assert.Equal(5.1f, _value, Close);
        Assert.Equal(5, _otherValue);
        Assert.True(Down(Key.RightArrow));
        ShowTwoSliders();

        Assert.Equal(5.1f, _value, Close);
        Assert.Equal(5.1f, _otherValue, Close);
    }

    [Fact]
    public void GivenTwoSliders_WhenBothGetAnArrowInAFrame_ThenOnlyTheLastMoves()
    {
        InitializeOrSkip();
        _value = 5;
        _otherValue = 5;
        ShowTwoSliders();
        Assert.True(Down(Key.Tab));
        ShowTwoSliders();
        Assert.True(Down(Key.Tab));
        ShowTwoSliders();

        Assert.True(Down(Key.RightArrow));
        Assert.True(Down(Key.Tab));
        Assert.True(Down(Key.RightArrow));
        ShowTwoSliders();

        Assert.Equal(5, _value);
        Assert.Equal(5.1f, _otherValue, Close);
    }

    [Fact]
    public void GivenAFocusedSlider_WhenArrowsArePressed_ThenTheDropdownAndTheHeaderInItsWindowStayClosed()
    {
        InitializeOrSkip();
        _value = 5;
        ShowEveryWidget();
        Assert.True(Down(Key.Tab));
        ShowEveryWidget();
        Assert.True(Down(Key.Tab));
        ShowEveryWidget();

        Assert.True(Down(Key.DownArrow));
        Assert.True(Down(Key.RightArrow));
        ShowEveryWidget();
        ShowEveryWidget();

        Assert.Equal(5.1f, _value, Close);
        Assert.False(_isListOpen);
        Assert.False(_isHeaderOpen);
        Assert.Equal(0, Ui.State.WidgetStates.Count);
    }

    [Fact]
    public void GivenASliderBetweenTwoButtons_WhenTabIsPressed_ThenItStopsOnTheSlider()
    {
        InitializeOrSkip();
        _value = 5;
        _ = ShowButtonsAroundASlider();
        Assert.True(Down(Key.Tab));
        _ = ShowButtonsAroundASlider();
        Assert.True(Down(Key.Tab));
        _ = ShowButtonsAroundASlider();

        Assert.True(Down(Key.Tab));
        _ = ShowButtonsAroundASlider();
        Assert.True(Down(Key.Enter));
        Assert.Equal(NoButton, ShowButtonsAroundASlider());
        Assert.True(Down(Key.Tab));
        _ = ShowButtonsAroundASlider();
        Assert.True(Down(Key.Enter));

        Assert.Equal(1, ShowButtonsAroundASlider());
        Assert.Equal(5, _value);
    }

    [Fact]
    public void GivenASlider_WhenItGetsFocus_ThenItHasAnOutlineTwoPixelsAroundItsThumb()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowSlider(0, 10);
        _ = ShowSlider(0, 10);
        var before = DrawAndRead();

        Assert.True(Down(Key.Tab));
        _ = ShowSlider(0, 10);
        Assert.True(Down(Key.Tab));
        _ = ShowSlider(0, 10);
        var focused = DrawAndRead();

        Assert.True(IsColor(before, OnTheThumbsOutline, UiColors.BackgroundPanel));
        Assert.True(IsColor(before, OnTheTopOfTheThumbsOutline, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, LeftOfTheThumbsOutline, UiColors.BackgroundPanel));
        Assert.False(IsColor(focused, OnTheThumbsOutlinesOuterEdge, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, OnTheThumbsOutline, UiColors.Accent));
        Assert.False(IsColor(focused, OnTheThumbsOutlinesInnerEdge, UiColors.Accent));
        Assert.True(IsColor(focused, BetweenTheOutlineAndTheThumb, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, OnTheTopOfTheThumbsOutline, UiColors.Accent));
        Assert.True(IsColor(focused, UnderTheTopOfTheThumbsOutline, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, OutsideOfTheThumbsRoundOutline, UiColors.BackgroundPanel));
    }

    [Theory]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.RightArrow)]
    [InlineData(Key.Home)]
    [InlineData(Key.End)]
    public void GivenAFocusedDropdown_WhenAnotherKeyAndThenDownArePressed_ThenOnlyDownOpensItsList(Key key)
    {
        InitializeOrSkip();
        FocusTheDropdown();

        Assert.True(Down(key));
        Assert.False(ShowDropdown());
        Assert.True(Down(Key.DownArrow));

        Assert.True(ShowDropdown());
        Assert.True(ShowDropdown());
        Assert.Equal(NoOption, _chosen);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    [InlineData(Key.Space)]
    public void GivenAnOpenList_WhenDownAndThenAKeyThatChoosesArePressed_ThenTheNextOptionIsChosenAndItCloses(Key key)
    {
        InitializeOrSkip();
        FocusTheDropdown();
        OpenTheList();

        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowDropdown());
        Assert.Equal(NoOption, _chosen);
        Assert.True(Down(key));
        Assert.True(ShowDropdown());

        Assert.Equal(1, _chosen);
        Assert.False(ShowDropdown());
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowDropdown());
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.DownArrow)]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    public void GivenAFocusedDropdown_WhenAKeyOpensItsList_ThenTheCurrentOptionIsHighlighted(Key key)
    {
        InitializeOrSkip();
        _current = 2;
        FocusTheDropdown();

        Assert.True(Down(key));
        Assert.True(ShowDropdown());
        Assert.Equal(NoOption, _chosen);
        Assert.True(ShowDropdown());
        Assert.True(Down(Key.Enter));
        Assert.True(ShowDropdown());

        Assert.Equal(2, _chosen);
        Assert.False(ShowDropdown());
    }

    [Fact]
    public void GivenAnOpenList_WhenUpIsPressedPastTheFirstOption_ThenTheHighlightStopsThere()
    {
        InitializeOrSkip();
        _current = 1;
        FocusTheDropdown();
        OpenTheList();

        for (var press = 0; press < Names.Length; press++)
        {
            Assert.True(Down(Key.UpArrow));
            Assert.True(ShowDropdown());
        }

        Assert.Equal(0, Choose());
    }

    [Fact]
    public void GivenAnOpenList_WhenDownIsPressedPastTheLastOption_ThenTheHighlightStopsThere()
    {
        InitializeOrSkip();
        _current = 1;
        FocusTheDropdown();
        OpenTheList();

        for (var press = 0; press < Names.Length; press++)
        {
            Assert.True(Down(Key.DownArrow));
            Assert.True(ShowDropdown());
        }

        Assert.Equal(2, Choose());
    }

    [Fact]
    public void GivenAnOpenList_WhenUpIsPressed_ThenTheOptionBeforeIsHighlighted()
    {
        InitializeOrSkip();
        _current = 2;
        FocusTheDropdown();
        OpenTheList();

        Assert.True(Down(Key.UpArrow));
        Assert.True(ShowDropdown());

        Assert.Equal(1, Choose());
    }

    [Fact]
    public void GivenAnOpenList_WhenEndIsPressed_ThenTheLastOptionIsHighlighted()
    {
        InitializeOrSkip();
        _current = 1;
        FocusTheDropdown();
        OpenTheList();

        Assert.True(Down(Key.End));
        Assert.True(ShowDropdown());

        Assert.Equal(2, Choose());
    }

    [Fact]
    public void GivenAnOpenList_WhenHomeIsPressed_ThenTheFirstOptionIsHighlighted()
    {
        InitializeOrSkip();
        _current = 1;
        FocusTheDropdown();
        OpenTheList();

        Assert.True(Down(Key.Home));
        Assert.True(ShowDropdown());

        Assert.Equal(0, Choose());
    }

    [Fact]
    public void GivenAnOpenList_WhenDownIsPressedTwiceInAFrameAndHeld_ThenTheHighlightMovesOnceAFrame()
    {
        InitializeOrSkip();
        FocusManyOptions();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());

        Assert.True(Down(Key.DownArrow));
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(Repeat(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(Repeat(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(Down(Key.Enter));
        Assert.True(ShowManyOptions());

        Assert.Equal(3, _chosen);
    }

    [Fact]
    public void GivenAMovedHighlight_WhenEscapeClosesTheList_ThenTheValueIsKeptAndTheNextListStartsAtIt()
    {
        InitializeOrSkip();
        FocusTheDropdown();
        OpenTheList();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowDropdown());

        Assert.True(Down(Key.Escape));

        Assert.False(ShowDropdown());
        Assert.Equal(0, _current);
        Assert.Equal(NoOption, _chosen);
        OpenTheList();
        Assert.Equal(0, Choose());
    }

    [Fact]
    public void GivenAnOpenListWithoutACurrentOption_WhenDownIsPressed_ThenTheFirstOptionIsHighlighted()
    {
        InitializeOrSkip();
        _current = NoOption;
        FocusTheDropdown();
        OpenTheList();

        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowDropdown());

        Assert.Equal(0, Choose());
    }

    [Fact]
    public void GivenAnOpenListWithoutACurrentOption_WhenUpIsPressed_ThenTheLastOptionIsHighlighted()
    {
        InitializeOrSkip();
        _current = NoOption;
        FocusTheDropdown();
        OpenTheList();

        Assert.True(Down(Key.UpArrow));
        Assert.True(ShowDropdown());

        Assert.Equal(2, Choose());
    }

    [Fact]
    public void GivenAnOpenListWithoutACurrentOption_WhenEnterIsPressed_ThenItClosesAndNoneIsChosen()
    {
        InitializeOrSkip();
        _current = NoOption;
        FocusTheDropdown();
        OpenTheList();

        Assert.True(Down(Key.Enter));

        Assert.False(ShowDropdown());
        Assert.Equal(NoOption, _chosen);
        Assert.Equal(NoOption, _current);
    }

    [Fact]
    public void GivenAListThatAKeyOpened_WhenAnOptionIsClicked_ThenItIsChosen()
    {
        InitializeOrSkip();
        FocusTheDropdown();
        OpenTheList();

        Click(OnTheThirdOption);
        Assert.True(ShowDropdown());

        Assert.Equal(2, _chosen);
        Assert.False(ShowDropdown());
    }

    [Fact]
    public void GivenAListThatAKeyOpened_WhenTheMouseMovesAndDownIsPressed_ThenTheHighlightFollowsOnlyTheKey()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        FocusTheDropdown();
        OpenTheList();
        var opened = DrawAndRead();

        Move(OnTheThirdOption);
        Assert.True(ShowDropdown());
        var withTheMouseOnTheThird = DrawAndRead();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowDropdown());
        var afterDown = DrawAndRead();

        Assert.True(IsColor(opened, OnTheFirstOption, UiColors.Accent));
        Assert.True(IsColor(opened, OnTheSecondOption, UiColors.BackgroundRaised));
        Assert.True(IsColor(withTheMouseOnTheThird, OnTheFirstOption, UiColors.Accent));
        Assert.True(IsColor(withTheMouseOnTheThird, OnTheThirdOption, UiColors.BackgroundRaised));
        Assert.True(IsColor(afterDown, OnTheFirstOption, UiColors.BackgroundRaised));
        Assert.True(IsColor(afterDown, OnTheSecondOption, UiColors.Accent));
        Assert.True(IsColor(afterDown, OnTheThirdOption, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAListThatTheMouseOpened_WhenTheMouseMoves_ThenTheOptionUnderItIsHighlighted()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowDropdown();
        _ = ShowDropdown();
        Click(new Vector2(60, 62));
        Assert.True(ShowDropdown());
        Assert.True(ShowDropdown());

        Move(OnTheThirdOption);
        Assert.True(ShowDropdown());
        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, OnTheFirstOption, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, OnTheThirdOption, UiColors.Accent));
    }

    [Fact]
    public void GivenATallList_WhenItOpensAtItsLastOption_ThenItScrollsToThatOption()
    {
        InitializeOrSkip();
        _current = ManyOptions - 1;
        FocusManyOptions();

        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());
        _current = 0;
        Click(OnTheLastRowOfATallList);
        Assert.True(ShowManyOptions());

        Assert.Equal(ManyOptions - 1, _chosen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATallListAtItsLastOption_WhenHomeIsPressed_ThenItScrollsToTheFirstOption()
    {
        InitializeOrSkip();
        _current = ManyOptions - 1;
        FocusManyOptions();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());

        Assert.True(Down(Key.Home));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());
        Click(OnTheFirstRowOfATallList);
        Assert.True(ShowManyOptions());

        Assert.Equal(0, _chosen);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(224)]
    [InlineData(245)]
    public void GivenATallList_WhenItOpensAtAMiddleOption_ThenItScrollsUntilThatOptionIsItsLastRow(float insideOfTheLastRow)
    {
        InitializeOrSkip();
        _current = ManyOptions / 2;
        FocusManyOptions();

        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());
        _current = 0;
        Click(new Vector2(InATallListsOptions, insideOfTheLastRow));
        Assert.True(ShowManyOptions());

        Assert.Equal(ManyOptions / 2, _chosen);
    }

    [Theory]
    [InlineData(83)]
    [InlineData(103)]
    public void GivenATallListAtItsLastOption_WhenUpIsPressedOften_ThenItScrollsUntilTheHighlightIsItsFirstRow(float insideOfTheFirstRow)
    {
        InitializeOrSkip();
        _current = ManyOptions - 1;
        FocusManyOptions();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());

        for (var press = 0; press < 7; press++)
        {
            Assert.True(Down(Key.UpArrow));
            Assert.True(ShowManyOptions());
        }

        Assert.True(ShowManyOptions());
        Click(new Vector2(InATallListsOptions, insideOfTheFirstRow));
        Assert.True(ShowManyOptions());

        Assert.Equal(ManyOptions - 8, _chosen);
    }

    [Fact]
    public void GivenAListThatAKeyOpened_WhenTheWheelScrollsItAndAKeyIsPressed_ThenItScrollsBackToTheHighlight()
    {
        InitializeOrSkip();
        FocusManyOptions();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());

        Turn(OnTheFirstRowOfATallList, -1);
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());
        var scrolledByTheWheel = EditorUi.State.Windows[ListIndex].Scroll;
        Assert.True(Down(Key.UpArrow));
        Assert.True(ShowManyOptions());

        Assert.True(scrolledByTheWheel > 0);
        Assert.Equal(0, EditorUi.State.Windows[ListIndex].Scroll);
    }

    [Fact]
    public void GivenAHighlightedOption_WhenItIsNotShownAnymore_ThenItIsForgotten()
    {
        InitializeOrSkip();
        FocusTheDropdown();
        OpenTheList();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowDropdown());

        Assert.True(ShowOptions(NamesWithoutTheSecond));
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowOptions(NamesWithoutTheSecond));
        Assert.True(Down(Key.Enter));
        Assert.True(ShowOptions(NamesWithoutTheSecond));

        Assert.Equal(0, _chosen);
        Assert.False(ShowOptions(NamesWithoutTheSecond));
    }

    [Fact]
    public void GivenAHighlightedOption_WhenTheUiStartsAgain_ThenItIsForgotten()
    {
        InitializeOrSkip();
        _current = ManyOptions - 1;
        FocusManyOptions();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(Down(Key.Home));
        Assert.True(ShowManyOptions());

        EditorUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
        FocusManyOptions();
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowManyOptions());
        Assert.True(ShowManyOptions());
        Assert.True(Down(Key.Enter));
        Assert.True(ShowManyOptions());

        Assert.Equal(ManyOptions - 1, _chosen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedHeader_WhenRightAndLeftArePressed_ThenItOpensAndCloses()
    {
        InitializeOrSkip();
        FocusTheHeader();

        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowHeader());
        Assert.True(ShowHeader());
        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowHeader());
        Assert.True(Down(Key.LeftArrow));
        Assert.False(ShowHeader());
        Assert.False(ShowHeader());
        Assert.True(Down(Key.LeftArrow));

        Assert.False(ShowHeader());
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.UpArrow)]
    [InlineData(Key.DownArrow)]
    [InlineData(Key.Home)]
    [InlineData(Key.End)]
    public void GivenAFocusedHeader_WhenAKeyThatDoesNotOpenItIsPressed_ThenNoStateIsKeptForIt(Key key)
    {
        InitializeOrSkip();
        FocusTheHeader();

        Assert.True(Down(key));

        Assert.False(ShowHeader());
        Assert.Equal(0, Ui.State.WidgetStates.Count);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    [InlineData(Key.Space)]
    public void GivenAWindowWhoseTitleHasFocus_WhenEnterOrSpaceIsPressedTwice_ThenItCollapsesAndOpensAgain(Key key)
    {
        InitializeOrSkip();
        FocusTheTitle();

        Assert.True(Down(key));
        Assert.False(ShowWindow());
        Assert.False(ShowWindow());
        Assert.True(Repeat(key));
        Assert.False(ShowWindow());
        Assert.True(Down(key));

        Assert.True(ShowWindow());
        Assert.True(ShowWindow());
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.LeftArrow, -8, 0)]
    [InlineData(Key.RightArrow, 8, 0)]
    [InlineData(Key.UpArrow, 0, -8)]
    [InlineData(Key.DownArrow, 0, 8)]
    public void GivenAWindowWhoseTitleHasFocus_WhenAnArrowIsPressed_ThenItMovesByEightPixels(
        Key key,
        float x,
        float y)
    {
        InitializeOrSkip();
        FocusTheTitle();

        Assert.True(Down(key));
        Assert.True(ShowWindow());

        Assert.Equal(WhereTheWindowStarts + new Vector2(x, y), EditorUi.State.Windows[FirstWindowIndex].Position);
        Assert.True(ShowWindow());
        Assert.Equal(WhereTheWindowStarts + new Vector2(x, y), EditorUi.State.Windows[FirstWindowIndex].Position);
    }

    [Theory]
    [InlineData(Key.LeftShift)]
    [InlineData(Key.RightShift)]
    public void GivenAWindowWhoseTitleHasFocus_WhenAnArrowIsPressedWithShift_ThenItMovesByThirtyTwoPixels(Key shift)
    {
        InitializeOrSkip();
        FocusTheTitle();

        Assert.False(Down(shift));
        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowWindow());
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowWindow());
        Assert.False(Up(shift));
        Assert.True(Down(Key.LeftArrow));
        Assert.True(ShowWindow());

        Assert.Equal(WhereTheWindowStarts + new Vector2(24, 32), EditorUi.State.Windows[FirstWindowIndex].Position);
    }

    [Fact]
    public void GivenAWindowWhoseTitleHasFocus_WhenAnArrowIsHeldOrPressedTwiceInAFrame_ThenItMovesEachTime()
    {
        InitializeOrSkip();
        FocusTheTitle();

        Assert.True(Repeat(Key.RightArrow));
        Assert.True(ShowWindow());
        Assert.True(Repeat(Key.RightArrow));
        Assert.True(ShowWindow());
        Assert.True(Down(Key.DownArrow));
        Assert.True(Down(Key.DownArrow));
        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowWindow());

        Assert.Equal(WhereTheWindowStarts + new Vector2(24, 16), EditorUi.State.Windows[FirstWindowIndex].Position);
    }

    [Theory]
    [InlineData(Key.Home)]
    [InlineData(Key.End)]
    public void GivenAWindowWhoseTitleHasFocus_WhenHomeOrEndIsPressed_ThenItDoesNotMove(Key key)
    {
        InitializeOrSkip();
        FocusTheTitle();

        Assert.True(Down(key));
        Assert.True(ShowWindow());

        Assert.Equal(WhereTheWindowStarts, EditorUi.State.Windows[FirstWindowIndex].Position);
    }

    [Fact]
    public void GivenAFocusedWidget_WhenArrowsArePressed_ThenItsWindowDoesNotMove()
    {
        InitializeOrSkip();
        FocusTheTitle();
        Assert.True(Down(Key.Tab));
        Assert.True(ShowWindow());

        Assert.True(Down(Key.RightArrow));
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowWindow());

        Assert.Equal(WhereTheWindowStarts, EditorUi.State.Windows[FirstWindowIndex].Position);
    }

    [Fact]
    public void GivenATallWindow_WhenAnArrowMovesItUp_ThenItIsAsTallAsTheScreenUnderItsNewTop()
    {
        InitializeOrSkip();
        ShowATallWindow();
        ShowATallWindow();
        Assert.True(Down(Key.Tab));
        ShowATallWindow();
        var heightBefore = EditorUi.State.Windows[FirstWindowIndex].Size.Y;

        Assert.True(Down(Key.UpArrow));
        ShowATallWindow();
        ShowATallWindow();

        Assert.Equal(LowWindowOptions.Position.Y - 8, EditorUi.State.Windows[FirstWindowIndex].Position.Y);
        Assert.Equal(heightBefore + 8, EditorUi.State.Windows[FirstWindowIndex].Size.Y);
    }

    [Fact]
    public void GivenAWindowWhoseTitleHasFocus_WhenAnArrowMovesIt_ThenItIsDrawnWhereItMovedTo()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        FocusTheTitle();
        var before = DrawAndRead();

        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowWindow());
        var after = DrawAndRead();

        Assert.True(IsColor(before, InTheTitleBeforeItMoves, UiColors.BackgroundRaised));
        Assert.True(IsColor(after, InTheTitleBeforeItMoves, default));
        Assert.True(IsColor(after, InTheTitleAfterItMoves, UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenAWindow_WhenItsTitleGetsFocus_ThenTheTitleHasAnOutlineInsideOfItsEdge()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Assert.True(ShowWindow());
        Assert.True(ShowWindow());
        var before = DrawAndRead();

        Assert.True(Down(Key.Tab));
        Assert.True(ShowWindow());
        var focused = DrawAndRead();
        Assert.True(Down(Key.Enter));
        Assert.False(ShowWindow());
        Assert.False(ShowWindow());
        var collapsed = DrawAndRead();

        Assert.True(IsColor(before, OnTheTitlesFirstPixel, UiColors.BackgroundRaised));
        Assert.True(IsColor(before, OnTheTitlesTopPixel, UiColors.BackgroundRaised));
        Assert.True(IsColor(focused, OnTheWindowsBorderLeftOfTheTitle, UiColors.BorderStrong));
        Assert.True(IsColor(focused, OnTheTitlesFirstPixel, UiColors.Accent));
        Assert.True(IsColor(focused, OnTheTitlesSecondPixel, UiColors.Accent));
        Assert.True(IsColor(focused, InsideTheTitlesOutline, UiColors.BackgroundRaised));
        Assert.True(IsColor(focused, OnTheTitlesTopPixel, UiColors.Accent));
        Assert.True(IsColor(focused, OnTheTitlesSecondTopPixel, UiColors.Accent));
        Assert.True(IsColor(focused, UnderTheTitlesTopOutline, UiColors.BackgroundRaised));
        Assert.True(IsColor(focused, AboveTheTitlesBottomOutline, UiColors.BackgroundRaised));
        Assert.True(IsColor(focused, OnTheTitlesSecondLastPixel, UiColors.Accent));
        Assert.True(IsColor(focused, OnTheTitlesLastPixel, UiColors.Accent));
        Assert.True(IsColor(focused, UnderTheTitle, UiColors.BackgroundPanel));
        Assert.True(IsColor(focused, InTheTitlesBottomLeftCorner, UiColors.Accent));
        Assert.True(IsColor(focused, OnTheOutlineInTheTitlesRoundCorner, UiColors.Accent));
        Assert.True(IsColor(collapsed, OnTheTitlesFirstPixel, UiColors.Accent));
        Assert.True(IsColor(collapsed, OnTheTitlesLastPixel, UiColors.Accent));
        Assert.True(IsColor(collapsed, UnderTheTitle, UiColors.BorderStrong));
        Assert.True(IsColor(collapsed, InTheTitlesBottomLeftCorner, default));
    }

    [Fact]
    public void GivenAWindowWithWidgets_WhenTheArrowKeysAreUsed_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        _value = 5;
        ShowEveryWidget();
        Assert.True(Down(Key.Tab));
        ShowEveryWidget();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 200; frame++)
        {
            _ = Down(frame % 5 == 0 ? Key.Tab : Key.DownArrow);
            _ = Down(frame % 3 == 0 ? Key.RightArrow : Key.LeftArrow);
            _ = Down(frame % 7 == 0 ? Key.Enter : Key.End);
            ShowEveryWidget();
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

    private static void Move(Vector2 position)
    {
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        _ = Ui.HandleEvent(move);
    }

    private static void Turn(Vector2 position, float notches)
    {
        var turn = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = new Vector2(0, notches),
            MousePosition = position
        };
        Move(position);
        _ = Ui.HandleEvent(turn);
    }

    private static void Click(Vector2 position)
    {
        var press = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        var release = press with { Type = InputEventType.MouseButtonUp };
        Move(position);
        _ = Ui.HandleEvent(press);
        _ = Ui.HandleEvent(release);
    }

    private static bool ShowWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        var isOpen = EditorUi.BeginWindow("Test"u8, SizedWindowOptions);
        if (isOpen)
        {
            _ = EditorUi.Button("Go"u8);
            EditorUi.EndWindow();
        }

        return isOpen;
    }

    private static void ShowATallWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, LowWindowOptions));
        for (var index = 0; index < TallWindowsButtons; index++)
        {
            _ = EditorUi.Button(ManyNames[index]);
        }

        EditorUi.EndWindow();
    }

    private static void FocusTheTitle()
    {
        Assert.True(ShowWindow());
        Assert.True(ShowWindow());
        Assert.True(Down(Key.Tab));
        Assert.True(ShowWindow());
    }

    private static bool ShowHeader()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = EditorUiTestFrame.ShowCollapsedPanel("More"u8);
        EditorUi.EndWindow();
        return isOpen;
    }

    private static void FocusTheHeader()
    {
        _ = ShowHeader();
        Assert.True(Down(Key.Tab));
        _ = ShowHeader();
        Assert.True(Down(Key.Tab));
        Assert.False(ShowHeader());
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

    private bool ShowSlider(float minimum, float maximum)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.Slider(
            "Value"u8,
            ref _value,
            minimum,
            maximum);
        EditorUi.EndWindow();
        return isChanged;
    }

    private void FocusTheSlider()
    {
        _ = ShowSlider(0, 10);
        Assert.True(Down(Key.Tab));
        _ = ShowSlider(0, 10);
        Assert.True(Down(Key.Tab));
        Assert.False(ShowSlider(0, 10));
    }

    private bool ShowWholeSlider()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isChanged = EditorUi.Slider(
            "Count"u8,
            ref _whole,
            0,
            WholeMaximum);
        EditorUi.EndWindow();
        return isChanged;
    }

    private void ShowTwoSliders()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Slider(
            "Value"u8,
            ref _value,
            0,
            10);
        _ = EditorUi.Slider(
            "Other"u8,
            ref _otherValue,
            0,
            10);
        EditorUi.EndWindow();
    }

    private int ShowButtonsAroundASlider()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var clicked = EditorUi.Button("A"u8) ? 0 : NoButton;
        _ = EditorUi.Slider(
            "Value"u8,
            ref _value,
            0,
            10);
        if (EditorUi.Button("B"u8))
        {
            clicked = 1;
        }

        EditorUi.EndWindow();
        return clicked;
    }

    private bool ShowDropdown()
    {
        return ShowOptions(Names);
    }

    private bool ShowManyOptions()
    {
        return ShowOptions(ManyNames);
    }

    private bool ShowOptions(byte[][] names)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = ShowOptionsInAWindow(names);
        EditorUi.EndWindow();
        return isOpen;
    }

    private bool ShowOptionsInAWindow(byte[][] names)
    {
        ReadOnlySpan<byte> value = _current < 0 ? "None"u8 : names[_current];
        if (!EditorUi.BeginDropdown("Count"u8, value))
        {
            return false;
        }

        for (var index = 0; index < names.Length; index++)
        {
            if (EditorUi.DropdownOption(names[index], index == _current))
            {
                _current = index;
                _chosen = index;
            }
        }

        EditorUi.EndDropdown();
        return true;
    }

    private void FocusTheDropdown()
    {
        _ = ShowDropdown();
        Assert.True(Down(Key.Tab));
        _ = ShowDropdown();
        Assert.True(Down(Key.Tab));
        Assert.False(ShowDropdown());
    }

    private void FocusManyOptions()
    {
        _ = ShowManyOptions();
        Assert.True(Down(Key.Tab));
        _ = ShowManyOptions();
        Assert.True(Down(Key.Tab));
        Assert.False(ShowManyOptions());
    }

    private void OpenTheList()
    {
        Assert.True(Down(Key.DownArrow));
        Assert.True(ShowDropdown());
        Assert.True(ShowDropdown());
    }

    private int Choose()
    {
        _chosen = NoOption;
        Assert.True(Down(Key.Enter));
        Assert.True(ShowDropdown());
        Assert.False(ShowDropdown());
        return _chosen;
    }

    private void ShowEveryWidget()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        if (!EditorUi.BeginWindow("Test"u8, WindowOptions))
        {
            return;
        }

        _ = EditorUi.Slider(
            "Value"u8,
            ref _value,
            0,
            10);
        _isListOpen = ShowOptionsInAWindow(Names);
        _isHeaderOpen = EditorUiTestFrame.ShowCollapsedPanel("More"u8);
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
