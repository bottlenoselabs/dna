// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class MemoryStackFunctionsTests : IDisposable
{
    private const int Kilobyte = 1024;
    private const long Megabyte = MemoryOptions.Megabyte;
    private const long Gigabyte = 1024 * Megabyte;

    public MemoryStackFunctionsTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Theory]
    [InlineData(2_500, 64 * Kilobyte)]
    [InlineData(100, 100_001)]
    [InlineData(1, 1_000_000_000)]
    public void GivenStacksInDifferentPlaces_WhenAnArrayFillsEach_ThenEachHoldsTheMaximumAndNoMore(int stackCount, int maximumBytes)
    {
        using var memory = UseMemory(maximumBytes);
        var stacks = Enumerable.Range(0, stackCount).Select(static _ => MemoryStack.Create(Memory.Allocator)).ToArray();

        foreach (var stack in stacks)
        {
            var array = stack.AddArray(sizeof(byte));
            var firstItem = (byte*)(array + 1);

            Assert.True(MemoryStackFunctions.GrowArray(array, maximumBytes));

            Assert.False(MemoryStackFunctions.GrowArray(array, maximumBytes + 1L));
            Assert.Equal((nint)(firstItem + maximumBytes), (nint)array->Limit);
            firstItem[maximumBytes - 1] = 1;
            stack.Destroy();
        }
    }

    [Theory]
    [InlineData(4_096)]
    [InlineData(16_384)]
    [InlineData(65_536)]
    public void WhenAFullStackIsInAnyPlace_ThenItEndsInWhatItReservesWithAPageToSpare(int pageBytes)
    {
        long[] maximums = [MemoryStackFunctions.SmallestMaximumBytes, 100_001, 2 * Gigabyte, MemoryStackFunctions.LargestMaximumBytes];

        foreach (var maximum in maximums)
        {
            var reservedBytes = MemoryStackFunctions.GetReservedBytes(maximum);
            for (var place = 0; place < MemoryStackFunctions.PlaceCount; place++)
            {
                var endOffset = MemoryStackFunctions.GetEndOffset(MemoryStackFunctions.GetFirstArrayOffset(place, pageBytes), maximum);
                var committedBytes = (long)MemoryAllocatorFunctions.AlignUp((nuint)endOffset, 64 * Kilobyte);

                Assert.InRange((place * pageBytes) + committedBytes + pageBytes, maximum, reservedBytes);
            }
        }
    }

    [Fact]
    public void GivenAFullStack_WhenAnArrayIsAdded_ThenItIsAProblemAndNoArrayIsMade()
    {
        using var memory = UseMemory(64 * Kilobyte);
        var stack = MemoryStack.Create(Memory.Allocator);
        var array = stack.AddArray(sizeof(byte));
        Assert.True(MemoryStackFunctions.GrowArray(array, 64 * Kilobyte));
        array->Count = 64 * Kilobyte;

        Assert.True(stack.AddArray(sizeof(byte)) == null);

        Assert.Contains("didn't fit on its MemoryStack: that holds 65536 bytes", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        stack.Destroy();
    }

    [Fact]
    public void GivenAStackWithRoomForMore_WhenAnArrayGrowsToTheMostItCanCount_ThenItHoldsThatAndNoMore()
    {
        using var memory = UseMemory(4 * Gigabyte);
        var stack = MemoryStack.Create(Memory.Allocator);
        var array = stack.AddArray(sizeof(byte));
        var firstItem = (byte*)(array + 1);

        Assert.True(MemoryStackFunctions.GrowArray(array, int.MaxValue));

        Assert.False(MemoryStackFunctions.GrowArray(array, int.MaxValue + 1L));
        firstItem[int.MaxValue - 1] = 1;
        Assert.Equal((nint)(firstItem + int.MaxValue), (nint)array->Limit);
        Assert.InRange(array->Stack->CapacityBytes, int.MaxValue, array->Stack->CommittedBytes);
        stack.Destroy();
    }

    [Fact]
    public void WhenAnArrayGrowsToMoreBytesThanAnIntCounts_ThenItHasRoomForItsLastItem()
    {
        const int itemCount = 300_000_000;
        using var memory = UseMemory(4 * Gigabyte);
        var stack = MemoryStack.Create(Memory.Allocator);
        var array = stack.AddArray(sizeof(long));
        var firstItem = (long*)(array + 1);

        Assert.True(MemoryStackFunctions.GrowArray(array, itemCount));

        Assert.True((long*)array->Limit > firstItem + itemCount - 1);
        stack.Destroy();
    }

    [Fact]
    public void GivenAnArrayOfMoreBytesThanAnIntCounts_WhenAnotherComesAndGoesAboveIt_ThenItKeepsItsRoom()
    {
        const int itemCount = 300_000_000;
        using var memory = UseMemory(4 * Gigabyte);
        var stack = MemoryStack.Create(Memory.Allocator);
        var array = stack.AddArray(sizeof(long));
        var firstItem = (long*)(array + 1);
        Assert.True(MemoryStackFunctions.GrowArray(array, itemCount));
        array->Count = itemCount;

        var above = stack.AddArray(sizeof(byte));
        Assert.True(MemoryStackFunctions.GrowArray(above, 1_000_000));
        Assert.True(MemoryStackFunctions.RemoveArray(above));

        Assert.True((long*)above >= firstItem + itemCount);
        Assert.True((long*)array->Limit > firstItem + itemCount - 1);
        stack.Destroy();
    }

    [Fact]
    public void WhenAnArrayIsAddedWithoutRoomForAnItem_ThenItsLimitIsAtItsFirstItem()
    {
        var stack = MemoryStack.Create(Memory.Allocator);

        var array = stack.AddArray((int)Megabyte);

        Assert.Equal((nint)(array + 1), (nint)array->Limit);
        stack.Destroy();
    }

    [Theory]
    [InlineData(Megabyte)]
    [InlineData(64 * Kilobyte)]
    public void GivenADestroyedStack_WhenAnotherIsMadeWithTheSameOrASmallerMaximum_ThenItTakesItsPlace(long maximumBytes)
    {
        using var memory = UseMemory(Megabyte);
        var destroyed = Memory.Allocator.AllocateStack(default);
        MemoryStackFunctions.Destroy(destroyed);

        MemoryStackFunctions.SetMaximum(maximumBytes);
        var next = Memory.Allocator.AllocateStack(default);

        Assert.Equal((nint)destroyed, (nint)next);
        MemoryStackFunctions.Destroy(next);
    }

    [Fact]
    public void GivenADestroyedStack_WhenAnotherIsMadeWithALargerMaximum_ThenItDoesNotTakeItsPlace()
    {
        using var memory = UseMemory(Megabyte);
        var destroyed = Memory.Allocator.AllocateStack(default);
        MemoryStackFunctions.Destroy(destroyed);

        MemoryStackFunctions.SetMaximum(2 * Megabyte);
        var next = Memory.Allocator.AllocateStack(default);

        Assert.NotEqual((nint)destroyed, (nint)next);
        MemoryStackFunctions.Destroy(next);
    }

    [Fact]
    public void WhenMoreStacksAreMadeThanThereAreAddressesFor_ThenTheRestAreNotAliveAndEachIsAProblem()
    {
        const int moreThanFit = 16;
        const long maximumBytes = 1L << 45;
        using var memory = UseMemory(Megabyte);
        MemoryStackFunctions.SetMaximum(maximumBytes);

        var stacks = Enumerable.Range(0, moreThanFit).Select(static _ => MemoryStack.Create(Memory.Allocator)).ToArray();

        var made = stacks.Where(static stack => stack.IsAlive).ToArray();
        Assert.True(made.Length < moreThanFit);
        Assert.Equal(moreThanFit - made.Length, FailedChecks.Messages.Count);
        Assert.Contains($"that holds {maximumBytes} bytes", FailedChecks.Messages[0], StringComparison.Ordinal);
        foreach (var stack in made)
        {
            stack.Destroy();
        }
    }

    [Fact]
    public void WhenTheStatesOfAStackAndAnArrayAreMeasured_ThenEachHasTheSizeItSays()
    {
        Assert.Equal(MemoryStackState.SizeBytes, sizeof(MemoryStackState));
        Assert.Equal(MemoryStackArray.SizeBytes, sizeof(MemoryStackArray));
    }

    [Theory]
    [InlineData(4_096)]
    [InlineData(16_384)]
    [InlineData(65_536)]
    public void WhenStacksAreInEachPlace_ThenTheirItemsStartApartOnCacheLinesInTheFirstHalfOfAPage(int pageBytes)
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
    public void GivenStacksADistanceApart_WhenTheirArraysArePlaced_ThenTheyFitInACache(int distance)
    {
        const int waysOfACache = 8;
        const int smallestPageBytes = 4_096;
        var places = Enumerable.Range(0, 32).Select(i => i * distance % MemoryStackFunctions.PlaceCount).ToArray();

        var offsets = places.CountBy(static place => MemoryStackFunctions.GetFirstArrayOffset(place, smallestPageBytes));

        Assert.All(offsets, static offset => Assert.InRange(offset.Value, 1, waysOfACache));
    }

    [Fact]
    public void WhenManyStacksAreMadeDestroyedAndMadeAgain_ThenTheyStartInManyPlacesBothTimes()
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
    public void GivenAnEmptyStack_WhenAnArrayIsAdded_ThenItStartsWhereTheStackSays()
    {
        var state = Memory.Allocator.AllocateStack(default);

        var array = MemoryStackFunctions.AddArray(state, sizeof(int));

        Assert.Equal(state->FirstArrayOffset, (byte*)array - (byte*)state);
        Assert.Equal(0, (nint)state % CpuMemoryInfo.Current.PageSize);
        MemoryStackFunctions.Destroy(state);
    }

    [Fact]
    public void WhenAStackIsMadeAndGrows_ThenBothAreCountedAsAllocationsWithTheirBytes()
    {
        var before = MemoryThreadFunctions.FindAllocations();

        var state = Memory.Allocator.AllocateStack(default);
        var array = MemoryStackFunctions.AddArray(state, sizeof(byte));
        Assert.True(MemoryStackFunctions.GrowArray(array, 1_000_000));

        var after = MemoryThreadFunctions.FindAllocations();
        Assert.Equal(2, after.Count - before.Count);
        Assert.Equal(state->CapacityBytes, after.Bytes - before.Bytes);
        MemoryStackFunctions.Destroy(state);
    }

    [Fact]
    public void WhenAStackAndAnArrayAreMade_ThenTheirGenerationsAreNumbersThatItemsRarelyAre()
    {
        var state = Memory.Allocator.AllocateStack(default);
        var array = MemoryStackFunctions.AddArray(state, sizeof(int));

        Assert.True(state->Generation > 1_000_000_000);
        Assert.True(array->Generation > 1_000_000_000);
        MemoryStackFunctions.Destroy(state);
    }

    [Fact]
    public void GivenAStackOutOfGenerations_WhenAnArrayIsAdded_ThenTheyStartAgainWhereTheyFirstDid()
    {
        var state = Memory.Allocator.AllocateStack(default);
        var firstGeneration = state->Generation;
        state->LastGeneration = uint.MaxValue - 3;

        var array = MemoryStackFunctions.AddArray(state, sizeof(int));

        Assert.InRange(array->Generation, 1_000_000_000U, firstGeneration);
        MemoryStackFunctions.Destroy(state);
    }

    private static TestMemory UseMemory(long maximumStackBytes)
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 3 * Gigabyte,
            MaximumStackBytes = maximumStackBytes
        };
        return TestMemory.Use(options);
    }
}
