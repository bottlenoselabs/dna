// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const float MenuWidth = 320;
    private const float WholeMenuHeight = 152;

    [Fact]
    public void WhenTheMenusKeyIsPressed_ThenItIsInTheTopRightCornerAndNothingIsTimed()
    {
        InitializeOrSkip();

        var isUsed = Down(Key.Grave);
        RunFrame();
        RunFrame();

        var safeArea = Ui.GetSafeArea(GameArea);
        var outline = FindMenuOutline();
        Assert.True(isUsed);
        Assert.Equal(safeArea.Position.X + safeArea.Size.X, outline.BottomRight.X);
        Assert.Equal(safeArea.Position.Y, outline.TopLeft.Y);
        Assert.Equal(new Vector2(MenuWidth, WholeMenuHeight), outline.BottomRight - outline.TopLeft);
        Assert.Equal("DebugProfileTitlebarwhenclosedOnOpeningthismenudoesn'tpausethegame.↑↓Move←→ChangeEnterSelectEscClosePPause", ReadText());
        Assert.True(HasChevron());
        Assert.False(Profiler.IsRecording);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.Grave)]
    [InlineData(Key.Escape)]
    [InlineData(Key.Backspace)]
    [InlineData(Key.LeftArrow)]
    public void GivenAnOpenMenu_WhenAKeyThatClosesItIsPressed_ThenItIsGoneAndTheNextKeysAreTheGames(Key key)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();

        var isUsed = Down(key);
        RunFrame();

        Assert.True(isUsed);
        AssertOnlyTheBarIsShown();
        Assert.False(Down(Key.Enter));
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.KeypadEnter)]
    [InlineData(Key.Space)]
    [InlineData(Key.RightArrow)]
    public void GivenAnOpenMenu_WhenItsRowIsChosen_ThenTheProfilePageIsShown(Key key)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();

        _ = Down(key);
        RunFrame();

        Assert.Equal("Debug/ProfileTimehistoryOffMemorybudgetsOffMemoryhistoryOffProfiletrapOffTakememorysnapshotOneframe,threadbythread.Itfillsthescreen.↑↓Move←→ChangeEnterSelectEscBackPPause", ReadText());
        Assert.Equal(0, DevUi.State.Menu.FocusedRow);
        Assert.False(Profiler.IsRecording);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    [InlineData(Key.RightArrow)]
    [InlineData(Key.LeftArrow)]
    public void GivenTheProfilePage_WhenItsRowIsChosen_ThenTheTimeHistoryIsShownInsteadOfTheMenu(Key key)
    {
        InitializeOrSkip();
        ShowProfilePage();

        _ = Down(key);
        RunFrame();
        RunFrame();

        Assert.True(HasOutline(Ui.GetSafeArea(GameArea).Size, UiColors.Accent));
        Assert.DoesNotContain("Debug/Profile", ReadText(), StringComparison.Ordinal);
        Assert.True(Profiler.IsRecording);
    }

    [Theory]
    [InlineData(Key.Escape)]
    [InlineData(Key.Backspace)]
    public void GivenTheProfilePage_WhenAKeyThatGoesBackIsPressed_ThenTheFirstPageIsShown(Key key)
    {
        InitializeOrSkip();
        ShowProfilePage();

        _ = Down(key);
        RunFrame();

        Assert.StartsWith("DebugProfile", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTheProfilePage_WhenTheMenuClosesAndOpens_ThenTheFirstPageIsShown()
    {
        InitializeOrSkip();
        ShowProfilePage();

        _ = Down(Key.Grave);
        _ = Down(Key.Grave);
        RunFrame();

        Assert.StartsWith("DebugProfile", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenEnterIsHeldDown_ThenOneRowIsChosen()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);

        _ = Down(Key.Enter);
        var isUsed = Send(InputEventType.KeyRepeat, Key.Enter);
        RunFrame();

        Assert.True(isUsed);
        Assert.StartsWith("Debug/Profile", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Key.RightArrow)]
    [InlineData(Key.LeftArrow)]
    public void GivenAHeldKeyThatChoseTheTimeHistory_WhenItRepeats_ThenNoBlockIsSelected(Key key)
    {
        InitializeOrSkip();
        ShowProfilePage();
        _ = Down(key);
        RunFrame();
        RunFrame();

        var isUsed = Send(InputEventType.KeyRepeat, key);

        Assert.True(isUsed);
        Assert.False(DevUi.State.TimeHistory.IsAnythingSelected);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenATimeHistory_WhenTheMenusKeyIsPressed_ThenItClosesAndNoMenuOpens(bool isTrapOn)
    {
        InitializeOrSkip();
        DevUi.State.Trap.Rate = isTrapOn ? DevUiTrapRate.BelowTarget : DevUiTrapRate.Off;
        ShowBlocks();

        _ = Down(Key.Grave);
        RunFrame();

        AssertOnlyTheBarIsShown();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenAView_WhenEscapeIsPressed_ThenTheMenuIsShownOnItsRow(int row)
    {
        InitializeOrSkip();
        ShowView(row);

        var isUsed = Down(Key.Escape);
        RunFrame();

        Assert.True(isUsed);
        Assert.StartsWith("Debug/Profile", ReadText(), StringComparison.Ordinal);
        AssertProfilePageIsOn(row);
    }

    [Fact]
    public void GivenAViewThatEscapeClosed_WhenEscapeRepeats_ThenTheProfilePageStays()
    {
        InitializeOrSkip();
        ShowView(1);
        _ = Down(Key.Escape);

        var isUsed = Send(InputEventType.KeyRepeat, Key.Escape);

        Assert.True(isUsed);
        AssertProfilePageIsOn(1);
    }

    [Fact]
    public void GivenAViewThatEscapeClosed_WhenEnterIsPressed_ThenItOpensAgain()
    {
        InitializeOrSkip();
        ShowView(2);
        _ = Down(Key.Escape);

        _ = Down(Key.Enter);

        Assert.Equal(DevUiView.MemoryHistory, DevUi.State.View);
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenAnOpenMenu_WhenItsRowIsClicked_ThenItIsChosen(int scale)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        ShowAtScale(scale);
        var row = Assert.Single(FindQuads(UiColors.Accent));

        var isUsed = Click(((row.TopLeft + row.BottomRight) / 2) - new Vector2(0.5f));
        ShowAtScale(scale);

        Assert.True(isUsed);
        Assert.StartsWith("Debug/Profile", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenAClickIsNotOnARow_ThenItIsTheMenusAndChoosesNothing()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();
        var row = Assert.Single(FindQuads(UiColors.Accent));

        var isAboveUsed = Click(row.TopLeft - new Vector2(0, 1));
        var isBelowUsed = Click(new Vector2(row.TopLeft.X, row.BottomRight.Y + UiSizes.RowHeight));
        var isRightButtonUsed = SendMouse(InputEventType.MouseButtonDown, MouseButton.Right, row.TopLeft);
        RunFrame();

        Assert.True(isAboveUsed);
        Assert.True(isBelowUsed);
        Assert.True(isRightButtonUsed);
        Assert.StartsWith("DebugProfileTitlebarwhenclosedOn", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPressOnTheMenu_WhenItIsReleasedAfterItCloses_ThenTheGameDoesNotGetIt()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();
        _ = Click(Vector2.Zero);
        _ = Down(Key.Grave);

        var isUsed = SendMouse(InputEventType.MouseButtonUp, MouseButton.Left, Vector2.Zero);

        Assert.True(isUsed);
    }

    [Theory]
    [InlineData(InputEventType.KeyDown, true)]
    [InlineData(InputEventType.MouseMove, true)]
    [InlineData(InputEventType.MouseWheel, true)]
    [InlineData(InputEventType.KeyUp, false)]
    [InlineData(InputEventType.MouseButtonUp, false)]
    public void GivenAnOpenMenu_WhenAnotherInputComes_ThenOnlyAReleaseIsTheGames(InputEventType type, bool isTheMenus)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();

        var isUsed = SendMouse(type, MouseButton.Left, Vector2.Zero);

        Assert.Equal(isTheMenus, isUsed);
    }

    [Fact]
    public void GivenAPausedGame_WhenTheMenuOpens_ThenItSaysSoAndTheGameStaysPaused()
    {
        InitializeOrSkip();
        _clock.IsPaused = true;

        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.Contains("Thegameispaused.", ReadText(), StringComparison.Ordinal);
        Assert.True(_clock.IsPaused);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 3)]
    [InlineData(true, 4)]
    public void GivenAnOpenMenu_WhenPIsPressed_ThenTheGamePausesOnceAndEachRowSaysSo(bool isProfileShown, int row)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        DevUi.State.Menu.IsProfileShown = isProfileShown;
        DevUi.State.Menu.FocusedRow = row;

        _ = Down(Key.P);
        _ = Send(InputEventType.KeyRepeat, Key.P);
        RunFrameWithClock();

        Assert.True(_clock.IsPaused);
        Assert.Contains("Thegameispaused.", ReadText(), StringComparison.Ordinal);
        Assert.EndsWith("PResume", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGamePausedInTheMenu_WhenPIsPressedAgain_ThenTheGameRuns()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        _ = Down(Key.P);
        RunFrameWithClock();
        var wasPaused = _clock.IsPaused;

        _ = Down(Key.P);
        RunFrameWithClock();

        Assert.True(wasPaused);
        Assert.False(_clock.IsPaused);
        Assert.EndsWith("PPause", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Key.Grave)]
    [InlineData(Key.Escape)]
    public void GivenAGamePausedInTheMenu_WhenTheMenuCloses_ThenTheGameRuns(Key key)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        _ = Down(Key.P);
        RunFrameWithClock();
        var wasPaused = _clock.IsPaused;

        _ = Down(key);
        RunFrameWithClock();

        Assert.True(wasPaused);
        Assert.False(_clock.IsPaused);
        AssertOnlyTheBarIsShown();
    }

    [Fact]
    public void GivenAGamePausedInTheMenu_WhenTheTimeHistoryOpensAndCloses_ThenOnlyTheClosingResumesIt()
    {
        InitializeOrSkip();
        ShowProfilePage();
        _ = Down(Key.P);
        RunFrameWithClock();

        _ = Down(Key.Enter);
        RunFrameWithClock();
        RunFrameWithClock();
        var isPausedInTheTimeHistory = _clock.IsPaused;
        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.True(isPausedInTheTimeHistory);
        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenPIsPressedAndItClosesInTheSameFrame_ThenTheGameRunsOn()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrameWithClock();

        _ = Down(Key.P);
        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenAGameThatPausedItself_WhenTheMenuOpensAndCloses_ThenTheGameStaysPaused()
    {
        InitializeOrSkip();
        _clock.IsPaused = true;
        _ = Down(Key.Grave);
        RunFrameWithClock();

        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void GivenAGameThatJoinedAMatch_WhenPIsPressedInTheMenu_ThenItRunsOnWithoutAHint()
    {
        InitializeOrSkip();
        Multiplayer.IsClient = true;
        _ = Down(Key.Grave);

        _ = Down(Key.P);
        RunFrameWithClock();

        Assert.False(_clock.IsPaused);
        Assert.EndsWith("EscClose", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTheMenuIsDrawn_ThenOneSeeThroughSurfaceIsInEachPlace()
    {
        InitializeOrSkip();

        _ = Down(Key.Grave);
        RunFrame();

        var surfaces = FindSurfaces();
        Assert.True(HasSurface(UiColors.BackgroundRaised));
        Assert.True(HasSurface(UiColors.BackgroundPanel));
        Assert.Equal(MenuWidth * WholeMenuHeight, surfaces.Sum(static surface => GetArea(surface)));
        Assert.DoesNotContain(surfaces, surface => surfaces.Any(other => AreOverlapping(surface, other)));
    }

    [Theory]
    [InlineData(119, false, false, false)]
    [InlineData(120, true, false, false)]
    [InlineData(145, true, false, false)]
    [InlineData(146, true, true, false)]
    [InlineData(167, true, true, false)]
    [InlineData(168, true, true, true)]
    public void GivenALowScreen_WhenTheMenuIsDrawn_ThenItStaysInTheGameWithWhatFits(
        int height,
        bool isHintShown,
        bool areKeysShown,
        bool isPauseShown)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);

        UiTestFrame.Begin(Width, height, 1);
        DevUi.Show(new GpuViewport { Size = new Vector2(Width, height) });

        var text = ReadText();
        Assert.StartsWith("DebugProfile", text, StringComparison.Ordinal);
        Assert.Equal(isHintShown, text.Contains("Openingthismenu", StringComparison.Ordinal));
        Assert.Equal(areKeysShown, text.Contains("EscClose", StringComparison.Ordinal));
        Assert.Equal(isPauseShown, text.Contains("PPause", StringComparison.Ordinal));
        Assert.True(FindMenuOutline().BottomRight.Y <= height);
    }

    [Fact]
    public void GivenANarrowScreen_WhenTheMenuIsDrawn_ThenItIsAsWideAsTheSafeArea()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        var gameArea = new GpuViewport { Size = new Vector2(200, Height) };

        UiTestFrame.Begin(200, Height, 1);
        DevUi.Show(gameArea);

        var outline = FindMenuOutline();
        var safeArea = Ui.GetSafeArea(gameArea);
        Assert.Equal(safeArea.Position.X, outline.TopLeft.X);
        Assert.Equal(safeArea.Size.X, outline.BottomRight.X - outline.TopLeft.X);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenTheUiStartsAgain_ThenItIsClosed()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        RunFrame();

        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        RunFrame();

        AssertOnlyTheBarIsShown();
        Assert.False(Down(Key.Enter));
    }

    [Theory]
    [InlineData(Key.DownArrow, "Whateachbudgetuses.", "Memorysincethegamestarted.", "Pausesthegameonaslowframe", "Savesallthatisinmemorynow")]
    [InlineData(Key.UpArrow, "Savesallthatisinmemorynow", "Pausesthegameonaslowframe", "Memorysincethegamestarted.", "Whateachbudgetuses.")]
    public void GivenTheProfilePage_WhenAnArrowIsPressed_ThenItGoesThroughTheRowsAndBackToTheFirst(
        Key key,
        string second,
        string third,
        string fourth,
        string fifth)
    {
        InitializeOrSkip();
        ShowProfilePage();
        var first = Assert.Single(FindQuads(UiColors.Accent));
        var expected = new[] { second, third, fourth, fifth, "Oneframe,threadbythread." };
        var hints = new string[expected.Length];
        var tops = new float[expected.Length];

        for (var press = 0; press < hints.Length; press++)
        {
            _ = Down(key);
            RunFrame();
            hints[press] = ReadText();
            tops[press] = Assert.Single(FindQuads(UiColors.Accent)).TopLeft.Y;
        }

        var rows = Enumerable.Range(0, expected.Length).Select(row => first.TopLeft.Y + (row * UiSizes.RowHeight));
        Assert.All(expected.Zip(hints), static pair => Assert.Contains(pair.First, pair.Second, StringComparison.Ordinal));
        Assert.Equal(rows, tops.Order());
        Assert.Equal(first.TopLeft.Y, tops[^1]);
    }

    [Theory]
    [InlineData(Key.RightArrow, "Below60FPS", "Below30FPS")]
    [InlineData(Key.Enter, "Below60FPS", "Below30FPS")]
    [InlineData(Key.LeftArrow, "Below30FPS", "Below60FPS")]
    public void GivenTheTrapsRow_WhenItIsChanged_ThenItGoesThroughItsValues(
        Key key,
        string first,
        string second)
    {
        InitializeOrSkip();
        ShowProfilePage();
        _ = Down(Key.UpArrow);
        _ = Down(Key.UpArrow);

        var values = new string[3];
        for (var press = 0; press < values.Length; press++)
        {
            _ = Down(key);
            RunFrame();
            values[press] = ReadText();
        }

        Assert.Contains("Profiletrap" + first, values[0], StringComparison.Ordinal);
        Assert.Contains("Profiletrap" + second, values[1], StringComparison.Ordinal);
        Assert.Contains("ProfiletrapOff", values[2], StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTheProfilePage_WhenTheMouseIsOverTheTrapsRow_ThenItIsFocusedAndAClickChangesIt()
    {
        InitializeOrSkip();
        ShowProfilePage();
        var position = Assert.Single(FindQuads(UiColors.Accent)).BottomRight + new Vector2(-1, UiSizes.RowHeight * 2);

        _ = SendMouse(InputEventType.MouseMove, MouseButton.Left, position);
        var focusedRow = DevUi.State.Menu.FocusedRow;
        _ = Click(position);
        RunFrame();

        Assert.Equal(3, focusedRow);
        Assert.Contains("ProfiletrapBelow60FPS", ReadText(), StringComparison.Ordinal);
    }

    private static void AssertProfilePageIsOn(int row)
    {
        Assert.Equal(DevUiView.None, DevUi.State.View);
        Assert.True(DevUi.State.Menu.IsShown);
        Assert.True(DevUi.State.Menu.IsProfileShown);
        Assert.Equal(row, DevUi.State.Menu.FocusedRow);
    }

    private static void ShowView(int row)
    {
        ShowProfilePage();
        for (var i = 0; i < row; i++)
        {
            _ = Down(Key.DownArrow);
        }

        _ = Down(Key.Enter);
        RunFrame();
    }

    private static void ShowProfilePage()
    {
        _ = Down(Key.Grave);
        _ = Down(Key.Enter);
        RunFrame();
    }

    private static void ShowAtScale(int scale)
    {
        UiTestFrame.Begin(Width, Height, scale);
        DevUi.Show(GameArea);
    }

    private static bool HasChevron()
    {
        return FindQuads(UiColors.OnAccent).Any(static quad => !UiTestFont.IsGlyph(quad) && quad.BottomRight - quad.TopLeft == new Vector2(UiSizes.Chevron));
    }

    private static Shape FindMenuOutline()
    {
        return Assert.Single(Ui.State.Shapes.Items.ToArray(), static quad => quad.BorderColor == UiColors.Accent);
    }
}
