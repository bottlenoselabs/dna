// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const int JobsArea = 2;
    private const int MostKeptSamples = 256;
    private const int DefaultBudgetCount = 4;
    private const int MostBudgets = 32;

    [Fact]
    public void GivenTheProfilePage_WhenTheMemoryHistoryIsChosen_ThenItFillsTheGameAndNothingIsTimed()
    {
        InitializeOrSkip();

        ShowMemoryHistory();

        var text = ReadText();
        Assert.StartsWith("MemoryhistoryRunning0s", text, StringComparison.Ordinal);
        Assert.Contains("GPUnotmeasured", text, StringComparison.Ordinal);
        Assert.Contains("Jobs0BEntities", text, StringComparison.Ordinal);
        Assert.Contains("Inuse", text, StringComparison.Ordinal);
        Assert.Contains("Now,0s", text, StringComparison.Ordinal);
        Assert.EndsWith("←→MoveintimeCTakesnapshotZZoom:WholerunRStartoverPPauseEscBacktogame`Close", text, StringComparison.Ordinal);
        Assert.True(HasOutline(Ui.GetSafeArea(GameArea).Size, UiColors.Accent));
        Assert.False(Profiler.IsRecording);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAClosedMenu_WhenTimePasses_ThenTheHistoryHasItFromTheStart()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        RunSecondsWithJobs(10, 128);

        ShowMemoryHistory();

        var steps = FindAreas(JobsArea);
        Assert.StartsWith("MemoryhistoryRunning19s", ReadText(), StringComparison.Ordinal);
        Assert.Equal(2, steps.Length);
        Assert.Equal(steps[0].BottomRight.X, steps[1].TopLeft.X);
        Assert.Equal(2, GetHeight(steps[1]) / GetHeight(steps[0]), 0.05f);
        Assert.Equal(GetWidth(steps[0]), GetWidth(steps[1]), 2f);
    }

    [Fact]
    public void WhenManyFramesRunInASecond_ThenOneSampleIsTaken()
    {
        InitializeOrSkip();

        for (var frame = 0; frame < 31; frame++)
        {
            ShowFrameOf(100);
        }

        Assert.Equal([0, 1, 2, 3], ReadSampleSeconds());
    }

    [Theory]
    [InlineData(200)]
    [InlineData(1000)]
    [InlineData(5000)]
    public void WhenAGameRunsForLong_ThenAFixedNumberOfSamplesIsKeptAndTheLastMinuteHasThemAll(int seconds)
    {
        InitializeOrSkip();

        RunSecondsWithJobs(seconds, 1);

        var kept = ReadSampleSeconds();
        var recent = kept.Where(second => second >= seconds - 61).ToArray();
        var older = kept.Where(second => second < seconds - 61).ToArray();
        var steps = older.Zip(older.Skip(1), static (first, second) => second - first).Distinct();
        Assert.Equal(0, kept[0]);
        Assert.InRange(kept.Length, 61, MostKeptSamples - 1);
        Assert.Equal(Enumerable.Range(seconds - 61, 61), recent);
        _ = Assert.Single(steps);
    }

    [Fact]
    public void WhenAGameRunsOnlyEverySecondSecond_ThenThereIsStillRoomForTheNextSample()
    {
        InitializeOrSkip();

        for (var frame = 0; frame < 1000; frame++)
        {
            ShowFrameOf(2000);
        }

        Assert.InRange(ReadSampleSeconds().Length, 31, MostKeptSamples - 1);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALongRun_WhenAFrameSkipsASecondThatIsKept_ThenTheNextOneIsKeptInstead()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(961, 1);
        var step = ReadSampleSeconds()[1];
        var skipped = ((961 / step) + 1) * step;
        RunSecondsWithJobs(skipped - 961, 1);

        ShowFrameOf(2000);
        RunSecondsWithJobs(200, 1);

        var kept = ReadSampleSeconds();
        Assert.InRange(step, 2, 60);
        Assert.DoesNotContain(skipped, kept);
        Assert.Contains(skipped + 1, kept);
    }

    [Fact]
    public void GivenTheMostBudgets_WhenTheyAllChangeInEachSecond_ThenTheUiHasRoomAndTheLastShareAnArea()
    {
        InitializeOrSkip();
        AddBudgets(MostBudgets - DefaultBudgetCount);

        for (var second = 0; second < MostKeptSamples - 1; second++)
        {
            SetAddedBudgets((1 + (second % 2)) * Megabyte);
            ShowFrameOf(1000);
        }

        ShowMemoryHistory();

        var text = ReadText();
        Assert.Contains("Other16.0MBB12", text, StringComparison.Ordinal);
        Assert.DoesNotContain("B13", text, StringComparison.Ordinal);
        Assert.NotEmpty(FindQuads(DevUiColors.BlockOther));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(160)]
    [InlineData(Height)]
    public void WhenTheLimitIsInView_ThenItsNameIsInThePlot(int height)
    {
        InitializeOrSkip();
        SetJobsBudget(1024 * Megabyte, JobsLimit, 1024 * Megabyte);
        ShowMemoryHistory();

        ShowMemoryBudgetsIn(Width, height);

        var plot = DevUi.State.MemoryHistory.Plot;
        var name = Ui.State.Shapes.Items.ToArray().First(static quad => UiTestFont.IsGlyph(quad) && UiTestFont.GetCodePoint(quad) == 'L');
        Assert.Contains("Limit1.50GB", ReadText(), StringComparison.Ordinal);
        Assert.InRange(name.TopLeft.Y, plot.Position.Y, plot.Position.Y + plot.Size.Y);
    }

    [Theory]
    [InlineData(1280, 5)]
    [InlineData(320, 2)]
    public void WhenThePlotIsNarrow_ThenOnlyTheFirstAndLastTimeAreUnderIt(int width, int count)
    {
        InitializeOrSkip();
        RunSecondsWithJobs(690, 1);
        ShowMemoryHistory();

        ShowMemoryBudgetsIn(width, Height);

        var plot = DevUi.State.MemoryHistory.Plot;
        var glyphs = Ui.State.Shapes.Items.ToArray()
            .Where(static quad => UiTestFont.IsGlyph(quad) && UiTestFont.GetCodePoint(quad) == 's')
            .Where(quad => quad.TopLeft.Y > plot.Position.Y + plot.Size.Y && quad.BottomRight.Y < plot.Position.Y + plot.Size.Y + 20);
        Assert.Equal(count, glyphs.Count());
    }

    [Theory]
    [InlineData(Key.LeftArrow, 1, "At8s", "1sago")]
    [InlineData(Key.LeftArrow, 3, "At6s", "3sago")]
    [InlineData(Key.LeftArrow, 20, "At0s", "9sago")]
    [InlineData(Key.RightArrow, 1, "Now,9s", "inuse")]
    public void WhenTheCursorMoves_ThenTheLineSaysWhenItIs(
        Key key,
        int presses,
        string time,
        string end)
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 1);
        ShowMemoryHistory();

        for (var press = 0; press < presses; press++)
        {
            _ = Down(key);
        }

        RunFrame();

        var text = ReadText();
        Assert.Contains(time, text, StringComparison.Ordinal);
        Assert.Contains(end + "←→", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenACursorInThePast_WhenTimePasses_ThenItStaysAndTheListIsOfItsTime()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(5, 64);
        RunSecondsWithJobs(5, 128);
        ShowMemoryHistory();
        for (var press = 0; press < 6; press++)
        {
            _ = Down(Key.LeftArrow);
        }

        RunSecondsWithJobs(3, 192);

        var text = ReadText();
        Assert.Contains("At3s", text, StringComparison.Ordinal);
        Assert.Contains("Jobs64.0MB", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenACursorInThePast_WhenItMovesToTheEnd_ThenItFollowsTheTimeAgain()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(5, 1);
        ShowMemoryHistory();
        _ = Down(Key.LeftArrow);
        _ = Down(Key.RightArrow);

        RunSecondsWithJobs(3, 1);

        Assert.Contains("Now,7s", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhenThePlotIsClicked_ThenTheCursorIsThere(int scale)
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        ShowAtScale(scale);
        var plot = DevUi.State.MemoryHistory.Plot;

        var isUsed = Click((plot.Position + (plot.Size * new Vector2(0.45f, 0.5f))) * scale);
        ShowAtScale(scale);

        Assert.True(isUsed);
        Assert.Contains("At4s", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAClickIsNotOnThePlot_ThenItIsTheViewsAndTheCursorStays()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        var plot = DevUi.State.MemoryHistory.Plot;

        var isBelowUsed = Click(plot.Position + new Vector2(10, plot.Size.Y + 1));
        var isRightButtonUsed = SendMouse(InputEventType.MouseButtonDown, MouseButton.Right, plot.Position + new Vector2(10));
        RunFrame();

        Assert.True(isBelowUsed);
        Assert.True(isRightButtonUsed);
        Assert.Contains("Now,9s", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenZIsPressed_ThenOnlyTheLastMinuteIsShownAndThenTheWholeRun()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(100, 64);
        RunSecondsWithJobs(30, 128);
        ShowMemoryHistory();
        var whole = FindAreas(JobsArea);

        _ = Down(Key.Z);
        _ = Send(InputEventType.KeyRepeat, Key.Z);
        RunFrame();
        var lastMinute = FindAreas(JobsArea);
        var text = ReadText();
        _ = Down(Key.Z);
        RunFrame();

        Assert.Equal(100f / 130, GetWidth(whole[0]) / (GetWidth(whole[0]) + GetWidth(whole[1])), 0.01f);
        Assert.Equal(31f / 61, GetWidth(lastMinute[0]) / (GetWidth(lastMinute[0]) + GetWidth(lastMinute[1])), 0.01f);
        Assert.Contains("ZZoom:Lastminute", text, StringComparison.Ordinal);
        Assert.Contains("1m09s", text, StringComparison.Ordinal);
        Assert.Contains("ZZoom:Wholerun", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenRIsPressedTwice_ThenTheHistoryStartsOver()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();

        _ = Down(Key.R);
        RunFrame();
        var question = ReadText();
        _ = Down(Key.R);
        RunSecondsWithJobs(3, 64);

        Assert.Contains("Startover?Thisclearsthehistory.PressRagaintoclear,oranythingelsetokeepit.", question, StringComparison.Ordinal);
        Assert.Contains("RPressagaintostartover", question, StringComparison.Ordinal);
        Assert.Contains("Running9s", question, StringComparison.Ordinal);
        Assert.Equal([0, 1, 2], ReadSampleSeconds());
        Assert.DoesNotContain("Startover?", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenACursorInThePast_WhenTheHistoryStartsOver_ThenTheCursorIsAtNow()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        _ = Down(Key.LeftArrow);

        _ = Down(Key.R);
        _ = Down(Key.R);
        RunSecondsWithJobs(3, 64);

        Assert.Contains("Now,2s", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.Escape)]
    [InlineData(Key.P)]
    public void GivenTheQuestionToStartOver_WhenAnotherKeyIsPressed_ThenTheHistoryIsKept(Key key)
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        _ = Down(Key.R);

        _ = Down(key);
        RunFrame();

        Assert.DoesNotContain("Startover?", ReadText(), StringComparison.Ordinal);
        Assert.False(DevUi.State.MemoryHistory.IsStartOverAsked);
        Assert.True(ReadSampleSeconds().Length >= 10);
    }

    [Fact]
    public void GivenTheQuestionToStartOver_WhenTheGameIsClicked_ThenTheHistoryIsKept()
    {
        InitializeOrSkip();
        ShowMemoryHistory();
        _ = Down(Key.R);

        _ = Click(Vector2.Zero);

        Assert.False(DevUi.State.MemoryHistory.IsStartOverAsked);
    }

    [Fact]
    public void WhenRIsHeldDown_ThenTheHistoryIsKept()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();

        HoldDown(Key.R);

        Assert.True(DevUi.State.MemoryHistory.IsStartOverAsked);
        Assert.Equal(10, ReadSampleSeconds().Length);
    }

    [Theory]
    [InlineData(200, "200MBof500MB", false, false, false)]
    [InlineData(300, "300MBof500MB", true, false, false)]
    [InlineData(450, "450MBof500MB,nearlyfull", true, true, false)]
    [InlineData(501, "501MBof500MB,overbudget", true, false, true)]
    public void WhenTheBudgetsFillUp_ThenTheHeaderSaysSoAndTheLimitComesIntoView(
        long megabytes,
        string text,
        bool isLimitShown,
        bool isWarning,
        bool isError)
    {
        InitializeOrSkip();
        ShowMemoryHistory();
        ref var general = ref MemoryRegistryFunctions.GetBudget(Memory.GeneralBudget.Handle);
        ref var entities = ref MemoryRegistryFunctions.GetBudget(Memory.EntitiesBudget.Handle);
        var (generalUsed, generalLimit, entitiesLimit) = (general.Allocated, general.Limit, entities.Limit);
        (general.Allocated, general.Limit, entities.Limit) = (0, 0, 0);
        SetJobsBudget(megabytes * Megabyte, 500 * Megabyte, megabytes * Megabyte);

        ShowFrameOf(1000);

        var shown = ReadText();
        general.Allocated += generalUsed;
        (general.Limit, entities.Limit) = (generalLimit, entitiesLimit);
        Assert.Contains(text, shown, StringComparison.Ordinal);
        Assert.Equal(isLimitShown, shown.Contains("Limit500MB", StringComparison.Ordinal));
        Assert.Equal(isWarning, HasColor(UiColors.Warning));
        Assert.Equal(isError, HasColor(UiColors.Error));
    }

    [Fact]
    public void WhenTheHistoryIsDrawn_ThenTheAreasAreOnEachOtherInThePlot()
    {
        InitializeOrSkip();
        SetJobsBudget(64 * Megabyte, JobsLimit, 64 * Megabyte);
        SetBudget(
            Memory.GpuBudget,
            32 * Megabyte,
            152 * Megabyte,
            32 * Megabyte);

        ShowMemoryHistory();

        var plot = DevUi.State.MemoryHistory.Plot;
        var jobs = Assert.Single(FindAreas(JobsArea));
        var gpu = Assert.Single(FindAreas(JobsArea + 1));
        Assert.Equal(plot.Position.X, jobs.TopLeft.X);
        Assert.Equal(plot.Size.X, GetWidth(jobs));
        Assert.Equal(jobs.TopLeft.Y - 1, gpu.BottomRight.Y);
        Assert.Equal(2, GetHeight(jobs) / GetHeight(gpu), 0.05f);
        Assert.InRange(gpu.TopLeft.Y, plot.Position.Y, plot.Position.Y + plot.Size.Y);
    }

    [Fact]
    public void GivenALongRun_WhenTheCursorMovesFromNow_ThenItMovesFarEnoughToSee()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(3000, 1);
        ShowMemoryHistory();
        ref readonly var view = ref DevUi.State.MemoryHistory;

        _ = Down(Key.LeftArrow);

        Assert.InRange((2999 - view.CursorSecond) * view.PixelsPerSecond, 2, 10);
    }

    [Fact]
    public void GivenALongRun_WhenItStartsOver_ThenEachSecondIsKeptAgain()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(1000, 1);
        ShowMemoryHistory();
        _ = Down(Key.R);
        _ = Down(Key.R);

        RunSecondsWithJobs(150, 1);

        Assert.Equal(Enumerable.Range(0, 150), ReadSampleSeconds());
    }

    [Fact]
    public void GivenASpikeBeforeTheLastMinute_WhenZIsPressed_ThenTheAreasFillThePlotAgain()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(2, 250);
        RunSecondsWithJobs(70, 50);
        ShowMemoryHistory();
        var before = GetHeight(FindAreas(JobsArea)[^1]);

        _ = Down(Key.Z);
        RunFrame();

        Assert.InRange(GetHeight(Assert.Single(FindAreas(JobsArea))), before * 3, before * 6);
    }

    [Fact]
    public void GivenACursorBeforeTheLastMinute_WhenZIsPressed_ThenItIsAtTheFirstMomentShown()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(100, 1);
        ShowMemoryHistory();
        _ = Click(DevUi.State.MemoryHistory.Plot.Position + new Vector2(1));

        _ = Down(Key.Z);
        RunFrame();

        Assert.Contains("At39s", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenALongRun_WhenTheCursorMovesBack_ThenItIsAtTheSampleBefore()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(3000, 1);
        ShowMemoryHistory();
        _ = Click(DevUi.State.MemoryHistory.Plot.Position + new Vector2(DevUi.State.MemoryHistory.Plot.Size.X / 2, 1));
        var held = DevUi.State.MemoryHistory.CursorSecond;

        _ = Down(Key.LeftArrow);
        var back = DevUi.State.MemoryHistory.CursorSecond;
        _ = Down(Key.RightArrow);

        var seconds = ReadSampleSeconds();
        Assert.Equal(Array.IndexOf(seconds, held) - 1, Array.IndexOf(seconds, back));
        Assert.Equal(held, DevUi.State.MemoryHistory.CursorSecond);
    }

    [Fact]
    public void WhenTheUiStartsAgain_ThenTheHistoryDoesToo()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 1);

        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        RunFrame();

        Assert.Equal([0], ReadSampleSeconds());
    }

    [Fact]
    public void WhenTheHistoryIsDrawn_ThenOneSeeThroughSurfaceIsInEachPlace()
    {
        InitializeOrSkip();

        ShowMemoryHistory();
        _ = Down(Key.R);
        RunFrame();

        var surfaces = FindSurfaces();
        var size = Ui.GetSafeArea(GameArea).Size;
        Assert.Equal(size.X * size.Y, surfaces.Sum(static surface => GetArea(surface)), 1f);
        Assert.DoesNotContain(surfaces, surface => surfaces.Any(other => AreOverlapping(surface, other)));
    }

    [Fact]
    public void WhenEscapeIsPressed_ThenTheHistoryStaysAndTheKeysAreTheGames()
    {
        InitializeOrSkip();
        ShowMemoryHistory();

        _ = Down(Key.Escape);
        var isNextUsed = Down(Key.LeftArrow);
        RunFrame();

        var text = ReadText();
        Assert.False(isNextUsed);
        Assert.StartsWith("Memoryhistory", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Close", text, StringComparison.Ordinal);
        Assert.True(HasOutline(Ui.GetSafeArea(GameArea).Size, UiColors.BorderStrong));
    }

    [Theory]
    [InlineData(1280, 160)]
    [InlineData(320, 720)]
    [InlineData(200, 120)]
    public void WhenTheScreenIsSmall_ThenTheHistoryStaysInIt(int width, int height)
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();

        ShowMemoryBudgetsIn(width, height);

        var outline = FindMenuOutline();
        Assert.StartsWith("Memoryhistory", ReadText(), StringComparison.Ordinal);
        Assert.All(FindAreas(JobsArea), area => Assert.InRange(area.BottomRight.Y, outline.TopLeft.Y, outline.BottomRight.Y));
        Assert.All(FindAreas(JobsArea), area => Assert.InRange(area.BottomRight.X, outline.TopLeft.X, outline.BottomRight.X));
    }

    private static void ShowMemoryHistory()
    {
        ShowProfilePage();
        _ = Down(Key.DownArrow);
        _ = Down(Key.DownArrow);
        _ = Down(Key.Enter);
        RunFrame();
    }

    private static void AddBudgets(int count)
    {
        ref var memory = ref MemoryRegistryFunctions.GetState();
        for (var number = 1; number <= count; number++)
        {
            var name = new StringInline(Encoding.UTF8.GetBytes($"B{number}"));
            memory.Budgets[memory.BudgetCount++] = MemoryBudget.Create(name, 64 * Megabyte, isMeasured: false);
        }
    }

    private static void SetAddedBudgets(long used)
    {
        foreach (var budget in Memory.Budgets[DefaultBudgetCount..])
        {
            SetBudget(
                budget,
                used,
                64 * Megabyte,
                used);
        }
    }

    private static void RemoveAddedBudgets()
    {
        ref var memory = ref MemoryRegistryFunctions.GetState();
        while (memory.BudgetCount > DefaultBudgetCount)
        {
            memory.BudgetCount--;
            memory.Budgets[memory.BudgetCount].Destroy();
        }
    }

    private static void RunSecondsWithJobs(int seconds, long megabytes)
    {
        SetJobsBudget(megabytes * Megabyte, JobsLimit, megabytes * Megabyte);
        for (var second = 0; second < seconds; second++)
        {
            ShowFrameOf(1000);
        }
    }

    private static int[] ReadSampleSeconds()
    {
        return [.. DevUi.State.MemorySamples.Items.AsSpan().ToArray().Select(static sample => sample.Second)];
    }

    private static Shape[] FindAreas(int area)
    {
        var color = area == JobsArea ? DevUiColors.Block3 : DevUiColors.Block4;
        return [.. FindQuads(color).Where(static quad => quad.CornerRadii == Vector4.Zero)];
    }

    private static float GetWidth(in Shape shape)
    {
        return shape.BottomRight.X - shape.TopLeft.X;
    }

    private static float GetHeight(in Shape shape)
    {
        return shape.BottomRight.Y - shape.TopLeft.Y;
    }
}
