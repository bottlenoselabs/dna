// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;
using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class MemorySnapshotListFunctionsTests : IDisposable
{
    private const string Memory1 = "budget\t1\t3000\t9000\t5000\t0\tGeneral\nbudget\t2\t500\t9000\t500\t0\tEntities\nbudget\t4\t7000\t9000\t7000\t1\tGPU\n"
        + "allocator\t1\t1\t0\t1\t2900\t10\tGeneral\nallocator\t2\t1\t1\t1\t800\t3\tGeneral heap\nallocator\t3\t1\t0\t1\t100\t1\tImages\nallocator\t4\t2\t0\t1\t500\t7\tMap\nallocator\t5\t2\t0\t1\t0\t0\tKept frames\n";

    private const string Blocks = "block\t1\t1\t2900\tA.cs:1\nstack\t5-1\t3\t100\tB.cs:2\n";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("memory snapshots-");
    private MemorySnapshotList _list;

    public MemorySnapshotListFunctionsTests()
    {
        TestMemory.InitializeShared();
        _list = MemorySnapshotList.Create();
    }

    public void Dispose()
    {
        _list.Destroy();
        _folder.Delete(true);
    }

    [Fact]
    public void GivenASnapshot_WhenTheGameTellsOfIt_ThenItIsListedWithWhatIsInUse()
    {
        Tell(1, Memory1);

        ref readonly var snapshot = ref _list.Snapshots[0];
        Assert.Equal(1, _list.Snapshots.Count);
        Assert.Equal(1, snapshot.Number);
        Assert.Equal(12.5f, snapshot.Seconds);
        Assert.Equal(10_500, snapshot.Used);
        Assert.Equal(18, snapshot.AllocationCount);
        Assert.True(_list.Problem.IsEmpty);
    }

    [Fact]
    public void WhenASnapshotIsRead_ThenItsRowsAreTheBiggestFirstAndAddUpWithoutCountingAHeapTwice()
    {
        Tell(1, Memory1);

        Assert.Equal(["GPU 7000 0 True", "General 2900 10 False", "Map 500 7 False", "Images 100 1 False"], GetRows());
    }

    [Fact]
    public void GivenTwoAllocatorsWithOneName_WhenTheSnapshotIsRead_ThenTheyAreOneRow()
    {
        Tell(1, "allocator\t1\t1\t0\t1\t100\t2\tMap\nallocator\t2\t1\t0\t1\t50\t3\tMap\n");

        Assert.Equal(["Map 150 5 False"], GetRows());
    }

    [Fact]
    public void GivenAnAllocatorNamedAfterAMeasuredBudget_WhenTheSnapshotIsRead_ThenTheyAreTwoRows()
    {
        Tell(1, "budget\t4\t100\t900\t100\t1\tGPU\nallocator\t1\t1\t0\t1\t50\t3\tGPU\n");

        Assert.Equal(["GPU 100 0 True", "GPU 50 3 False"], GetRows());
    }

    [Fact]
    public void GivenMoreAllocatorsThanRows_WhenTheSnapshotIsRead_ThenTheRestAreTogetherAndNoneIsLeftOut()
    {
        var allocators = string.Concat(Enumerable.Range(1, 300).Select(static i => $"allocator\t{i}\t1\t0\t1\t{i}\t1\tAllocator {i}\n"));

        Tell(1, allocators);

        var rows = GetRows();
        Assert.Equal(MemorySnapshotRows.Count, rows.Length);
        Assert.Equal("Other allocators 28203 237 False", rows[0]);
        Assert.Equal("Allocator 300 300 1 False", rows[1]);
        Assert.Equal("Allocator 238 238 1 False", rows[^1]);
        Assert.Equal(45_150, _list.Snapshots[0].Used);
        Assert.Equal(300, _list.Snapshots[0].AllocationCount);
    }

    [Fact]
    public void GivenANameTooLongForARow_WhenTheSnapshotIsRead_ThenItsEndIsLeftOut()
    {
        Tell(1, $"allocator\t1\t1\t0\t1\t100\t2\t{new string('a', 40)}\n");

        Assert.Equal([$"{new string('a', StringInline.MaximumLength)} 100 2 False"], GetRows());
    }

    [Theory]
    [InlineData("dna memory snapshot\t2\nnumber\t1\nseconds\t1.000\nend\n", "another version")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nblock\t1\t1\t10\tthe end\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nallocator\t1\t1\t0\t1\tx\t1\tMap\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\tx\nseconds\t1.000\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nallocator\t9\t1\t0\t1\t100\t100\tImages\nallocator\t1\t1\t0\t1\t-5\t1\tMap\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nallocator\t9\t1\t0\t1\t100\t100\tImages\nallocator\t1\t1\t0\t1\t5\t-1\tMap\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nallocator\t9\t1\t0\t1\t100\t100\tImages\nbudget\t4\t-5\t9\t9\t1\tGPU\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nbudget\t4\t9223372036854775807\t9\t9\t1\tGPU\nallocator\t1\t1\t0\t1\t1\t1\tMap\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nallocator\t1\t1\t0\t1\t9223372036854775807\t1\tMap\nallocator\t1\t1\t0\t1\t1\t1\tMap\nallocator\t1\t1\t0\t1\t9223372036854775807\t1\tX\nallocator\t1\t1\t0\t1\t1\t1\tY\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nallocator\t1\t1\t0\t1\t1\t9223372036854775807\tMap\nallocator\t1\t1\t0\t1\t1\t1\tMap\nallocator\t1\t1\t0\t1\t1\t9223372036854775807\tX\nend\n", "isn't whole")]
    [InlineData("dna memory snapshot\t1\nnumber\t1\nseconds\t1.000\nnews\t1\nend\n", "isn't whole")]
    [InlineData("a file\nend\n", "isn't whole")]
    [InlineData("", "isn't whole")]
    public void GivenAFileThatCannotBeUsed_WhenTheGameTellsOfIt_ThenItIsAProblemAndNotListed(string text, string problem)
    {
        Tell(1, Memory1);

        TellFile("bad.txt", text);

        Assert.Equal(1, _list.Snapshots.Count);
        Assert.Contains(problem, Utf8Strings.ToString(_list.Problem), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAMissingFile_WhenTheGameTellsOfIt_ThenItIsAProblem()
    {
        Assert.True(TryRead($"snapshot {Path.Combine(_folder.FullName, "missing.txt")}"));

        Assert.True(_list.Snapshots.IsEmpty);
        Assert.False(_list.Problem.IsEmpty);
    }

    [Fact]
    public void GivenTheLongestLine_WhenItsFileIsMissing_ThenTheProblemHasRoomForIt()
    {
        Assert.True(TryRead($"snapshot {new string('a', 1000)}"));

        Assert.Contains("aaa", Utf8Strings.ToString(_list.Problem), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAProblem_WhenTheNextRunStarts_ThenTheProblemIsGone()
    {
        TellFile("bad.txt", string.Empty);

        MemorySnapshotListFunctions.StartRun(ref _list);

        Assert.True(_list.Problem.IsEmpty);
    }

    [Fact]
    public void GivenAProblem_WhenTheNextSnapshotIsListed_ThenTheProblemIsGone()
    {
        TellFile("bad.txt", string.Empty);

        Tell(2, Memory1);

        Assert.True(_list.Problem.IsEmpty);
        Assert.Equal(1, _list.Snapshots.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("snapshot")]
    [InlineData("snapshots of the game")]
    [InlineData("a snapshot /a.txt")]
    public void WhenALineIsNotOfASnapshot_ThenItIsLeftForTheLog(string line)
    {
        Assert.False(TryRead(line));

        Assert.True(_list.Problem.IsEmpty);
    }

    [Fact]
    public void GivenThousandsOfBlocks_WhenTheSnapshotIsRead_ThenItIsListed()
    {
        var blocks = string.Concat(Enumerable.Range(1, 5000).Select(static number => $"block\t{number}\t1\t16\tA.cs:1\n"));

        TellFile("many.txt", GetText(1, Memory1 + blocks));

        Assert.Equal(10_500, _list.Snapshots[0].Used);
    }

    [Fact]
    public void GivenAListThatIsFull_WhenAnotherSnapshotIsTold_ThenTheFirstMakesRoomForIt()
    {
        for (var number = 1; number <= MemorySnapshotList.MaximumCount; number++)
        {
            Tell(number, Memory1);
        }

        Tell(MemorySnapshotList.MaximumCount + 1, Memory1);

        Assert.Equal(MemorySnapshotList.MaximumCount, _list.Snapshots.Count);
        Assert.Equal(2, _list.Snapshots[0].Number);
        Assert.Equal(MemorySnapshotList.MaximumCount + 1, _list.Snapshots[MemorySnapshotList.MaximumCount - 1].Number);
    }

    [Fact]
    public void GivenSnapshotsOfAnEarlierRun_WhenTheNextRunStarts_ThenTheyStayUntilItsFirstSnapshot()
    {
        Tell(1, Memory1);
        Tell(2, Memory1);
        MemorySnapshotListFunctions.Tick(ref _list, 1, true);
        MemorySnapshotListFunctions.Tick(ref _list, 2, true);

        MemorySnapshotListFunctions.StartRun(ref _list);
        var countAtStart = _list.Snapshots.Count;
        Tell(1, Memory1);
        Tell(2, Memory1);

        Assert.Equal(2, countAtStart);
        Assert.Equal([1, 2], GetNumbers());
        Assert.Equal((0, 0), (_list.TickedFirst, _list.TickedLast));
    }

    [Fact]
    public void GivenSnapshotsOfAnEarlierRun_WhenTheNextRunsFirstCannotBeRead_ThenTheyAreNotMixed()
    {
        Tell(1, Memory1);
        MemorySnapshotListFunctions.StartRun(ref _list);

        TellFile("bad.txt", string.Empty);
        Tell(2, Memory1);

        Assert.Equal([2], GetNumbers());
    }

    [Theory]
    [InlineData("+1", 1, 0)]
    [InlineData("+1 -1", 0, 0)]
    [InlineData("+1 +2", 1, 2)]
    [InlineData("+1 +2 -1", 2, 0)]
    [InlineData("+1 +2 -2", 1, 0)]
    [InlineData("+1 +2 -3", 1, 2)]
    [InlineData("+1 +2 +3", 2, 3)]
    [InlineData("+3 +1 +2", 1, 2)]
    [InlineData("+1 +2 -1 +3", 2, 3)]
    public void WhenSnapshotsAreTicked_ThenTheLastTwoStayTicked(
        string ticks,
        int first,
        int last)
    {
        Tell(1, Memory1);
        Tell(2, Memory1);
        Tell(3, Memory1);

        foreach (var tick in ticks.Split(' '))
        {
            MemorySnapshotListFunctions.Tick(ref _list, tick[1] - '0', tick[0] == '+');
        }

        Assert.Equal((first, last), (_list.TickedFirst, _list.TickedLast));
    }

    [Fact]
    public void GivenTwoTickedSnapshots_WhenTheFirstMakesRoomForAnother_ThenOnlyTheOtherIsTicked()
    {
        for (var number = 1; number <= MemorySnapshotList.MaximumCount; number++)
        {
            Tell(number, Memory1);
        }

        MemorySnapshotListFunctions.Tick(ref _list, 1, true);
        MemorySnapshotListFunctions.Tick(ref _list, 2, true);

        Tell(MemorySnapshotList.MaximumCount + 1, Memory1);

        Assert.Equal((2, 0), (_list.TickedFirst, _list.TickedLast));
    }

    [Fact]
    public void WhenASnapshotIsLookedFor_ThenItIsFoundByItsNumber()
    {
        Tell(4, Memory1);
        Tell(5, Memory1);

        Assert.Equal(1, MemorySnapshotListFunctions.Find(_list, 5));
        Assert.Equal(-1, MemorySnapshotListFunctions.Find(_list, 0));
    }

    [Theory]
    [InlineData(0, "First snapshot")]
    [InlineData(1, "1.0 KB more than Snapshot 1")]
    [InlineData(2, "24 B less than Snapshot 2")]
    [InlineData(3, "Same as Snapshot 3")]
    public void GivenTheSnapshotBefore_WhenTheDifferenceIsSaid_ThenItIsInWords(int index, string difference)
    {
        ReadOnlySpan<int> used = [1000, 2024, 2000, 2000];
        for (var i = 0; i < used.Length; i++)
        {
            Tell(i + 1, $"allocator\t1\t1\t0\t1\t{used[i]}\t1\tMap\n");
        }

        MemorySnapshotListFunctions.WriteDifference(_list, index);

        Assert.Equal(difference, Utf8Strings.ToString(_list.Label));
    }

    [Fact]
    public void GivenTheFirstListedSnapshotIsALaterOne_WhenTheDifferenceIsSaid_ThenItIsNotCalledTheFirst()
    {
        Tell(2, Memory1);

        MemorySnapshotListFunctions.WriteDifference(_list, 0);

        Assert.Equal("The one before isn't listed", Utf8Strings.ToString(_list.Label));
    }

    [Theory]
    [InlineData(0, "No change")]
    [InlineData(2048, "+2.0 KB")]
    [InlineData(-5, "-5 B")]
    public void WhenAChangeIsWritten_ThenItHasItsSign(long bytes, string text)
    {
        MemorySnapshotListFunctions.AppendChange(_list.Label, bytes);

        Assert.Equal(text, Utf8Strings.ToString(_list.Label));
    }

    [Theory]
    [InlineData(0, "0")]
    [InlineData(9999, "9999")]
    [InlineData(10_000, "10.0 K")]
    [InlineData(16_200_000, "16.2 M")]
    public void WhenACountIsWritten_ThenABigOneIsShort(long count, string text)
    {
        MemorySnapshotListFunctions.AppendCount(_list.Label, count);

        Assert.Equal(text, Utf8Strings.ToString(_list.Label));
    }

    [Theory]
    [InlineData(0.4f, "0 s")]
    [InlineData(12.5f, "12 s")]
    [InlineData(59.9f, "59 s")]
    [InlineData(62, "1 m 02 s")]
    [InlineData(3725, "62 m 05 s")]
    public void WhenATimeIsWritten_ThenItIsInMinutesAndSeconds(float seconds, string text)
    {
        MemorySnapshotListFunctions.AppendTime(_list.Label, seconds);

        Assert.Equal(text, Utf8Strings.ToString(_list.Label));
    }

    [Fact]
    public void GivenAGameThatRuns_WhenItSavesASnapshot_ThenTheConnectionListsIt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var path = WriteFile("told.txt", GetText(1, Memory1));
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create(Encoding.UTF8.GetBytes($"sh\n-c\nprintf '\\nsnapshot {path}\\n'"), options).Value;
        var connection = GameConnection.Create();
        var view = default(GameView);
        var hotReload = default(HotReload);
        var metrics = default(GameMetrics);
        var entities = default(GameEntities);

        var isTold = SpinWait.SpinUntil(
            () =>
            {
                GameConnectionFunctions.Update(
                    ref connection,
                    ref program,
                    ref view,
                    ref hotReload,
                    ref metrics,
                    ref _list,
                    ref entities,
                    default,
                    DateTime.Now);
                return !_list.Snapshots.IsEmpty;
            },
            TimeSpan.FromSeconds(30));

        program.Stop();
        program.Destroy();
        connection.Destroy();
        Assert.True(isTold);
    }

    private static string GetText(int number, string memory)
    {
        return $"dna memory snapshot\t1\nnumber\t{number}\nseconds\t12.500\n{memory}{Blocks}end\n";
    }

    private void Tell(int number, string memory)
    {
        TellFile($"{number}.txt", GetText(number, memory));
    }

    private void TellFile(string name, string text)
    {
        Assert.True(TryRead($"snapshot {WriteFile(name, text)}"));
    }

    private string WriteFile(string name, string text)
    {
        var path = Path.Combine(_folder.FullName, name);
        System.IO.File.WriteAllText(path, text);
        return path;
    }

    private bool TryRead(string line)
    {
        return MemorySnapshotListFunctions.TryReadLine(ref _list, Encoding.UTF8.GetBytes(line).AsSpan());
    }

    private long[] GetNumbers()
    {
        var numbers = new long[_list.Snapshots.Count];
        for (var i = 0; i < numbers.Length; i++)
        {
            numbers[i] = _list.Snapshots[i].Number;
        }

        return numbers;
    }

    private string[] GetRows()
    {
        var rows = new List<string>();
        foreach (ref readonly var row in _list.Snapshots[0].Rows.AsSpan())
        {
            rows.Add($"{Encoding.UTF8.GetString(row.Name.AsUtf8())} {row.Used} {row.AllocationCount} {row.IsMeasured}");
        }

        return [.. rows];
    }
}
