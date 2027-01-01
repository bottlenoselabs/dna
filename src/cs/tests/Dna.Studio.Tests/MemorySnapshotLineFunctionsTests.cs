// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class MemorySnapshotLineFunctionsTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("memory lines-");
    private MemorySnapshotList _list;

    public MemorySnapshotLineFunctionsTests()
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
    public void GivenATickedSnapshot_WhenAnAllocatorIsOpened_ThenItsLinesAreTheBiggestFirst()
    {
        Tell(1, "block\t1\t1\t10\tA.cs:1", "block\t2\t1\t10\tA.cs:1", "block\t3\t1\t50\tA.cs:2", "stack\t4096-1\t1\t30\tB.cs:1", "block\t4\t2\t99\tC.cs:1");
        Tick(1);

        Open("Map");

        Assert.Equal(MemorySnapshotBlocksState.Read, _list.Lines.State);
        Assert.Equal(["A.cs:2 0 50 1", "B.cs:1 0 30 1", "A.cs:1 0 20 2"], GetLines());
    }

    [Fact]
    public void GivenTwoTickedSnapshots_WhenAnAllocatorIsOpened_ThenTheBiggestGrowthIsFirstAndThenTheBiggest()
    {
        Tell(1, "block\t1\t1\t10\tSame.cs:1", "block\t2\t1\t20\tBigger.cs:1", "block\t3\t1\t50\tFreed.cs:1", "block\t4\t1\t5\tGrown.cs:1");
        Tell(2, "block\t1\t1\t10\tSame.cs:1", "block\t2\t1\t20\tBigger.cs:1", "block\t4\t1\t9\tGrown.cs:1", "block\t5\t1\t30\tNew.cs:1");
        Tick(2);
        Tick(1);

        Open("Map");

        Assert.Equal(["New.cs:1 0 30 1", "Grown.cs:1 5 9 1", "Bigger.cs:1 20 20 1", "Same.cs:1 10 10 1", "Freed.cs:1 50 0 0"], GetLines());
    }

    [Theory]
    [InlineData("+1", "A.cs:1 0 10 1")]
    [InlineData("+1 +2", "A.cs:1 10 20 1")]
    [InlineData("+3 +2", "A.cs:1 20 40 1")]
    [InlineData("+1 +2 +3", "A.cs:1 20 40 1")]
    [InlineData("+1 +2 -1", "A.cs:1 0 20 1")]
    public void GivenAnOpenAllocator_WhenSnapshotsAreTicked_ThenItsLinesAreOfThose(string ticks, string line)
    {
        Tell(1, "block\t1\t1\t10\tA.cs:1");
        Tell(2, "block\t1\t1\t20\tA.cs:1");
        Tell(3, "block\t1\t1\t40\tA.cs:1");
        Open("Map");

        foreach (var tick in ticks.Split(' '))
        {
            MemorySnapshotListFunctions.Tick(
                ref _list,
                tick[1] - '0',
                tick[0] == '+');
        }

        Assert.Equal([line], GetLines());
    }

    [Fact]
    public void GivenAnOpenAllocator_WhenTheLastSnapshotIsUnticked_ThenNoLinesAreKept()
    {
        Tell(1, "block\t1\t1\t10\tA.cs:1");
        Tick(1);
        Open("Map");

        MemorySnapshotListFunctions.Tick(
            ref _list,
            1,
            false);

        Assert.Empty(GetLines());
        Assert.Equal(MemorySnapshotBlocksState.None, _list.Lines.State);
    }

    [Fact]
    public void GivenAnOpenAllocator_WhenATickedSnapshotMakesRoomForAnother_ThenItsLinesAreOfTheOther()
    {
        for (var number = 1; number <= MemorySnapshotList.MaximumCount; number++)
        {
            Tell(number, $"block\t1\t1\t{number}\tA.cs:1");
        }

        Tick(1);
        Tick(2);
        Open("Map");

        Tell(MemorySnapshotList.MaximumCount + 1, "block\t1\t1\t10\tA.cs:1");

        Assert.Equal(["A.cs:1 0 2 1"], GetLines());
    }

    [Fact]
    public void GivenAnOpenAllocator_WhenItIsClosed_ThenNoLinesAreKept()
    {
        Tell(1, "block\t1\t1\t10\tA.cs:1");
        Tick(1);
        Open("Map");

        MemorySnapshotListFunctions.SetOpen(
            ref _list,
            new StringInline("Map"u8),
            false);

        Assert.True(_list.Lines.Allocator.IsEmpty);
        Assert.Empty(GetLines());
    }

    [Fact]
    public void GivenTwoAllocatorsWithOneName_WhenItIsOpened_ThenTheLinesOfBothAreThere()
    {
        Tell(1, "allocator\t3\t1\t0\t1\t10\t1\tMap", "allocator\t4\t1\t1\t1\t10\t1\tMap", "block\t1\t1\t10\tA.cs:1", "block\t2\t3\t10\tB.cs:1", "block\t3\t4\t10\tHeap.cs:1");
        Tick(1);

        Open("Map");

        Assert.Equal(["A.cs:1 0 10 1", "B.cs:1 0 10 1"], GetLines());
    }

    [Theory]
    [InlineData(MemorySnapshotLines.MaximumCount - 1, 0, 0)]
    [InlineData(MemorySnapshotLines.MaximumCount, 1, 1)]
    [InlineData(MemorySnapshotLines.MaximumCount + 9, 1, 10)]
    public void GivenThousandsOfLines_WhenAnAllocatorIsOpened_ThenTheRestAreOtherLines(
        int lineCount,
        int otherLineCount,
        int otherAllocationCount)
    {
        Tell(1, [.. Enumerable.Range(1, lineCount).Select(static i => $"block\t{i}\t1\t1\tA.cs:{i}")]);
        Tick(1);

        Open("Map");

        var others = Array.FindAll(GetLines(), static line => line.StartsWith("Other lines ", StringComparison.Ordinal));
        Assert.Equal(otherLineCount, others.Length);
        Assert.All(others, line => Assert.Equal($"Other lines 0 {otherAllocationCount} {otherAllocationCount}", line));
        Assert.Equal(Math.Min(lineCount, MemorySnapshotLines.MaximumCount), _list.Lines.Items.Count);
    }

    [Theory]
    [InlineData(128, 0)]
    [InlineData(129, 1)]
    [InlineData(400, 272)]
    public void GivenALongPath_WhenAnAllocatorIsOpened_ThenItsEndIsKept(int length, int left)
    {
        var site = $"{new string('a', length - 8)}bcd.cs:7";
        Tell(1, $"block\t1\t1\t10\t{site}");
        Tick(1);

        Open("Map");

        Assert.Equal([$"{site[left..]} 0 10 1"], GetLines());
    }

    [Fact]
    public void GivenALongPathCutInACharacter_WhenAnAllocatorIsOpened_ThenOnlyWholeCharactersAreKept()
    {
        Tell(1, $"block\t1\t1\t10\t{string.Concat(Enumerable.Repeat("é", 70))}.cs:7");
        Tick(1);

        Open("Map");

        Assert.Equal([$"{string.Concat(Enumerable.Repeat("é", 61))}.cs:7 0 10 1"], GetLines());
    }

    [Fact]
    public void GivenSizesThatOverflow_WhenAnAllocatorIsOpened_ThenTheyStopAtTheBiggest()
    {
        string[] memory = [$"block\t1\t1\t{long.MaxValue}\tA.cs:1", $"block\t2\t1\t{long.MaxValue}\tA.cs:1"];
        Tell(1, memory);
        Tell(2, memory);
        Tick(1);
        Tick(2);

        Open("Map");

        Assert.Equal([$"A.cs:1 {long.MaxValue} {long.MaxValue} 2"], GetLines());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenAFileThatIsGone_WhenAnAllocatorIsOpened_ThenThereAreNoLines(int missing)
    {
        Tell(1, "block\t1\t1\t10\tA.cs:1");
        Tell(2, "block\t1\t1\t10\tA.cs:1");
        Tick(1);
        Tick(2);
        System.IO.File.Delete(GetPath(missing));

        Open("Map");

        Assert.Equal(MemorySnapshotBlocksState.Unreadable, _list.Lines.State);
        Assert.Empty(GetLines());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenTooManyBlocks_WhenAnAllocatorIsOpened_ThenThereAreNoLines(int big)
    {
        string[] memory = [$"allocator\t3\t1\t0\t1\t10\t{MemorySnapshotComparisonFunctions.MaximumBlockCount}\tBig", "block\t1\t1\t10\tA.cs:1"];
        Tell(1, big == 1 ? memory : memory[1..]);
        Tell(2, big == 2 ? memory : memory[1..]);
        Tick(1);
        Tick(2);

        Open("Map");

        Assert.Equal(MemorySnapshotBlocksState.TooMany, _list.Lines.State);
        Assert.Empty(GetLines());
    }

    private string GetPath(int number)
    {
        return Path.Combine(_folder.FullName, $"{number}.txt");
    }

    private void Tell(int number, params string[] memory)
    {
        const string Allocators = "allocator\t1\t1\t0\t1\t100\t4\tMap\nallocator\t2\t1\t0\t1\t99\t1\tImages";
        System.IO.File.WriteAllText(GetPath(number), $"dna memory snapshot\t1\nnumber\t{number}\nseconds\t1.000\n{Allocators}\n{string.Join('\n', memory)}\nend\n");
        Assert.True(MemorySnapshotListFunctions.TryReadLine(ref _list, Encoding.UTF8.GetBytes($"snapshot {GetPath(number)}").AsSpan()));
        Assert.True(_list.Problem.IsEmpty);
    }

    private void Tick(int number)
    {
        MemorySnapshotListFunctions.Tick(
            ref _list,
            number,
            true);
    }

    private void Open(string allocator)
    {
        MemorySnapshotListFunctions.SetOpen(
            ref _list,
            new StringInline(Encoding.UTF8.GetBytes(allocator)),
            true);
    }

    private string[] GetLines()
    {
        var lines = new List<string>();
        foreach (var index in _list.Lines.Order)
        {
            ref readonly var line = ref _list.Lines.Items[index];
            lines.Add($"{Encoding.UTF8.GetString(line.Site.Text.AsUtf8())} {line.Before} {line.After} {line.AllocationCount}");
        }

        return [.. lines];
    }
}
