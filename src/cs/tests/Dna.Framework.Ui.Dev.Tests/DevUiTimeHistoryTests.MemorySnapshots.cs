// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const int SnapshotRow = 4;
    private const int BudgetUsed = 2;
    private const int AllocatorGeneration = 4;
    private const int ItemAllocator = 2;
    private const int ItemBytes = 3;
    private const int ItemPlace = 4;

    private static string SnapshotsFolder => PlayerDataFolder.GetPath("snapshots");

    [Fact]
    public void GivenTheProfilePage_WhenTheSnapshotRowIsChosen_ThenAFileIsSavedAndTheMenuSaysSo()
    {
        InitializeOrSkip();
        ShowSnapshotRow();
        var before = ReadText();

        _ = Down(Key.Enter);
        RunFrameWithClock();

        Assert.Contains("Savesallthatisinmemorynowtoafile.", before, StringComparison.Ordinal);
        Assert.Contains("Snapshot1saved.", ReadText(), StringComparison.Ordinal);
        Assert.True(DevUi.State.Menu.IsShown);
        Assert.False(_clock.IsPaused);
        _ = Assert.Single(FindSnapshots());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTheSnapshotRow_WhenLeftIsPressed_ThenNoSnapshotIsTaken()
    {
        InitializeOrSkip();
        ShowSnapshotRow();

        _ = Down(Key.LeftArrow);
        RunFrame();

        Assert.Empty(FindSnapshots());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenAMemoryView_WhenCIsPressed_ThenAFileIsSavedAndTheViewSaysSo(int row)
    {
        InitializeOrSkip();
        ShowProfileRow(row);
        var before = ReadText();

        _ = Down(Key.C);
        RunFrameWithClock();

        Assert.Contains("CTakesnapshot", before, StringComparison.Ordinal);
        Assert.DoesNotContain("saved", before, StringComparison.Ordinal);
        Assert.Contains("Snapshot1saved.", ReadText(), StringComparison.Ordinal);
        Assert.False(_clock.IsPaused);
        _ = Assert.Single(FindSnapshots());
    }

    [Fact]
    public void GivenATimeHistory_WhenCIsPressed_ThenNoSnapshotIsTaken()
    {
        InitializeOrSkip();
        ShowProfileRow(0);

        _ = Down(Key.C);
        RunFrame();

        Assert.Empty(FindSnapshots());
        Assert.DoesNotContain("Takesnapshot", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenCIsHeldDown_ThenOneSnapshotIsTakenAndItStaysNamed()
    {
        InitializeOrSkip();
        ShowMemoryHistory();

        HoldDown(Key.C);
        RunFrame();

        _ = Assert.Single(FindSnapshots());
        Assert.Contains("Snapshot1saved.", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenASavedSnapshot_WhenAnotherKeyIsPressed_ThenTheViewNoLongerNamesIt(int row)
    {
        InitializeOrSkip();
        ShowProfileRow(row);
        _ = Down(Key.C);

        _ = Down(Key.LeftArrow);
        RunFrame();

        Assert.DoesNotContain("saved", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenASavedSnapshot_WhenTheViewIsClicked_ThenItNoLongerNamesIt(int row)
    {
        InitializeOrSkip();
        ShowProfileRow(row);
        _ = Down(Key.C);

        _ = Click(new Vector2(Width / 2, Height / 2));
        RunFrame();

        Assert.DoesNotContain("saved", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASavedSnapshot_WhenAnotherRowHasTheFocus_ThenItsOwnHintIsShown()
    {
        InitializeOrSkip();
        ShowSnapshotRow();
        _ = Down(Key.Enter);

        _ = Down(Key.UpArrow);
        _ = Down(Key.DownArrow);
        RunFrame();

        Assert.Contains("Savesallthatisinmemorynowtoafile.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPausedGame_WhenASnapshotIsTaken_ThenTheMenuSaysSo()
    {
        InitializeOrSkip();
        ShowSnapshotRow();
        _ = Down(Key.P);
        RunFrameWithClock();

        _ = Down(Key.Enter);
        RunFrameWithClock();

        Assert.True(_clock.IsPaused);
        Assert.Contains("Snapshot1saved.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTheQuestionToStartOver_WhenCIsPressed_ThenTheHistoryIsKeptAndTheSnapshotIsSaved()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        _ = Down(Key.R);

        _ = Down(Key.C);
        RunFrame();

        Assert.Equal(10, ReadSampleSeconds().Length);
        Assert.DoesNotContain("Startover?", ReadText(), StringComparison.Ordinal);
        Assert.Contains("Snapshot1saved.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenSnapshots_WhenTheHistoryStartsOver_ThenTheFilesAreKeptAndTheNumbersGoOn()
    {
        InitializeOrSkip();
        ShowMemoryHistory();
        _ = Down(Key.C);
        _ = Down(Key.C);
        _ = Down(Key.R);
        _ = Down(Key.R);

        _ = Down(Key.C);
        RunFrame();

        var names = FindSnapshots().Select(static path => Path.GetFileNameWithoutExtension(path).Split('_')).ToArray();
        Assert.Contains("Snapshot3saved.", ReadText(), StringComparison.Ordinal);
        Assert.Equal(["1", "2", "3"], names.Select(static name => name[2]));
        _ = Assert.Single(names.Select(static name => name[0] + name[1]).Distinct());
    }

    [Fact]
    public void WhenASnapshotIsSaved_ThenItSaysWhichAndWhenAndEnds()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(3, 1);
        ShowMemoryHistory();

        _ = Down(Key.C);

        var lines = ReadSnapshot(1);
        Assert.Equal(["dna memory snapshot", "1"], lines[0]);
        Assert.Equal(["number", "1"], lines[1]);
        Assert.Equal("seconds", lines[2][0]);
        Assert.InRange(double.Parse(lines[2][1], CultureInfo.InvariantCulture), 3, 4);
        Assert.Equal(["end"], lines[^1]);
    }

    [Fact]
    public void WhenASnapshotIsSaved_ThenEachBudgetIsInItWithWhatItUsesAndItsLimit()
    {
        InitializeOrSkip();
        SetBudget(
            Memory.GpuBudget,
            30 * Megabyte,
            152 * Megabyte,
            40 * Megabyte);

        TakeSnapshot();

        var budgets = FindLines(ReadSnapshot(1), "budget");
        var gpu = Assert.Single(budgets, static line => line[^1] == "GPU");
        Assert.Equal(["General", "Entities", "Jobs", "GPU"], budgets.Select(static line => line[^1]));
        Assert.Equal(["31457280", "159383552", "41943040", "1"], gpu[BudgetUsed..^1]);
    }

    [Fact]
    public void WhenASnapshotIsSaved_ThenItsBlocksAndStacksAddUpToTheGeneralBudget()
    {
        InitializeOrSkip();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Snapshot test"u8);
        var heap = Memory.CreateHeap(allocator, "Snapshot heap"u8);
        var inHeap = heap.Allocate(1000);
        var block = allocator.Allocate(5000);

        TakeSnapshot();

        var lines = ReadSnapshot(1);
        var general = Assert.Single(FindLines(lines, "budget"), static line => line[^1] == "General");
        var ownAllocators = FindLines(lines, "allocator").Where(line => line[2] == general[1] && line[3] == "0").Select(static line => line[1]).ToHashSet();
        var items = FindLines(lines, "block").Concat(FindLines(lines, "stack")).Where(line => ownAllocators.Contains(line[ItemAllocator]));
        Assert.Equal(long.Parse(general[BudgetUsed], CultureInfo.InvariantCulture), items.Sum(static line => long.Parse(line[ItemBytes], CultureInfo.InvariantCulture)));
        allocator.Free(block);
        heap.Free(inHeap);
        heap.Destroy();
        allocator.Destroy();
    }

    [Fact]
    public void GivenABlockInAHeap_WhenASnapshotIsSaved_ThenItHasItsSizeItsHeapAndItsLineOfCode()
    {
        InitializeOrSkip();
        var heap = Memory.CreateHeap(Memory.Allocator, "Snapshot heap"u8);
        var block = heap.Allocate(1234);

        TakeSnapshot();

        var lines = ReadSnapshot(1);
        var source = Assert.Single(FindLines(lines, "allocator"), static line => line[^1] == "General");
        var allocator = Assert.Single(FindLines(lines, "allocator"), static line => line[^1] == "Snapshot heap");
        var saved = Assert.Single(FindLines(lines, "block"), line => line[ItemAllocator] == allocator[1]);
        Assert.Equal(source[1], allocator[3]);
        Assert.Equal("1234", saved[ItemBytes]);
        Assert.Matches(@"DevUiTimeHistoryTests\.MemorySnapshots\.cs:\d+$", saved[ItemPlace]);
        heap.Free(block);
        heap.Destroy();
    }

    [Fact]
    public void GivenTwoSnapshots_WhenABlockIsFreedAndItsAddressIsLentAgain_ThenOnlyTheKeptBlockIsInBoth()
    {
        InitializeOrSkip();
        var pool = Memory.CreatePool(
            Memory.Allocator,
            "Snapshot pool"u8,
            64,
            2);
        var kept = pool.Allocate();
        var freed = pool.Allocate();
        TakeSnapshot();
        pool.Free(freed);
        var lent = pool.Allocate();

        _ = Down(Key.C);

        var first = ReadItems(1, "block", "Snapshot pool");
        var second = ReadItems(2, "block", "Snapshot pool");
        Assert.Equal(2, first.Count);
        Assert.Equal(2, second.Count);
        _ = Assert.Single(first.Keys.Intersect(second.Keys));
        pool.Free(kept);
        pool.Free(lent);
        pool.Destroy();
    }

    [Fact]
    public void GivenTwoSnapshots_WhenABlockAndAStackGrow_ThenTheyAreTheSameOnesWithMoreBytes()
    {
        InitializeOrSkip();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Snapshot test"u8);
        var block = allocator.Allocate(100);
        var array = ArrayDynamic.Create<byte>(allocator);
        TakeSnapshot();
        block = allocator.Reallocate(block, 1 << 20);
        _ = array.AddRange(new byte[1 << 20]);

        _ = Down(Key.C);

        var blockBefore = Assert.Single(ReadItems(1, "block", "Snapshot test"));
        var blockAfter = Assert.Single(ReadItems(2, "block", "Snapshot test"));
        var stackBefore = Assert.Single(ReadItems(1, "stack", "Snapshot test"));
        var stackAfter = Assert.Single(ReadItems(2, "stack", "Snapshot test"));
        Assert.Equal(blockBefore.Key, blockAfter.Key);
        Assert.Equal(100, blockBefore.Value);
        Assert.Equal(1 << 20, blockAfter.Value);
        Assert.Equal(stackBefore.Key, stackAfter.Key);
        Assert.InRange(stackBefore.Value, 1, (1 << 20) - 1);
        Assert.InRange(stackAfter.Value, 1 << 20, long.MaxValue);
        array.Destroy();
        allocator.Free(block);
        allocator.Destroy();
    }

    [Fact]
    public void GivenAStackThatWasDestroyed_WhenAnotherIsMadeInItsPlace_ThenItIsAnotherOne()
    {
        InitializeOrSkip();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Snapshot test"u8);
        var array = ArrayDynamic.Create<byte>(allocator);
        TakeSnapshot();
        array.Destroy();
        array = ArrayDynamic.Create<byte>(allocator);

        _ = Down(Key.C);

        var before = Assert.Single(ReadItems(1, "stack", "Snapshot test"));
        var after = Assert.Single(ReadItems(2, "stack", "Snapshot test"));
        Assert.NotEqual(before.Key, after.Key);
        array.Destroy();
        allocator.Destroy();
    }

    [Fact]
    public void WhenTheGameHasThousandsOfBlocks_ThenTheyAreAllInTheFileAndNoneIsCut()
    {
        const int Count = 5000;
        InitializeOrSkip();
        var pool = Memory.CreatePool(
            Memory.Allocator,
            "Snapshot pool"u8,
            64,
            Count);
        var blocks = new MemoryBlock[Count];
        for (var i = 0; i < Count; i++)
        {
            blocks[i] = pool.Allocate();
        }

        TakeSnapshot();

        var items = FindLines(ReadSnapshot(1), "block");
        Assert.Equal(Count, ReadItems(1, "block", "Snapshot pool").Count);
        Assert.All(items, static line => Assert.Equal(ItemPlace + 1, line.Length));
        foreach (var block in blocks)
        {
            pool.Free(block);
        }

        pool.Destroy();
    }

    [Fact]
    public void WhenTwoSnapshotsFollowEachOther_ThenTheSecondHasTheSameMemory()
    {
        InitializeOrSkip();
        ShowMemoryHistory();
        _ = Down(Key.C);

        _ = Down(Key.C);

        var first = ReadSnapshot(1).Skip(3).Select(static line => string.Join('\t', line)).Order();
        var second = ReadSnapshot(2).Skip(3).Select(static line => string.Join('\t', line)).Order();
        Assert.Equal(first, second);
    }

    [Fact]
    public void GivenAFolderThatCannotBeMade_WhenASnapshotIsTaken_ThenItSaysSoAndTheNumberIsUsedLater()
    {
        InitializeOrSkip();
        _ = Directory.CreateDirectory(PlayerDataFolder.FolderPath);
        System.IO.File.WriteAllText(SnapshotsFolder, string.Empty);
        ShowMemoryHistory();

        _ = Down(Key.C);
        RunFrame();
        var failed = ReadText();
        var isErrorShown = HasColor(UiColors.Error);
        System.IO.File.Delete(SnapshotsFolder);
        _ = Down(Key.C);
        RunFrame();

        Assert.Contains("Thesnapshotcouldn'tbesaved.Thelogsayswhy.", failed, StringComparison.Ordinal);
        Assert.True(isErrorShown);
        Assert.Contains("Snapshot1saved.", ReadText(), StringComparison.Ordinal);
        Assert.False(HasColor(UiColors.Error));
        _ = Assert.Single(LogMessages.Messages);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenASavedSnapshot_WhenTheViewIsDrawn_ThenOneSeeThroughSurfaceIsInEachPlace(int row)
    {
        InitializeOrSkip();
        ShowProfileRow(row);

        _ = Down(Key.C);
        RunFrame();

        var surfaces = FindSurfaces();
        var size = Ui.GetSafeArea(GameArea).Size;
        Assert.Equal(size.X * size.Y, surfaces.Sum(static surface => GetArea(surface)), 1f);
        Assert.DoesNotContain(surfaces, surface => surfaces.Any(other => AreOverlapping(surface, other)));
    }

    [Fact]
    public void GivenASavedSnapshot_WhenABudgetIsClicked_ThenItIsTheOneUnderTheMouse()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        var topBefore = DevUi.State.MemoryBudgets.Table.Position.Y;
        _ = Down(Key.C);
        RunFrame();
        ref readonly var view = ref DevUi.State.MemoryBudgets;
        var table = view.Table;
        var noticeHeight = view.NoticeHeight;

        _ = Click(table.Position + new Vector2(20, UiSizes.RowHeight * 2.5f));
        RunFrame();

        Assert.True(noticeHeight > 0);
        Assert.Equal(topBefore + noticeHeight, table.Position.Y);
        Assert.Equal("Jobs", ReadSelectedBudget());
    }

    [Fact]
    public void GivenASavedSnapshot_WhenTheMouseMovesToAnotherRowAndBack_ThenItsOwnHintIsShown()
    {
        InitializeOrSkip();
        ShowSnapshotRow();
        var position = Assert.Single(FindQuads(UiColors.Accent)).BottomRight - Vector2.One;
        _ = Click(position);
        _ = SendMouse(InputEventType.MouseMove, MouseButton.Left, position);
        RunFrame();
        var onTheRow = ReadText();

        _ = SendMouse(InputEventType.MouseMove, MouseButton.Left, position - new Vector2(0, UiSizes.RowHeight));
        _ = SendMouse(InputEventType.MouseMove, MouseButton.Left, position);
        RunFrame();

        Assert.Contains("Snapshot1saved.", onTheRow, StringComparison.Ordinal);
        Assert.Contains("Savesallthatisinmemorynowtoafile.", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenATrap_WhenTakingASnapshotMakesItsFrameSlow_ThenOnlyALaterSlowFrameIsCaught()
    {
        InitializeOrSkip();
        SetTrap(BelowAcceptable);
        ShowMemoryHistory();
        RunFrameWithTrap(Quick);

        _ = Down(Key.C);
        DevUi.Update(ref _clock);
        RunFrameWithTrap(Slow);
        var isCaught = _clock.IsPaused;
        var text = ReadText();
        RunFrameWithTrap(Slow);

        Assert.False(isCaught);
        Assert.Contains("Snapshot1saved.", text, StringComparison.Ordinal);
        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void GivenTwoSnapshots_WhenAnAllocatorIsMadeInThePlaceOfAnother_ThenItIsAnotherOne()
    {
        InitializeOrSkip();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Snapshot test"u8);
        TakeSnapshot();
        allocator.Destroy();
        allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Snapshot test"u8);

        _ = Down(Key.C);

        var before = Assert.Single(FindLines(ReadSnapshot(1), "allocator"), static line => line[^1] == "Snapshot test");
        var after = Assert.Single(FindLines(ReadSnapshot(2), "allocator"), static line => line[^1] == "Snapshot test");
        Assert.Equal(before[1], after[1]);
        Assert.NotEqual(before[AllocatorGeneration], after[AllocatorGeneration]);
        allocator.Destroy();
    }

    [Theory]
    [InlineData(false, "Snapshot1saved.")]
    [InlineData(true, "Snapshot1saved.OpenitinDNAStudio.")]
    public void WhenASnapshotIsSaved_ThenOnlyAGameOfDnaStudioSaysWhereToOpenIt(bool isInStudio, string notice)
    {
        InitializeOrSkip();
        DevUi.IsStartedByStudio = isInStudio;
        ShowMemoryHistory();

        _ = Down(Key.C);
        RunFrame();

        Assert.Contains(notice, ReadText(), StringComparison.Ordinal);
        Assert.Equal(isInStudio, ReadText().Contains("DNAStudio", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenSavedSnapshots_WhenDnaStudioIsToldOfThem_ThenItIsToldOfEachOnceInTheirOrder()
    {
        InitializeOrSkip();
        ShowMemoryHistory();
        var untold = ReadUntoldSnapshot();
        _ = Down(Key.C);
        _ = Down(Key.C);

        var first = ReadUntoldSnapshot();
        var firstAgain = ReadUntoldSnapshot();
        DevUi.SetSnapshotTold();
        var second = ReadUntoldSnapshot();
        DevUi.SetSnapshotTold();

        Assert.Null(untold);
        string[] told = [PlayerDataFolder.GetPath(first!), PlayerDataFolder.GetPath(second!)];
        Assert.Equal(FindSnapshots(), told);
        Assert.Equal(first, firstAgain);
        Assert.Null(ReadUntoldSnapshot());
    }

    private static string? ReadUntoldSnapshot()
    {
        var path = StringBounded.Create(Memory.Allocator, File.MaximumPathLength);
        var text = DevUi.TryGetUntoldSnapshot(path) ? Utf8Strings.ToString(path) : null;
        path.Destroy();
        return text;
    }

    private static void ShowSnapshotRow()
    {
        ShowProfilePage();
        for (var press = 0; press < SnapshotRow; press++)
        {
            _ = Down(Key.DownArrow);
        }

        RunFrame();
    }

    private static void ShowProfileRow(int row)
    {
        ShowProfilePage();
        for (var press = 0; press < row; press++)
        {
            _ = Down(Key.DownArrow);
        }

        _ = Down(Key.Enter);
        RunFrame();
    }

    private static void TakeSnapshot()
    {
        ShowMemoryHistory();
        _ = Down(Key.C);
    }

    private static string[] FindSnapshots()
    {
        return Directory.Exists(SnapshotsFolder) ? [.. Directory.GetFiles(SnapshotsFolder, "*.txt").Order(StringComparer.Ordinal)] : [];
    }

    private static string[][] ReadSnapshot(int number)
    {
        var path = Assert.Single(FindSnapshots(), path => path.EndsWith($"_{number}.txt", StringComparison.Ordinal));
        return [.. System.IO.File.ReadAllLines(path).Select(static line => line.Split('\t'))];
    }

    private static string[][] FindLines(string[][] lines, string kind)
    {
        return [.. lines.Where(line => line[0] == kind)];
    }

    private static Dictionary<string, long> ReadItems(
        int number,
        string kind,
        string allocatorName)
    {
        var lines = ReadSnapshot(number);
        var allocator = Assert.Single(FindLines(lines, "allocator"), line => line[^1] == allocatorName);
        return FindLines(lines, kind)
            .Where(line => line[ItemAllocator] == allocator[1])
            .ToDictionary(static line => line[1], static line => long.Parse(line[ItemBytes], CultureInfo.InvariantCulture));
    }
}
