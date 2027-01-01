// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const int MostMarks = 64;

    [Fact]
    public void WhenASnapshotIsTaken_ThenTheHistoryHasALineWithItsNameAtThatMoment()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();

        _ = Down(Key.C);
        RunSecondsWithJobs(10, 64);
        _ = Down(Key.RightArrow);
        RunFrame();

        ref readonly var view = ref DevUi.State.MemoryHistory;
        var line = Assert.Single(FindMarks());
        var name = Assert.Single(FindMarkNames());
        Assert.Equal(view.Plot.Position.X + (9 * view.PixelsPerSecond), line.TopLeft.X, 1f);
        Assert.Equal(view.Plot.Position.Y, line.TopLeft.Y);
        Assert.Equal(line.TopLeft.X, (name.TopLeft.X + name.BottomRight.X) / 2, 1f);
        Assert.Equal(2, CountInText("Snapshot1"));
        Assert.Contains("Snapshot1wastakenat9s.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASnapshotFromTheMenu_WhenTheHistoryIsShown_ThenItIsMarkedToo()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowSnapshotRow();
        _ = Down(Key.Enter);
        _ = Down(Key.Grave);

        ShowMemoryHistory();

        _ = Assert.Single(FindMarks());
    }

    [Fact]
    public void WhenASnapshotCannotBeSaved_ThenNothingIsMarked()
    {
        InitializeOrSkip();
        _ = Directory.CreateDirectory(PlayerDataFolder.FolderPath);
        System.IO.File.WriteAllText(SnapshotsFolder, string.Empty);
        ShowMemoryHistory();

        _ = Down(Key.C);
        RunFrame();

        Assert.Empty(FindMarks());
    }

    [Fact]
    public void GivenTwoMarks_WhenTheBracketsArePressed_ThenTheCursorMovesFromOneToTheNextAndThenToNow()
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(10, 20, 30);

        var moments = new List<int>();
        foreach (var key in new[] { Key.LeftBracket, Key.LeftBracket, Key.LeftBracket, Key.RightBracket, Key.RightBracket, Key.RightBracket })
        {
            _ = Down(key);
            moments.Add(ReadCursorSecond());
        }

        Assert.Equal([29, 9, 9, 29, 59, 59], moments);
        Assert.False(DevUi.State.MemoryHistory.IsCursorHeld);
    }

    [Fact]
    public void GivenACursorAtAMark_WhenTheHistoryIsDrawn_ThenTheLineUnderItNamesTheSnapshotAndItsTime()
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(10, 20, 30);
        _ = Down(Key.LeftBracket);
        _ = Down(Key.LeftBracket);
        RunFrame();
        var atTheFirst = ReadText();

        _ = Down(Key.LeftArrow);
        RunFrame();
        var beforeTheFirst = ReadText();

        Assert.Contains("50sagoSnapshot1wastakenat9s.", atTheFirst, StringComparison.Ordinal);
        Assert.DoesNotContain("wastaken", beforeTheFirst, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenALongRun_WhenOldSamplesAreRemoved_ThenTheMarkedOnesStayAndTheBracketsReachEach()
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(104, 7, 2000);

        _ = Down(Key.LeftBracket);
        var second = ReadCursorSecond();
        _ = Down(Key.LeftBracket);
        var first = ReadCursorSecond();
        _ = Down(Key.RightBracket);
        var secondAgain = ReadCursorSecond();

        Assert.Equal(110, second);
        Assert.Equal(103, first);
        Assert.Equal(110, secondAgain);
    }

    [Fact]
    public void WhenASnapshotIsTakenInEachSecond_ThenTheLastOnesAreMarkedAndThereIsRoomForMoreSamples()
    {
        InitializeOrSkip();
        ShowMemoryHistory();
        for (var second = 0; second < MostMarks + 10; second++)
        {
            _ = Down(Key.C);
            ShowFrameOf(1000);
        }

        RunSecondsWithJobs(1000, 1);

        var numbers = DevUi.State.MemorySamples.Items.AsSpan().ToArray().Select(static sample => sample.SnapshotNumber).Where(static number => number > 0);
        Assert.Equal(Enumerable.Range(11, MostMarks), numbers);
        Assert.InRange(ReadSampleSeconds().Length, 61, MostKeptSamples - 1);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenMarks_WhenTheHistoryStartsOver_ThenItSaysSoFirstAndTheMarksAreGone()
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(10, 20, 30);

        _ = Down(Key.R);
        RunFrame();
        var question = ReadText();
        _ = Down(Key.R);
        RunFrame();

        Assert.Contains("Startover?Thisclearsthehistoryanditsmarks.Savedsnapshotsarekept.", question, StringComparison.Ordinal);
        Assert.Empty(FindMarks());
        Assert.Equal(2, FindSnapshots().Length);
    }

    [Fact]
    public void GivenAHistoryThatJustStartedOver_WhenASnapshotIsTakenInTheSameFrame_ThenItIsMarkedAtTheStart()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        _ = Down(Key.R);
        _ = Down(Key.R);

        _ = Down(Key.C);
        RunSecondsWithJobs(5, 64);

        ref readonly var sample = ref DevUi.State.MemorySamples.Items[0];
        Assert.Equal(0, sample.Second);
        Assert.Equal(1, sample.SnapshotNumber);
    }

    [Fact]
    public void GivenAMarkBeforeTheLastMinute_WhenZIsPressed_ThenItIsNotShownAndTheBracketStays()
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(10, 100, 30);
        _ = Down(Key.Z);
        RunFrame();
        var marks = FindMarks();
        var names = FindMarkNames();

        _ = Down(Key.LeftBracket);
        _ = Down(Key.LeftBracket);

        _ = Assert.Single(marks);
        _ = Assert.Single(names);
        Assert.Equal(109, ReadCursorSecond());
    }

    [Fact]
    public void GivenAMarkBeforeALongBreak_WhenTheLastMinuteIsShown_ThenTheMarkIsNot()
    {
        InitializeOrSkip();
        ShowMemoryHistory();
        _ = Down(Key.C);
        ShowFrameOf(300_000);
        RunSecondsWithJobs(5, 1);

        _ = Down(Key.Z);
        RunFrame();

        Assert.Empty(FindMarks());
        Assert.Empty(FindMarkNames());
    }

    [Fact]
    public void GivenMemoryThatGrewInThisSecond_WhenASnapshotIsTaken_ThenItsMomentHasThatMemory()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        SetJobsBudget(128 * Megabyte, JobsLimit, 128 * Megabyte);

        _ = Down(Key.C);

        var samples = DevUi.State.MemorySamples.Items;
        ref readonly var sample = ref samples[samples.Count - 1];
        Assert.Equal(1, sample.SnapshotNumber);
        Assert.Equal(128 * Megabyte, sample.StackedBytes[JobsArea] - sample.StackedBytes[JobsArea - 1]);
    }

    [Fact]
    public void WhenMarksAreCloseTogether_ThenEachHasALineAndNamesDoNotCoverEachOther()
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(100, 1, 1);

        _ = Down(Key.RightArrow);
        RunFrame();

        var plot = DevUi.State.MemoryHistory.Plot;
        var name = Assert.Single(FindMarkNames());
        Assert.Equal(2, FindMarks().Length);
        Assert.Equal(2, CountInText("Snapshot2"));
        Assert.Equal(0, CountInText("Snapshot1"));
        Assert.Equal(plot.Position.X + plot.Size.X, name.BottomRight.X);
    }

    [Fact]
    public void GivenALongRun_WhenASnapshotIsTaken_ThenItsLineIsInThePlot()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(5000, 1);
        ShowMemoryHistory();

        _ = Down(Key.C);
        RunFrame();

        var plot = DevUi.State.MemoryHistory.Plot;
        Assert.Equal(plot.Position.X + plot.Size.X, Assert.Single(FindMarks()).BottomRight.X);
    }

    [Fact]
    public void GivenAMarkAtTheStart_WhenTheCursorIsOnIt_ThenItsWholeNameIsInThePlotOverTheCursor()
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(1, 10, 10);

        _ = Down(Key.LeftBracket);
        _ = Down(Key.LeftBracket);
        RunFrame();

        var shapes = Ui.State.Shapes.Items.ToArray();
        var names = FindMarkNames();
        var height = DevUi.State.MemoryHistory.Plot.Size.Y;
        var cursor = Array.FindIndex(shapes, shape => shape.Color == UiColors.Accent && GetHeight(shape) == height);
        var firstName = Array.FindIndex(shapes, static shape => shape.Color == UiColors.BackgroundRaised && shape.BorderColor == UiColors.BorderStrong);
        Assert.Equal(2, names.Length);
        Assert.Equal(GetWidth(names[0]), GetWidth(names[1]));
        Assert.InRange(cursor, 0, firstName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenTheHistoryIsShown_ThenTheBracketsAreNamedOnlyWithAMark(bool hasMark)
    {
        InitializeOrSkip();
        ShowMemoryHistory();

        if (hasMark)
        {
            _ = Down(Key.C);
        }

        RunFrame();

        Assert.Equal(hasMark, ReadText().Contains("Moveintime[]SnapshotCTakesnapshot", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(1280, 160)]
    [InlineData(200, 120)]
    public void GivenAMark_WhenTheScreenIsSmall_ThenItStaysInTheHistory(int width, int height)
    {
        InitializeOrSkip();
        ShowHistoryWithMarks(1, 5, 5);

        ShowMemoryBudgetsIn(width, height);

        var plot = DevUi.State.MemoryHistory.Plot;
        Assert.Equal(2, FindMarks().Length);
        Assert.All(FindMarks(), mark => Assert.InRange(mark.TopLeft.X, plot.Position.X, plot.Position.X + plot.Size.X - 1));
        Assert.All(FindMarkNames(), name => Assert.InRange(name.BottomRight.Y, plot.Position.Y, plot.Position.Y + plot.Size.Y));
        Assert.All(FindMarkNames(), name => Assert.True(name.TopLeft.X >= plot.Position.X));
    }

    private static void ShowHistoryWithMarks(
        int secondsBefore,
        int secondsBetween,
        int secondsAfter)
    {
        RunSecondsWithJobs(secondsBefore, 64);
        ShowMemoryHistory();
        _ = Down(Key.C);
        RunSecondsWithJobs(secondsBetween, 64);
        _ = Down(Key.C);
        RunSecondsWithJobs(secondsAfter, 64);
    }

    private static int ReadCursorSecond()
    {
        ref readonly var view = ref DevUi.State.MemoryHistory;
        return view.IsCursorHeld ? view.CursorSecond : ReadSampleSeconds()[^1];
    }

    private static int CountInText(string text)
    {
        return ReadText().Split(text).Length - 1;
    }

    private static Shape[] FindMarks()
    {
        var height = DevUi.State.MemoryHistory.Plot.Size.Y;
        return [.. FindQuads(UiColors.Text).Where(quad => !UiTestFont.IsGlyph(quad) && GetWidth(quad) == 1 && GetHeight(quad) == height)];
    }

    private static Shape[] FindMarkNames()
    {
        return [.. FindQuads(UiColors.BackgroundRaised).Where(static quad => quad.BorderColor == UiColors.BorderStrong)];
    }
}
