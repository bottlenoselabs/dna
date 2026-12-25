// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class MemoryStackFunctionsTests : IDisposable
{
    public MemoryStackFunctionsTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1_500)]
    public void AnArrayGrowsToTheEndOfItsStackAndNoOtherFits(int stackCount)
    {
        var stacks = Enumerable.Range(0, stackCount).Select(static _ => MemoryStack.Create(Memory.Allocator)).ToArray();
        var stack = stacks[^1];
        var array = stack.AddArray(sizeof(byte));
        var largest = MemoryStackFunctions.LargestBytes - array->Stack->FirstArrayOffset - MemoryStackArray.SizeBytes;

        Assert.True(MemoryStackFunctions.GrowArray(array, largest - 500_000));
        Assert.True(MemoryStackFunctions.GrowArray(array, largest));
        Assert.False(MemoryStackFunctions.GrowArray(array, largest + 1));

        Assert.Equal((nint)array->Stack + MemoryStackFunctions.LargestBytes, (nint)array->Limit);
        array->Count = (int)largest;
        Assert.True(stack.AddArray(sizeof(byte)) == null);
        Assert.Contains("didn't fit on its MemoryStack: that gets at most 2042 MB", FailedChecks.Messages[^1], StringComparison.Ordinal);
        foreach (var each in stacks)
        {
            each.Destroy();
        }
    }

    [Theory]
    [InlineData(4_096)]
    [InlineData(16_384)]
    [InlineData(65_536)]
    public void ItemsStartOnACacheLineInTheFirstHalfOfAPage(int pageBytes)
    {
        const int lineBytes = 128;
        const int leastBytesBetweenNeighbors = 512;
        var offsets = Enumerable.Range(0, MemoryStackFunctions.PlaceCount).Select(place => MemoryStackFunctions.GetFirstArrayOffset(place, pageBytes)).ToArray();

        Assert.All(offsets, offset => Assert.InRange(offset, MemoryStackState.SizeBytes, (pageBytes / 2) + lineBytes));
        Assert.All(offsets, static offset => Assert.Equal(0, (offset + MemoryStackArray.SizeBytes) % lineBytes));
        Assert.All(offsets.Zip(offsets[1..]), static pair => Assert.InRange(Math.Abs(pair.First - pair.Second), leastBytesBetweenNeighbors, int.MaxValue));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(64)]
    [InlineData(128)]
    public void ArraysOfStacksThatFarApartFitInACache(int distance)
    {
        const int waysOfACache = 8;
        const int smallestPageBytes = 4_096;
        var places = Enumerable.Range(0, 32).Select(i => i * distance % MemoryStackFunctions.PlaceCount).ToArray();

        var offsets = places.CountBy(static place => MemoryStackFunctions.GetFirstArrayOffset(place, smallestPageBytes));

        Assert.All(offsets, static offset => Assert.InRange(offset.Value, 1, waysOfACache));
    }

    [Fact]
    public void StacksStartInDifferentPlacesAndKeepThem()
    {
        const int stackCount = 128;
        const int leastPages = 64;
        const int leastOffsets = 16;
        for (var round = 0; round < 2; round++)
        {
            var stacks = Enumerable.Range(0, stackCount).Select(static _ => (nint)Memory.Allocator.AllocateStack(default)).ToArray();
            var pages = stacks.Select(static stack => stack / CpuMemoryInfo.Current.PageSize % stackCount).Distinct().Count();
            var offsets = stacks.Select(static stack => ((MemoryStackState*)stack)->FirstArrayOffset).Distinct().Count();
            var largestOffset = stacks.Max(static stack => ((MemoryStackState*)stack)->FirstArrayOffset);
            foreach (var stack in stacks)
            {
                MemoryStackFunctions.Destroy((MemoryStackState*)stack);
            }

            Assert.InRange(pages, leastPages, stackCount);
            Assert.InRange(offsets, leastOffsets, stackCount);
            Assert.InRange(largestOffset, MemoryStackState.SizeBytes, CpuMemoryInfo.Current.PageSize / 2);
        }
    }

    [Fact]
    public void AnArrayStartsWhereItsStackSays()
    {
        var state = Memory.Allocator.AllocateStack(default);

        var array = MemoryStackFunctions.AddArray(state, sizeof(int));

        Assert.Equal(state->FirstArrayOffset, (byte*)array - (byte*)state);
        Assert.Equal(0, (nint)state % CpuMemoryInfo.Current.PageSize);
        MemoryStackFunctions.Destroy(state);
    }

    [Fact]
    public void WhatAnArrayGrowsByIsAnAllocation()
    {
        var state = Memory.Allocator.AllocateStack(default);
        var array = MemoryStackFunctions.AddArray(state, sizeof(byte));
        var before = MemoryThreadFunctions.FindAllocations();

        Assert.True(MemoryStackFunctions.GrowArray(array, 1_000_000));

        var after = MemoryThreadFunctions.FindAllocations();
        Assert.Equal(1, after.Count - before.Count);
        Assert.Equal(state->CapacityBytes - CpuMemoryInfo.Current.PageSize, after.Bytes - before.Bytes);
        MemoryStackFunctions.Destroy(state);
    }

    [Fact]
    public void AGenerationIsntANumberThatItemsOftenAre()
    {
        var state = Memory.Allocator.AllocateStack(default);
        var array = MemoryStackFunctions.AddArray(state, sizeof(int));

        Assert.True(state->Generation > 1_000_000_000);
        Assert.True(array->Generation > 1_000_000_000);
        MemoryStackFunctions.Destroy(state);
    }
}
