// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class DataStackFunctionsTests : IDisposable
{
    public DataStackFunctionsTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void AnArrayGrowsToTheEndOfItsStackAndNoOtherFits()
    {
        var stack = DataStack.Create(Memory.Allocator);
        var array = stack.AddArray(sizeof(byte));
        var largest = DataStackFunctions.LargestBytes - array->Stack->FirstArrayBytes - DataStackArray.SizeBytes;

        Assert.True(DataStackFunctions.GrowArray(array, largest - 500_000));
        Assert.True(DataStackFunctions.GrowArray(array, largest));
        Assert.False(DataStackFunctions.GrowArray(array, largest + 1));

        Assert.Equal((nint)array->Stack + DataStackFunctions.LargestBytes, (nint)array->Limit);
        array->Count = (int)largest;
        Assert.True(stack.AddArray(sizeof(byte)) == null);
        Assert.Contains($"didn't fit on its DataStack: that gets at most {DataStackFunctions.LargestBytes / MemoryOptions.Megabyte} MB", FailedChecks.Messages[^1], StringComparison.Ordinal);
        stack.Destroy();
    }

    [Theory]
    [InlineData(4_096)]
    [InlineData(16_384)]
    [InlineData(65_536)]
    public void ArraysDontAllStartAtTheSamePlaceInAPage(int pageBytes)
    {
        const int waysOfACache = 8;
        const int lineBytes = 128;
        const int leastBytesBetweenNeighbors = 512;
        var starts = Enumerable.Range(0, 128).Select(start => DataStackFunctions.GetFirstArrayBytes(start, pageBytes)).ToArray();

        Assert.All(starts, bytes => Assert.InRange(bytes, DataStackState.SizeBytes, (pageBytes / 2) + lineBytes));
        Assert.All(starts, static bytes => Assert.Equal(0, (bytes + DataStackArray.SizeBytes) % lineBytes));
        Assert.All(starts.CountBy(static bytes => bytes), static place => Assert.InRange(place.Value, 1, waysOfACache));
        Assert.All(starts.Zip(starts[1..]), static pair => Assert.InRange(Math.Abs(pair.First - pair.Second), leastBytesBetweenNeighbors, int.MaxValue));
    }

    [Fact]
    public void StacksStartInPagesThatATlbKeepsApart()
    {
        const int placeCount = 128;
        var stacks = Enumerable.Range(0, placeCount / 2).Select(static _ => (nint)Memory.Allocator.AllocateStack(default)).ToArray();

        var places = stacks.Select(static stack => stack / CpuMemoryInfo.Current.PageSize % placeCount).Distinct().Count();

        Assert.InRange(places, stacks.Length / 2, stacks.Length);
        foreach (var stack in stacks)
        {
            DataStackFunctions.Destroy((DataStackState*)stack);
        }
    }

    [Fact]
    public void AnArrayStartsWhereItsStackSays()
    {
        var state = Memory.Allocator.AllocateStack(default);

        var array = DataStackFunctions.AddArray(state, sizeof(int));

        Assert.Equal(state->FirstArrayBytes, (byte*)array - (byte*)state);
        Assert.Equal(0, (nint)state % CpuMemoryInfo.Current.PageSize);
        DataStackFunctions.Destroy(state);
    }

    [Fact]
    public void AGenerationIsntANumberThatItemsOftenAre()
    {
        var state = Memory.Allocator.AllocateStack(default);
        var array = DataStackFunctions.AddArray(state, sizeof(int));

        Assert.True(state->Generation > 1_000_000_000);
        Assert.True(array->Generation > 1_000_000_000);
        DataStackFunctions.Destroy(state);
    }
}
