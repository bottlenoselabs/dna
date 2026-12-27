// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class MemoryStackFunctionsTests : IDisposable
{
    private const int Kilobyte = 1024;
    private const int StepBytes = 64 * Kilobyte;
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
    public void AStackHoldsItsMaximumAndNoMoreWhereverItStarts(int stackCount, int maximumBytes)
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
    public void EveryPlaceIsInWhatAStackReservesWithAPageToSpare(int pageBytes)
    {
        const int moreStacksThanPages = 5_000;
        long[] maximums = [MemoryStackFunctions.SmallestMaximumBytes, 100_001, 2 * Gigabyte, MemoryStackFunctions.LargestMaximumBytes];
        foreach (var maximum in maximums)
        {
            for (var reservedStart = 0; reservedStart < StepBytes; reservedStart += pageBytes)
            {
                var reservedEnd = reservedStart + MemoryStackFunctions.GetReservedBytes(maximum);
                for (var stackNumber = 1; stackNumber <= moreStacksThanPages; stackNumber++)
                {
                    var stackStart = reservedStart + MemoryStackFunctions.GetStackOffset(stackNumber, pageBytes);
                    var endOffset = MemoryStackFunctions.GetEndOffset(MemoryStackFunctions.GetFirstArrayOffset(stackNumber, pageBytes), maximum);
                    var committedEnd = (long)MemoryAllocatorFunctions.AlignUp((nuint)(stackStart + endOffset), StepBytes);
                    Assert.InRange(committedEnd + pageBytes, maximum, reservedEnd);
                }
            }
        }
    }

    [Theory]
    [InlineData(64 * Kilobyte)]
    [InlineData(100_001)]
    [InlineData(1_000_000_000)]
    public void StacksDontOverlap(int maximumBytes)
    {
        const int stackCount = 50;
        using var memory = UseMemory(maximumBytes);
        var stacks = Enumerable.Range(0, stackCount).Select(static _ => (nint)Memory.Allocator.AllocateStack(default)).ToArray();

        var starts = stacks.Order().ToArray();
        foreach (var stack in stacks)
        {
            MemoryStackFunctions.Destroy((MemoryStackState*)stack);
        }

        Assert.All(starts.Zip(starts[1..]), pair => Assert.InRange((long)(pair.Second - pair.First), maximumBytes + 1L, long.MaxValue));
    }

    [Fact]
    public void NoArrayFitsOnAFullStack()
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
    public void AnArrayHasNoMoreItemsThanItCanCount()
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
    public void AnArrayTakesMoreBytesThanAnIntCounts()
    {
        const int itemCount = 300_000_000;
        using var memory = UseMemory(4 * Gigabyte);
        var stack = MemoryStack.Create(Memory.Allocator);
        var array = stack.AddArray(sizeof(long));
        var firstItem = (long*)(array + 1);

        Assert.True(MemoryStackFunctions.GrowArray(array, itemCount));
        Assert.True((long*)array->Limit > firstItem + itemCount - 1);
        array->Count = itemCount;
        var above = stack.AddArray(sizeof(byte));
        Assert.True(MemoryStackFunctions.GrowArray(above, 1_000_000));

        Assert.True((long*)above >= firstItem + itemCount);
        Assert.True(MemoryStackFunctions.RemoveArray(above));
        Assert.True((long*)array->Limit > firstItem + itemCount - 1);
        stack.Destroy();
    }

    [Fact]
    public void AnArraysLimitIsNeverBeforeItsFirstItem()
    {
        var stack = MemoryStack.Create(Memory.Allocator);

        var array = stack.AddArray((int)Megabyte);

        Assert.Equal((nint)(array + 1), (nint)array->Limit);
        stack.Destroy();
    }

    [Fact]
    public void ADestroyedStackIsUsedAgainUnlessTheMaximumIsLargerNow()
    {
        const int fewerThanAreReservedAtOnce = 8;
        using var memory = UseMemory(64 * Kilobyte);
        MemoryStackFunctions.SetMaximum(Megabyte);
        var first = Memory.Allocator.AllocateStack(default);
        MemoryStackFunctions.Destroy(first);

        MemoryStackFunctions.SetMaximum(Megabyte);
        var same = Memory.Allocator.AllocateStack(default);
        MemoryStackFunctions.Destroy(same);
        MemoryStackFunctions.SetMaximum(64 * Kilobyte);
        var smaller = Memory.Allocator.AllocateStack(default);
        MemoryStackFunctions.Destroy(smaller);
        MemoryStackFunctions.SetMaximum(2 * Megabyte);
        var larger = Memory.Allocator.AllocateStack(default);
        MemoryStackFunctions.Destroy(larger);

        Assert.Equal((nint)first, (nint)same);
        Assert.Equal((nint)first, (nint)smaller);
        var bytesBetween = Math.Abs((nint)larger - (nint)first);
        Assert.InRange(bytesBetween, fewerThanAreReservedAtOnce * MemoryStackFunctions.GetReservedBytes(Megabyte), long.MaxValue);
    }

    [Fact]
    public void AStackIsntMadeWhenNoAddressesAreLeft()
    {
        const int fewerThanFit = 2;
        const int moreThanFit = 16;
        const long maximumBytes = 1L << 44;
        using var memory = UseMemory(Megabyte);
        MemoryStackFunctions.SetMaximum(maximumBytes);

        var stacks = Enumerable.Range(0, moreThanFit).Select(static _ => MemoryStack.Create(Memory.Allocator)).ToArray();

        var made = stacks.Where(static stack => stack.IsAlive).ToArray();
        Assert.InRange(made.Length, fewerThanFit, moreThanFit - 1);
        Assert.Equal(moreThanFit - made.Length, FailedChecks.Messages.Count);
        Assert.Contains($"that holds {maximumBytes} bytes", FailedChecks.Messages[0], StringComparison.Ordinal);
        foreach (var stack in made)
        {
            stack.Destroy();
        }
    }

    [Fact]
    public void AStacksStateHasTheSizeItSays()
    {
        Assert.Equal(MemoryStackState.SizeBytes, sizeof(MemoryStackState));
        Assert.Equal(MemoryStackArray.SizeBytes, sizeof(MemoryStackArray));
    }

    [Theory]
    [InlineData(4_096)]
    [InlineData(16_384)]
    [InlineData(65_536)]
    public void ItemsStartOnACacheLineInTheFirstHalfOfAPage(int pageBytes)
    {
        const int lineBytes = 128;
        const int leastBytesBetweenNeighbors = 512;
        var offsets = Enumerable.Range(0, MemoryStackFunctions.PlaceCount).Select(stackNumber => MemoryStackFunctions.GetFirstArrayOffset(stackNumber, pageBytes)).ToArray();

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
        var stackNumbers = Enumerable.Range(0, 32).Select(i => i * distance).ToArray();

        var offsets = stackNumbers.CountBy(static stackNumber => MemoryStackFunctions.GetFirstArrayOffset(stackNumber, smallestPageBytes));

        Assert.All(offsets, static offset => Assert.InRange(offset.Value, 1, waysOfACache));
    }

    [Theory]
    [InlineData(4_096)]
    [InlineData(16_384)]
    [InlineData(65_536)]
    public void StacksStartAllOver16Megabytes(int pageBytes)
    {
        const int stackCount = 32;
        const int leastMegabytes = 12;

        var megabytes = Enumerable.Range(1, stackCount).Select(stackNumber => MemoryStackFunctions.GetStackOffset(stackNumber, pageBytes) / Megabyte).Distinct();

        Assert.InRange(megabytes.Count(), leastMegabytes, stackCount);
    }

    [Theory]
    [InlineData(4_096)]
    [InlineData(16_384)]
    public void StacksUpTo64ApartStartInPagesThatATlbKeepsApart(int pageBytes)
    {
        const int stackCount = 32;
        const int setsOfATlb = 16;
        const int mostInASet = 10;
        for (var distance = 1; distance <= 64; distance++)
        {
            var sets = Enumerable.Range(1, stackCount).CountBy(i => MemoryStackFunctions.GetStackOffset(i * distance, pageBytes) / pageBytes % setsOfATlb);

            Assert.All(sets, static set => Assert.InRange(set.Value, 1, mostInASet));
        }
    }

    [Fact]
    public void AStacksMemoryEndsAtAMultipleOf64KilobytesWhereverItStarts()
    {
        var states = Enumerable.Range(0, 32).Select(static _ => (nint)Memory.Allocator.AllocateStack(default)).ToArray();
        int[] itemCounts = [20_000, 100_000, 300_000];
        foreach (MemoryStackState* state in states)
        {
            var array = MemoryStackFunctions.AddArray(state, sizeof(int));
            foreach (var itemCount in itemCounts)
            {
                Assert.True(MemoryStackFunctions.GrowArray(array, itemCount));
                Assert.Equal(0, ((nint)state + state->CommittedBytes) % StepBytes);
            }
        }

        foreach (MemoryStackState* state in states)
        {
            MemoryStackFunctions.Destroy(state);
        }
    }

    [Fact]
    public void StacksStartInDifferentPlacesAndKeepThem()
    {
        const int stackCount = 128;
        const int leastPages = 64;
        const int leastMegabytes = 12;
        const int leastOffsets = 16;
        for (var round = 0; round < 2; round++)
        {
            var stacks = Enumerable.Range(0, stackCount).Select(static _ => (nint)Memory.Allocator.AllocateStack(default)).ToArray();
            var pages = stacks.Select(static stack => stack / CpuMemoryInfo.Current.PageSize % stackCount).Distinct().Count();
            var megabytes = stacks.Select(static stack => stack / Megabyte % 16).Distinct().Count();
            var offsets = stacks.Select(static stack => ((MemoryStackState*)stack)->FirstArrayOffset).Distinct().Count();
            var largestOffset = stacks.Max(static stack => ((MemoryStackState*)stack)->FirstArrayOffset);
            foreach (var stack in stacks)
            {
                MemoryStackFunctions.Destroy((MemoryStackState*)stack);
            }

            Assert.InRange(pages, leastPages, stackCount);
            Assert.InRange(megabytes, leastMegabytes, stackCount);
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
    public void AStackAndWhatItGrowsByAreAllocations()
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
    public void AGenerationIsntANumberThatItemsOftenAre()
    {
        var state = Memory.Allocator.AllocateStack(default);
        var array = MemoryStackFunctions.AddArray(state, sizeof(int));

        Assert.True(state->Generation > 1_000_000_000);
        Assert.True(array->Generation > 1_000_000_000);
        MemoryStackFunctions.Destroy(state);
    }

    [Fact]
    public void GenerationsStartAgainWhereTheyFirstStarted()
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
