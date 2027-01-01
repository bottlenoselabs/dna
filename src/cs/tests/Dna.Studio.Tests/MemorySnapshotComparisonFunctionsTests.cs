// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class MemorySnapshotComparisonFunctionsTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("memory comparison-");
    private MemorySnapshotList _list;

    public MemorySnapshotComparisonFunctionsTests()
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
    public void GivenBlocksThatStayAreFreedAndAreNew_WhenTwoSnapshotsAreCompared_ThenEachPartIsKnown()
    {
        Tell(1, Allocator(1, 100, "Map"), Block(1, 60), Block(2, 40));
        Tell(2, Allocator(1, 85, "Map"), Block(1, 60), Block(3, 25));

        Compare(1, 2);

        AssertParts(60, 40, 25);
    }

    [Theory]
    [InlineData(100, 250, 100, 0, 150)]
    [InlineData(250, 100, 100, 150, 0)]
    public void GivenABlockThatGrowsOrShrinks_WhenTwoSnapshotsAreCompared_ThenOnlyTheDifferenceIsNewOrFreed(
        int before,
        int after,
        int kept,
        int freed,
        int added)
    {
        Tell(1, Allocator(1, before, "Map"), Block(1, before));
        Tell(2, Allocator(1, after, "Map"), Block(1, after));

        Compare(1, 2);

        AssertParts(kept, freed, added);
    }

    [Fact]
    public void GivenAStackInThePlaceOfAnother_WhenTwoSnapshotsAreCompared_ThenItIsNew()
    {
        Tell(1, Allocator(1, 30, "Map"), "stack\t4096-1\t1\t10\tA.cs:1", "stack\t8192-5\t1\t20\tA.cs:1");
        Tell(2, Allocator(1, 30, "Map"), "stack\t4096-2\t1\t10\tA.cs:1", "stack\t8192-5\t1\t20\tA.cs:1");

        Compare(1, 2);

        AssertParts(20, 10, 10);
    }

    [Fact]
    public void GivenAStackAndABlockWithOneNumber_WhenTwoSnapshotsAreCompared_ThenTheyAreNotTheSame()
    {
        Tell(1, Allocator(1, 10, "Map"), "stack\t7-0\t1\t10\tA.cs:1");
        Tell(2, Allocator(1, 10, "Map"), Block(7, 10));

        Compare(1, 2);

        AssertParts(0, 10, 10);
    }

    [Fact]
    public void GivenABlockInAHeap_WhenTwoSnapshotsAreCompared_ThenItIsNotCountedAgain()
    {
        string[] shared = ["allocator\t2\t1\t1\t1\t30\t1\tHeap", Block(1, 60), "block\t2\t2\t30\tA.cs:1"];
        Tell(1, [Allocator(1, 100, "General"), .. shared, Block(3, 40)]);
        Tell(2, [Allocator(1, 200, "General"), .. shared, Block(4, 140)]);

        Compare(1, 2);

        AssertParts(60, 40, 140);
    }

    [Fact]
    public void GivenABlockThatIsInAFileTwice_WhenTwoSnapshotsAreCompared_ThenThePartsStillAddUp()
    {
        Tell(1, Allocator(1, 100, "Map"), Block(1, 60), Block(1, 60), Block(2, 40));
        Tell(2, Allocator(1, 100, "Map"), Block(1, 60), Block(1, 60), Block(3, 40));

        Compare(1, 2);

        AssertParts(60, 40, 40);
    }

    [Fact]
    public void GivenGpuMemory_WhenTwoSnapshotsAreCompared_ThenItIsInTheTableButNotInTheParts()
    {
        Tell(1, Gpu(1000), Allocator(1, 10, "Map"), Block(1, 10));
        Tell(2, Gpu(3000), Allocator(1, 10, "Map"), Block(1, 10));

        Compare(1, 2);

        AssertParts(10, 0, 0);
        Assert.Equal(["GPU 1000 3000", "Map 10 10"], GetChanges());
        Assert.True(_list.Comparison.HasMeasured);
    }

    [Fact]
    public void WhenTwoSnapshotsAreCompared_ThenTheBiggestGrowthIsFirstAndAnAllocatorOfOnlyOneIsThere()
    {
        Tell(1, Allocator(1, 500, "General"), Allocator(2, 100, "Images"), Allocator(3, 70, "Old"), Allocator(4, 5, "Jobs"));
        Tell(2, Allocator(1, 400, "General"), Allocator(2, 150, "Images"), Allocator(4, 5, "Jobs"), Allocator(5, 300, "Map"));

        Compare(1, 2);

        Assert.Equal(["Map 0 300", "Images 100 150", "Jobs 5 5", "Old 70 0", "General 500 400"], GetChanges());
        Assert.False(_list.Comparison.HasMeasured);
    }

    [Fact]
    public void GivenTheLaterSnapshotIsTickedFirst_WhenTheyAreCompared_ThenTheEarlierOneIsStillBefore()
    {
        Tell(1, Allocator(1, 10, "Map"), Block(1, 10));
        Tell(2, Allocator(1, 30, "Map"), Block(1, 10), Block(2, 20));

        Compare(2, 1);

        AssertParts(10, 0, 20);
        Assert.Equal(["Map 10 30"], GetChanges());
    }

    [Fact]
    public void GivenThousandsOfBlocks_WhenTwoSnapshotsAreCompared_ThenNoneIsMissed()
    {
        const int Count = 5000;
        Tell(1, [$"allocator\t1\t1\t0\t1\t{Count * 16}\t{Count}\tMap", .. Enumerable.Range(1, Count).Select(static i => Block(i, 16))]);
        Tell(2, [$"allocator\t1\t1\t0\t1\t{Count * 16}\t{Count}\tMap", .. Enumerable.Range(1001, Count).Select(static i => Block(i, 16))]);

        Compare(1, 2);

        AssertParts(4000 * 16, 1000 * 16, 1000 * 16);
    }

    [Fact]
    public void GivenMoreBlocksThanTheirCount_WhenTwoSnapshotsAreCompared_ThenEachIsStillFound()
    {
        string[] blocks = [.. Enumerable.Range(1, 50).Select(static i => Block(i, 2))];
        Tell(1, [Allocator(1, 100, "Map"), .. blocks]);
        Tell(2, [Allocator(1, 100, "Map"), .. blocks]);

        Compare(1, 2);

        AssertParts(100, 0, 0);
    }

    [Fact]
    public void GivenMoreBlocksThanCanBeCompared_WhenTwoSnapshotsAreCompared_ThenOnlyTheTableIsThere()
    {
        const int Count = MemorySnapshotComparisonFunctions.MaximumBlockCount + 1;
        Tell(1, [Allocator(1, 10, "Map"), .. Enumerable.Range(1, Count).Select(static i => Block(i, 1))]);
        Tell(2, Allocator(1, 10, "Map"), Block(1, 10));

        Compare(1, 2);

        Assert.Equal(MemorySnapshotComparisonState.TooMany, _list.Comparison.State);
        Assert.Equal(["Map 10 10"], GetChanges());
    }

    [Theory]
    [InlineData(10, 30)]
    [InlineData(30, 10)]
    public void GivenBlocksOfMoreThanIsInUse_WhenTwoSnapshotsAreCompared_ThenThePartsStillAddUp(int before, int after)
    {
        string[] blocks = [$"block\t1\t1\t{long.MaxValue}\tA.cs:1", $"block\t2\t1\t{long.MaxValue}\tA.cs:1"];
        Tell(1, [Allocator(1, before, "Map"), .. blocks]);
        Tell(2, [Allocator(1, after, "Map"), .. blocks]);

        Compare(1, 2);

        AssertParts(
            10,
            before - 10,
            after - 10);
    }

    [Fact]
    public void GivenMoreAllocatorsThanRows_WhenTwoSnapshotsAreCompared_ThenItIsToldAndGpuMemoryIsNotInTheParts()
    {
        string[] allocators = [.. Enumerable.Range(1, MemorySnapshotRows.Count).Select(static i => Allocator(i, 10, $"Map {i}"))];
        Tell(1, [.. allocators, Gpu(5), Block(1, 10)]);
        Tell(2, [.. allocators, Gpu(7), Block(1, 10)]);

        Compare(1, 2);

        AssertParts(10, 630, 630);
        Assert.True(_list.Comparison.HasOtherAllocators);
        Assert.True(_list.Comparison.HasMeasured);
    }

    [Fact]
    public void GivenABlockThatGrowsWhileAnotherShrinks_WhenTwoSnapshotsAreCompared_ThenOnlyTheSmallerSizesAreInBoth()
    {
        Tell(1, Allocator(1, 40, "Map"), Block(1, 10), Block(2, 30));
        Tell(2, Allocator(1, 40, "Map"), Block(1, 30), Block(2, 10));

        Compare(1, 2);

        AssertParts(20, 20, 20);
    }

    [Theory]
    [InlineData(20, 0)]
    [InlineData(0, 20)]
    public void GivenGpuMemoryInOnlyOne_WhenTwoSnapshotsAreCompared_ThenItIsStillKnown(int before, int after)
    {
        Tell(1, Gpu(before), Allocator(1, 10, "Map"), Block(1, 10));
        Tell(2, Gpu(after), Allocator(1, 10, "Map"), Block(1, 10));

        Compare(1, 2);

        AssertParts(10, 0, 0);
        Assert.True(_list.Comparison.HasMeasured);
    }

    [Fact]
    public void GivenAnAllocatorNamedAsGpuMemory_WhenTwoSnapshotsAreCompared_ThenEachHasItsOwnRow()
    {
        Tell(1, Gpu(20), Allocator(1, 10, "GPU"), Block(1, 10));
        Tell(2, Gpu(20), Allocator(1, 10, "GPU"), Block(1, 10));

        Compare(1, 2);

        Assert.Equal(["GPU 20 20", "GPU 10 10"], GetChanges());
    }

    [Fact]
    public void GivenTwoComparedSnapshots_WhenOneIsComparedWithAnother_ThenNothingOfTheFirstComparisonIsLeft()
    {
        Tell(1, Gpu(1000), Allocator(1, 10, "Old"), Block(1, 10));
        Tell(2, Allocator(1, 20, "Map"), Block(2, 20));
        Tell(3, Allocator(1, 25, "Map"), Block(2, 25));
        Compare(1, 2);

        MemorySnapshotListFunctions.Tick(ref _list, 3, true);

        AssertParts(20, 0, 5);
        Assert.Equal(["Map 20 25"], GetChanges());
        Assert.False(_list.Comparison.HasMeasured);
        Assert.False(_list.Comparison.HasOtherAllocators);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenAFileThatIsGone_WhenTwoSnapshotsAreCompared_ThenOnlyTheTableIsThere(int missing)
    {
        Tell(1, Allocator(1, 10, "Map"), Block(1, 10));
        Tell(2, Allocator(1, 30, "Map"), Block(1, 30));
        System.IO.File.Delete(GetPath(missing));

        Compare(1, 2);

        Assert.Equal(MemorySnapshotComparisonState.Unreadable, _list.Comparison.State);
        Assert.Equal(["Map 10 30"], GetChanges());
    }

    [Theory]
    [InlineData("block\tx\t1\t10\tA.cs:1\nend\n")]
    [InlineData("block\t1\tx\t10\tA.cs:1\nend\n")]
    [InlineData("block\t1\t70000\t10\tA.cs:1\nend\n")]
    [InlineData("block\t1\t-1\t10\tA.cs:1\nend\n")]
    [InlineData("block\t1\t1\t-10\tA.cs:1\nend\n")]
    [InlineData("stack\t5\t1\t10\tA.cs:1\nend\n")]
    [InlineData("stack\tx-5\t1\t10\tA.cs:1\nend\n")]
    [InlineData("block\t1\t-4294967295\t10\tA.cs:1\nend\n")]
    [InlineData("stack\t5-x\t1\t10\tA.cs:1\nend\n")]
    [InlineData("allocator\t70000\t1\t0\t1\t10\t1\tMap\nend\n")]
    [InlineData("block\t1\t1\t10\tA.cs:1\n")]
    public void GivenAFileThatIsNoLongerWhole_WhenTwoSnapshotsAreCompared_ThenOnlyTheTableIsThere(string blocks)
    {
        Tell(1, Allocator(1, 10, "Map"), Block(1, 10));
        Tell(2, Allocator(1, 10, "Map"), Block(1, 10));
        System.IO.File.WriteAllText(GetPath(2), blocks);

        Compare(1, 2);

        Assert.Equal(MemorySnapshotComparisonState.Unreadable, _list.Comparison.State);
    }

    [Theory]
    [InlineData(MemorySnapshotComparisonFunctions.MaximumBlockCount, 1, true)]
    [InlineData(MemorySnapshotComparisonFunctions.MaximumBlockCount + 1, 1, false)]
    [InlineData(1, MemorySnapshotComparisonFunctions.MaximumBlockCount + 1, false)]
    public void GivenVeryManyBlocks_WhenTwoSnapshotsAreCompared_ThenOnlyTheTableIsThere(
        int before,
        int after,
        bool isCompared)
    {
        Tell(1, $"allocator\t1\t1\t0\t1\t10\t{before}\tMap", Block(1, 10));
        Tell(2, $"allocator\t1\t1\t0\t1\t10\t{after}\tMap", Block(1, 10));

        Compare(1, 2);

        Assert.Equal(isCompared, _list.Comparison.State == MemorySnapshotComparisonState.Compared);
        Assert.Equal(!isCompared, _list.Comparison.State == MemorySnapshotComparisonState.TooMany);
        Assert.Equal(["Map 10 10"], GetChanges());
    }

    private static string Allocator(
        int slot,
        int used,
        string name)
    {
        return $"allocator\t{slot}\t1\t0\t1\t{used}\t4\t{name}";
    }

    private static string Block(int number, int size)
    {
        return $"block\t{number}\t1\t{size}\tA.cs:1";
    }

    private static string Gpu(int used)
    {
        return $"budget\t4\t{used}\t9000\t{used}\t1\tGPU";
    }

    private string GetPath(int number)
    {
        return Path.Combine(_folder.FullName, $"{number}.txt");
    }

    private void Tell(int number, params string[] memory)
    {
        System.IO.File.WriteAllText(GetPath(number), $"dna memory snapshot\t1\nnumber\t{number}\nseconds\t1.000\n{string.Join('\n', memory)}\nend\n");
        Assert.True(MemorySnapshotListFunctions.TryReadLine(ref _list, Encoding.UTF8.GetBytes($"snapshot {GetPath(number)}").AsSpan()));
        Assert.True(_list.Problem.IsEmpty);
    }

    private void Compare(int first, int second)
    {
        MemorySnapshotListFunctions.Tick(ref _list, first, true);
        MemorySnapshotListFunctions.Tick(ref _list, second, true);
    }

    private void AssertParts(
        long kept,
        long freed,
        long added)
    {
        Assert.Equal(MemorySnapshotComparisonState.Compared, _list.Comparison.State);
        Assert.Equal((kept, freed, added), (_list.Comparison.Kept, _list.Comparison.Freed, _list.Comparison.Added));
    }

    private string[] GetChanges()
    {
        var changes = new List<string>();
        foreach (ref readonly var change in _list.Comparison.Changes)
        {
            changes.Add($"{Encoding.UTF8.GetString(change.Name.AsUtf8())} {change.Before} {change.After}");
        }

        return [.. changes];
    }
}
