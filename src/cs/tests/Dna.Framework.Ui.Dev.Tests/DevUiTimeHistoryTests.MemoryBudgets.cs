// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const long Kilobyte = 1024;
    private const long Megabyte = MemoryOptions.Megabyte;
    private const long JobsLimit = 256 * Megabyte;
    private const int JobsRow = 2;
    private const int LowBudgetsHeight = 160;
    private const float BudgetBarHeight = 8;
    private const float BudgetPeakHeight = 12;

    [Fact]
    public void GivenTheProfilePage_WhenTheMemoryBudgetsAreChosen_ThenTheyFillTheGameAndNothingIsTimed()
    {
        InitializeOrSkip();

        ShowMemoryBudgets();
        RunFrame();

        var text = ReadText();
        Assert.StartsWith("MemorybudgetsBudgetUsedLimitPeakGeneral", text, StringComparison.Ordinal);
        Assert.Contains("Entities", text, StringComparison.Ordinal);
        Assert.Contains("Jobs0B256MB0B", text, StringComparison.Ordinal);
        Assert.Contains("GPU", text, StringComparison.Ordinal);
        Assert.EndsWith("↑↓BudgetCTakesnapshotPPauseEscBacktogame`Close", text, StringComparison.Ordinal);
        Assert.True(HasOutline(Ui.GetSafeArea(GameArea).Size, UiColors.Accent));
        Assert.False(Profiler.IsRecording);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0, "0B")]
    [InlineData(1023, "1023B")]
    [InlineData(Kilobyte, "1.0KB")]
    [InlineData(100 * Kilobyte, "100KB")]
    [InlineData((3 * Megabyte) + (Megabyte / 4), "3.3MB")]
    [InlineData(100 * Megabyte, "100MB")]
    [InlineData(1280 * Megabyte, "1.25GB")]
    public void WhenABudgetUsesMemory_ThenItsSizeIsInAUnitThatIsEasyToRead(long used, string text)
    {
        InitializeOrSkip();
        SetJobsBudget(used, 2048 * Megabyte, 2048 * Megabyte);

        ShowMemoryBudgets();

        Assert.Contains("Jobs" + text + "2.00GB2.00GB", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(230, "Jobs230MB256MB", false, false)]
    [InlineData(231, "Jobs231MB,nearlyfull256MB", true, false)]
    [InlineData(256, "Jobs256MB,nearlyfull256MB", true, false)]
    [InlineData(257, "Jobs257MB,overbudget256MB", false, true)]
    public void WhenABudgetFillsUp_ThenItSaysSoInWordsAndColor(
        long megabytes,
        string text,
        bool isWarning,
        bool isError)
    {
        InitializeOrSkip();
        SetJobsBudget(megabytes * Megabyte, JobsLimit, megabytes * Megabyte);

        ShowMemoryBudgets();

        Assert.Contains(text, ReadText(), StringComparison.Ordinal);
        Assert.Equal(isWarning, HasColor(UiColors.Warning));
        Assert.Equal(isError, HasColor(UiColors.Error));
    }

    [Theory]
    [InlineData(64, 128, 0.25f, 0.5f)]
    [InlineData(0, 256, 0, 1)]
    [InlineData(512, 1024, 1, 1)]
    public void WhenABudgetIsDrawn_ThenItsBarIsWhatItUsesWithAMarkAtItsPeak(
        long usedMegabytes,
        long peakMegabytes,
        float usedShare,
        float peakShare)
    {
        InitializeOrSkip();
        SetJobsBudget(usedMegabytes * Megabyte, JobsLimit, peakMegabytes * Megabyte);

        ShowMemoryBudgets();

        var track = FindBudgetTracks()[JobsRow - 1];
        var width = track.BottomRight.X - track.TopLeft.X;
        var used = FindQuads(usedShare < 1 ? UiColors.TextMuted : UiColors.Error).Where(quad => IsBarIn(quad, track)).Sum(static quad => quad.BottomRight.X - quad.TopLeft.X);
        var peak = FindBudgetPeaks()[JobsRow];
        Assert.Equal(width * usedShare, used, 1f);
        Assert.Equal(track.TopLeft.X + (width * peakShare), peak.TopLeft.X, 1f);
    }

    [Fact]
    public void GivenTheFirstBudget_WhenTheArrowsArePressed_ThenTheSelectedOneChangesAndStopsAtTheEnds()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        var selected = new List<string> { ReadSelectedBudget() };

        foreach (var key in (ReadOnlySpan<Key>)[Key.UpArrow, Key.DownArrow, Key.DownArrow, Key.DownArrow, Key.DownArrow, Key.UpArrow])
        {
            _ = Down(key);
            RunFrame();
            selected.Add(ReadSelectedBudget());
        }

        Assert.Equal(["General", "General", "Entities", "Jobs", "GPU", "GPU", "Jobs"], selected);
    }

    [Fact]
    public void WhenABudgetIsSelected_ThenTheLineUnderTheTableSaysHowFullItIs()
    {
        InitializeOrSkip();
        SetJobsBudget(64 * Megabyte, JobsLimit, 128 * Megabyte);
        ShowMemoryBudgets();

        _ = Down(Key.DownArrow);
        _ = Down(Key.DownArrow);
        RunFrame();

        Assert.Contains("Jobs64.0MBof256MBused,25%,peak128MB", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhenABudgetIsClicked_ThenItIsSelected(int scale)
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        ShowAtScale(scale);
        var first = FindSelectedBudget();
        var rowHeight = first.BottomRight.Y - first.TopLeft.Y;

        var isUsed = Click(first.TopLeft + new Vector2(20, (rowHeight * JobsRow) + 1));
        ShowAtScale(scale);

        Assert.True(isUsed);
        Assert.Equal(first.TopLeft.Y + (rowHeight * JobsRow), FindSelectedBudget().TopLeft.Y);
    }

    [Fact]
    public void WhenAClickIsNotOnABudget_ThenItIsTheViewsAndSelectsNothing()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        var first = FindSelectedBudget();

        var isAboveUsed = Click(first.TopLeft - new Vector2(0, 1));
        var isBelowUsed = Click(new Vector2(first.TopLeft.X, first.TopLeft.Y + (UiSizes.RowHeight * Memory.Budgets.Length)));
        var isRightButtonUsed = SendMouse(InputEventType.MouseButtonDown, MouseButton.Right, first.TopLeft + new Vector2(0, UiSizes.RowHeight));
        RunFrame();

        Assert.True(isAboveUsed);
        Assert.True(isBelowUsed);
        Assert.True(isRightButtonUsed);
        Assert.Equal("General", ReadSelectedBudget());
    }

    [Fact]
    public void WhenEscapeIsPressed_ThenTheBudgetsStayAndTheKeysAreTheGames()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();

        _ = Down(Key.Escape);
        var isNextUsed = Down(Key.DownArrow);
        RunFrame();

        var text = ReadText();
        Assert.False(isNextUsed);
        Assert.StartsWith("Memorybudgets", text, StringComparison.Ordinal);
        Assert.DoesNotContain("used", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Close", text, StringComparison.Ordinal);
        Assert.Empty(FindQuads(UiColors.Accent));
        Assert.True(HasOutline(Ui.GetSafeArea(GameArea).Size, UiColors.BorderStrong));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void WhenTheMenusKeyIsPressed_ThenTheBudgetsCloseWithoutTheMenu(bool isInTheGame, bool isTrapOn)
    {
        InitializeOrSkip();
        DevUi.State.Trap.Rate = isTrapOn ? DevUiTrapRate.BelowTarget : DevUiTrapRate.Off;
        ShowMemoryBudgets();
        if (isInTheGame)
        {
            _ = Down(Key.Escape);
        }

        var isUsed = Down(Key.Grave);
        RunFrame();

        Assert.True(isUsed);
        AssertOnlyTheBarIsShown();
    }

    [Fact]
    public void WhenPIsPressed_ThenTheGameIsPausedAndTheHeaderSaysSo()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();

        _ = Down(Key.P);
        RunFrameWithClock();

        var text = ReadText();
        Assert.True(_clock.IsPaused);
        Assert.StartsWith("MemorybudgetsPausedBudget", text, StringComparison.Ordinal);
        Assert.Contains("PResume", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGamePausedInTheBudgets_WhenTheyClose_ThenTheGameRuns()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        _ = Down(Key.P);
        RunFrameWithClock();
        var wasPaused = _clock.IsPaused;

        _ = Down(Key.Grave);
        RunFrameWithClock();

        Assert.True(wasPaused);
        Assert.False(_clock.IsPaused);
    }

    [Fact]
    public void GivenTheProfileTrap_WhenAFrameIsSlow_ThenTheTimeHistoryIsShownInsteadOfTheBudgets()
    {
        InitializeOrSkip();
        ShowProfilePage();
        DevUi.State.Trap.Rate = DevUiTrapRate.BelowTarget;
        ShowMemoryBudgets();
        RunFrameWithClock();

        RunFrame(40);
        RunFrameWithClock();

        Assert.StartsWith("Timehistory", ReadText(), StringComparison.Ordinal);
        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void WhenWhatABudgetUsesChangesInEachFrame_ThenItsNumbersChangeAFewTimesASecond()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        var changeCount = 0;
        var text = ReadText();

        for (var frame = 1; frame <= 60; frame++)
        {
            SetJobsBudget(frame * Megabyte, JobsLimit, frame * Megabyte);
            ShowFrameOf(16.667);
            var shown = ReadText();
            changeCount += shown == text ? 0 : 1;
            text = shown;
        }

        Assert.InRange(changeCount, 3, 5);
    }

    [Fact]
    public void WhenTheBudgetsAreDrawn_ThenOneSeeThroughSurfaceIsInEachPlace()
    {
        InitializeOrSkip();

        ShowMemoryBudgets();

        var surfaces = FindSurfaces();
        var size = Ui.GetSafeArea(GameArea).Size;
        Assert.Equal(size.X * size.Y, surfaces.Sum(static surface => GetArea(surface)), 1f);
        Assert.DoesNotContain(surfaces, surface => surfaces.Any(other => AreOverlapping(surface, other)));
    }

    [Fact]
    public void GivenALowScreen_WhenTheLastBudgetIsSelected_ThenItIsInViewAndTheFirstIsNot()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();

        SelectLastBudgetIn(LowBudgetsHeight);

        var text = ReadText();
        var outline = FindMenuOutline();
        var selected = FindSelectedBudget();
        Assert.StartsWith("Memorybudgets4to4of4BudgetUsedLimitPeak", text, StringComparison.Ordinal);
        Assert.DoesNotContain("General", text, StringComparison.Ordinal);
        Assert.InRange(selected.BottomRight.Y, outline.TopLeft.Y, outline.BottomRight.Y);
    }

    [Fact]
    public void GivenALowScreenAtTheLastBudget_WhenTheArrowGoesBackUp_ThenTheTableScrollsToTheFirst()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        SelectLastBudgetIn(LowBudgetsHeight);

        for (var press = 0; press < Memory.Budgets.Length; press++)
        {
            _ = Down(Key.UpArrow);
            ShowMemoryBudgetsIn(Width, LowBudgetsHeight);
        }

        Assert.Equal("General", ReadSelectedBudget());
    }

    [Fact]
    public void GivenALowScreenAtTheLastBudget_WhenTheSelectedRowIsClicked_ThenItStaysSelected()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        SelectLastBudgetIn(LowBudgetsHeight);

        _ = Click(FindSelectedBudget().TopLeft);
        ShowMemoryBudgetsIn(Width, LowBudgetsHeight);

        Assert.Equal("GPU", ReadSelectedBudget());
    }

    [Fact]
    public void GivenABudgetThatIsNearlyFull_WhenItIsSelected_ThenItsWordsAreAsEasyToReadAsTheRestOfTheRow()
    {
        InitializeOrSkip();
        SetJobsBudget(JobsLimit, JobsLimit, JobsLimit);
        ShowMemoryBudgets();
        var coloredBefore = FindQuads(UiColors.Warning).Count(static quad => UiTestFont.IsGlyph(quad));

        _ = Down(Key.DownArrow);
        _ = Down(Key.DownArrow);
        RunFrame();

        Assert.NotEqual(0, coloredBefore);
        Assert.DoesNotContain(FindQuads(UiColors.Warning), static quad => UiTestFont.IsGlyph(quad));
        Assert.Contains(FindQuads(UiColors.Warning), static quad => quad.BottomRight.Y - quad.TopLeft.Y == BudgetBarHeight);
    }

    [Fact]
    public void GivenMoreBudgetsThanFit_WhenTheStripUnderTheLastRowIsClicked_ThenNothingIsSelected()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        ShowMemoryBudgetsIn(Width, LowBudgetsHeight);
        var selected = FindSelectedBudget();

        _ = Click(new Vector2(selected.TopLeft.X + 20, selected.BottomRight.Y + 1));
        ShowMemoryBudgetsIn(Width, LowBudgetsHeight);

        Assert.Equal("General", ReadSelectedBudget());
    }

    [Theory]
    [InlineData(LowBudgetsHeight, true)]
    [InlineData(Height, false)]
    public void WhenTheBudgetsAreDrawn_ThenTheHeaderSaysWhichAreShownOnlyIfSomeAreNot(int height, bool isSaid)
    {
        InitializeOrSkip();
        ShowMemoryBudgets();

        ShowMemoryBudgetsIn(Width, height);

        Assert.Equal(isSaid, ReadText().StartsWith("Memorybudgets1to1of4Budget", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, "GPUnotmeasured152MBGPU", "GPUnotmeasured")]
    [InlineData(38 * Megabyte, "GPU38.0MB152MB38.0MB", "GPU38.0MBof152MBused,25%,peak38.0MB")]
    public void WhenTheGpuBudgetIsSelected_ThenItSaysWhetherTheComputerMeasuresIt(
        long used,
        string row,
        string line)
    {
        InitializeOrSkip();
        SetBudget(
            Memory.GpuBudget,
            used,
            152 * Megabyte,
            used);
        ShowMemoryBudgets();

        SelectLastBudgetIn(Height);

        var text = ReadText();
        Assert.Contains(row, text, StringComparison.Ordinal);
        Assert.Contains(line + "↑↓", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABudgetOfNothing_WhenItIsUsed_ThenItIsOverBudgetWithoutAShare()
    {
        InitializeOrSkip();
        SetBudget(
            Memory.GpuBudget,
            Megabyte,
            0,
            Megabyte);
        ShowMemoryBudgets();

        SelectLastBudgetIn(Height);

        var text = ReadText();
        Assert.Contains("GPU1.0MB,overbudget0B1.0MB", text, StringComparison.Ordinal);
        Assert.Contains("GPU1.0MBof0Bused,peak1.0MB", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(560)]
    public void GivenABudgetWithALongName_WhenItIsDrawn_ThenItsNameIsCutBeforeWhatIsNextToIt(int width)
    {
        InitializeOrSkip();
        MemoryRegistryFunctions.GetBudget(Memory.JobsBudget.Handle).Name = "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW"u8;
        ShowMemoryBudgets();

        ShowMemoryBudgetsIn(width, Height);

        var glyphs = Ui.State.Shapes.Items.ToArray().Where(static quad => UiTestFont.IsGlyph(quad)).ToArray();
        var name = glyphs.Where(static quad => UiTestFont.GetCodePoint(quad) == 'W').ToArray();
        var row = glyphs.Where(quad => Math.Abs(quad.TopLeft.Y - name[0].TopLeft.Y) < UiSizes.RowHeight / 2);
        var nameRight = name.Max(static quad => quad.BottomRight.X);
        var usedLeft = row.Where(static quad => UiTestFont.GetCodePoint(quad) == '0').Min(static quad => quad.TopLeft.X);
        Assert.InRange(nameRight, 0, FindBudgetTracks().Select(static track => track.TopLeft.X).Append(usedLeft).Min());
    }

    [Theory]
    [InlineData(1280, true)]
    [InlineData(720, true)]
    [InlineData(560, false)]
    public void WhenTheScreenIsNarrow_ThenTheBarsAreLeftOutAndTheNumbersStay(int width, bool areBarsShown)
    {
        InitializeOrSkip();
        ShowMemoryBudgets();

        ShowMemoryBudgetsIn(width, Height);

        Assert.Equal(areBarsShown, FindBudgetPeaks().Length > 0);
        Assert.Contains("Jobs0B256MB0B", ReadText(), StringComparison.Ordinal);
    }

    private static void ShowMemoryBudgets()
    {
        if (!DevUi.State.Menu.IsShown)
        {
            ShowProfilePage();
        }

        _ = Down(Key.DownArrow);
        _ = Down(Key.Enter);
        RunFrame();
    }

    private static void ShowMemoryBudgetsIn(int width, int height)
    {
        UiTestFrame.Begin(width, height, 1);
        DevUi.Show(new GpuViewport { Size = new Vector2(width, height) });
    }

    private static void SelectLastBudgetIn(int height)
    {
        for (var press = 0; press < Memory.Budgets.Length; press++)
        {
            _ = Down(Key.DownArrow);
        }

        ShowMemoryBudgetsIn(Width, height);
    }

    private static void SetJobsBudget(
        long used,
        long limit,
        long peak)
    {
        MemoryRegistryFunctions.GetBudget(Memory.JobsBudget.Handle).Name = "Jobs"u8;
        SetBudget(
            Memory.JobsBudget,
            used,
            limit,
            peak);
    }

    private static void SetBudget(
        MemoryBudget budget,
        long used,
        long limit,
        long peak)
    {
        ref var state = ref MemoryRegistryFunctions.GetBudget(budget.Handle);
        state.Allocated = used;
        state.Limit = limit;
        state.Peak = peak;
    }

    private static Shape FindSelectedBudget()
    {
        return Assert.Single(FindQuads(UiColors.Accent));
    }

    private static string ReadSelectedBudget()
    {
        var row = FindSelectedBudget();
        var glyphs = Ui.State.Shapes.Items.ToArray().Where(quad => UiTestFont.IsGlyph(quad) && quad.TopLeft.Y > row.TopLeft.Y && quad.BottomRight.Y < row.BottomRight.Y);
        var text = new string([.. glyphs.Select(static quad => (char)UiTestFont.GetCodePoint(quad))]);
        return Memory.Budgets.ToArray().Select(static budget => Encoding.UTF8.GetString(budget.Name.AsUtf8())).Single(name => text.StartsWith(name, StringComparison.Ordinal));
    }

    private static Shape[] FindBudgetTracks()
    {
        return [.. FindQuads(UiColors.BackgroundRaised).Where(static quad => quad.BottomRight.Y - quad.TopLeft.Y == BudgetBarHeight)];
    }

    private static Shape[] FindBudgetPeaks()
    {
        return [.. FindQuads(UiColors.Text).Where(static quad => !UiTestFont.IsGlyph(quad) && quad.BottomRight.Y - quad.TopLeft.Y == BudgetPeakHeight)];
    }

    private static bool IsBarIn(in Shape quad, in Shape track)
    {
        return !UiTestFont.IsGlyph(quad) && quad.TopLeft == track.TopLeft && quad.BottomRight.Y == track.BottomRight.Y;
    }
}
