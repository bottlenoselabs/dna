// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryStackFunctionsTests : IDisposable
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
        unsafe
        {
            using var memory = UseMemory(maximumBytes);
            var stacks = AllocateStacks(stackCount);

            foreach (var stack in stacks)
            {
                var array = MemoryStackFunctions.AddArray((MemoryStackState*)stack, sizeof(byte), 0, 0);
                var firstItem = (byte*)(array + 1);

                Assert.True(MemoryStackFunctions.GrowArray(array, maximumBytes));

                Assert.False(MemoryStackFunctions.GrowArray(array, maximumBytes + 1L));
                Assert.Equal((nint)(firstItem + maximumBytes), (nint)array->Limit);
                firstItem[maximumBytes - 1] = 1;
                MemoryStackFunctions.Destroy(array->Stack);
            }
        }
    }

    [Theory]
    [InlineData(2_500, 64 * Kilobyte)]
    [InlineData(100, 100_001)]
    [InlineData(1, 1_000_000_000)]
    public void GivenStacksInDifferentPlaces_WhenAnArrayOfTheMaximumIsAdded_ThenItFitsAndALargerOneDoesNot(int stackCount, int maximumBytes)
    {
        unsafe
        {
            using var memory = UseMemory(maximumBytes);
            var stacks = CreateStacks(stackCount);

            foreach (var stack in stacks)
            {
                Assert.True(stack.AddArray(sizeof(byte), maximumBytes + 1, default) == null);
                var array = stack.AddArray(sizeof(byte), maximumBytes, default);

                Assert.True(array != null);
                ((byte*)(array + 1))[maximumBytes - 1] = 1;
                stack.Destroy();
            }

            Assert.Equal(stackCount, FailedChecks.Messages.Count);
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
        Assert.True(stack.AddArray(sizeof(byte), 64 * Kilobyte, default) != null);

        Assert.True(stack.AddArray(sizeof(byte), 0, default) == null);

        Assert.Contains("didn't fit on its MemoryStack: that holds 65536 bytes", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        stack.Destroy();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void GivenAnEmptyStack_WhenAnArrayOfItsRoomOrAByteMoreIsAdded_ThenItGrowsOnlyForThatByte(int moreBytes, bool grows)
    {
        unsafe
        {
            var state = Memory.Allocator.AllocateStack(default);
            var firstPageBytes = state->CapacityBytes;
            var capacity = (int)firstPageBytes - state->FirstArrayOffset - MemoryStackArray.SizeBytes + moreBytes;

            var array = MemoryStackFunctions.AddArray(state, sizeof(byte), capacity, 0);

            Assert.Equal(grows, state->CapacityBytes > firstPageBytes);
            Assert.Equal((nint)((byte*)(array + 1) + capacity), (nint)array->Limit);
            MemoryStackFunctions.Destroy(state);
        }
    }

    [Fact]
    public void GivenAStackWithRoomForMore_WhenAnArrayGrowsToTheMostItCanCount_ThenItHoldsThatAndNoMore()
    {
        unsafe
        {
            using var memory = UseMemory(4 * Gigabyte);
            var array = AddEmptyArray(sizeof(byte));
            var firstItem = (byte*)(array + 1);

            Assert.True(MemoryStackFunctions.GrowArray(array, int.MaxValue));

            Assert.False(MemoryStackFunctions.GrowArray(array, int.MaxValue + 1L));
            firstItem[int.MaxValue - 1] = 1;
            Assert.Equal((nint)(firstItem + int.MaxValue), (nint)array->Limit);
            Assert.InRange(array->Stack->CapacityBytes, int.MaxValue, array->Stack->CommittedBytes);
            MemoryStackFunctions.Destroy(array->Stack);
        }
    }

    [Fact]
    public void WhenAnArrayGrowsToMoreBytesThanAnIntCounts_ThenItHasRoomForItsLastItem()
    {
        unsafe
        {
            const int itemCount = 300_000_000;
            using var memory = UseMemory(4 * Gigabyte);
            var array = AddEmptyArray(sizeof(long));
            var firstItem = (long*)(array + 1);

            Assert.True(MemoryStackFunctions.GrowArray(array, itemCount));

            Assert.True((long*)array->Limit > firstItem + itemCount - 1);
            MemoryStackFunctions.Destroy(array->Stack);
        }
    }

    [Fact]
    public void GivenAnArrayOfMoreBytesThanAnIntCounts_WhenAnotherComesAndGoesAboveIt_ThenItKeepsItsItems()
    {
        unsafe
        {
            const int itemCount = 300_000_000;
            using var memory = UseMemory(4 * Gigabyte);
            var stack = MemoryStack.Create(Memory.Allocator);
            var array = stack.AddArray(sizeof(long), itemCount, default);
            var lastItem = (long*)(array + 1) + itemCount - 1;
            *lastItem = 7;

            var above = stack.AddArray(sizeof(byte), 1_000_000, default);
            Assert.True(MemoryStackFunctions.RemoveArray(above));

            Assert.True((long*)above > lastItem);
            Assert.Equal(7, *lastItem);
            stack.Destroy();
        }
    }

    [Fact]
    public void GivenAnArrayUnderAnother_WhenItsRoomIsAsked_ThenItHasNone()
    {
        unsafe
        {
            var array = AddEmptyArray(sizeof(byte));
            Assert.True(MemoryStackFunctions.GetRoomBytes(array) > 0);
            _ = MemoryStackFunctions.AddArray(array->Stack, sizeof(byte), 0, 0);

            Assert.Equal(0, MemoryStackFunctions.GetRoomBytes(array));

            MemoryStackFunctions.Destroy(array->Stack);
        }
    }

    [Fact]
    public void GivenAnArrayOfADestroyedStack_WhenItGrows_ThenItStillHasNoRoom()
    {
        unsafe
        {
            var array = AddEmptyArray(sizeof(int));
            MemoryStackFunctions.Destroy(array->Stack);

            Assert.False(MemoryStackFunctions.GrowArray(array, 1));

            Assert.Equal(0, (nint)array->Limit);
        }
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

        var stacks = CreateStacks(moreThanFit);

        var madeCount = 0;
        foreach (var stack in stacks)
        {
            if (stack.IsAlive)
            {
                madeCount++;
                stack.Destroy();
            }
        }

        Assert.True(madeCount < moreThanFit);
        Assert.Equal(moreThanFit - madeCount, FailedChecks.Messages.Count);
        Assert.Contains($"that holds {maximumBytes} bytes", FailedChecks.Messages[0], StringComparison.Ordinal);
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

        var offsets = new int[MemoryStackFunctions.PlaceCount];
        for (var place = 0; place < offsets.Length; place++)
        {
            offsets[place] = MemoryStackFunctions.GetFirstArrayOffset(place, pageBytes);
        }

        Assert.All(offsets, offset => Assert.InRange(offset, MemoryStackState.SizeBytes, (pageBytes / 2) + lineBytes));
        Assert.All(offsets, static offset => Assert.Equal(0, (offset + MemoryStackArray.SizeBytes) % lineBytes));
        for (var place = 1; place < offsets.Length; place++)
        {
            Assert.InRange(Math.Abs(offsets[place] - offsets[place - 1]), leastBytesBetweenNeighbors, int.MaxValue);
        }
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
        const int stackCount = 32;
        const int waysOfACache = 8;
        const int smallestPageBytes = 4_096;
        var countsByOffset = new Dictionary<int, int>();

        for (var i = 0; i < stackCount; i++)
        {
            var place = i * distance % MemoryStackFunctions.PlaceCount;
            var offset = MemoryStackFunctions.GetFirstArrayOffset(place, smallestPageBytes);
            _ = countsByOffset.TryGetValue(offset, out var count);
            countsByOffset[offset] = count + 1;
        }

        foreach (var count in countsByOffset.Values)
        {
            Assert.InRange(count, 1, waysOfACache);
        }
    }

    [Fact]
    public void WhenManyStacksAreMadeDestroyedAndMadeAgain_ThenTheyStartInManyPlacesBothTimes()
    {
        unsafe
        {
            const int stackCount = 128;
            const int leastPages = 64;
            const int leastOffsets = 16;

            for (var round = 0; round < 2; round++)
            {
                var stacks = AllocateStacks(stackCount);

                var pages = new HashSet<nint>();
                var offsets = new HashSet<int>();
                var largestOffset = 0;
                foreach (var stack in stacks)
                {
                    var state = (MemoryStackState*)stack;
                    _ = pages.Add(stack / CpuMemoryInfo.Current.PageSize % stackCount);
                    _ = offsets.Add(state->FirstArrayOffset);
                    largestOffset = Math.Max(largestOffset, state->FirstArrayOffset);
                    MemoryStackFunctions.Destroy(state);
                }

                Assert.InRange(pages.Count, leastPages, stackCount);
                Assert.InRange(offsets.Count, leastOffsets, stackCount);
                Assert.InRange(largestOffset, MemoryStackState.SizeBytes, CpuMemoryInfo.Current.PageSize / 2);
            }
        }
    }

    [Fact]
    public void GivenAnEmptyStack_WhenAnArrayIsAdded_ThenItStartsWhereTheStackSays()
    {
        unsafe
        {
            var state = Memory.Allocator.AllocateStack(default);

            var array = MemoryStackFunctions.AddArray(state, sizeof(int), 1, 0);

            Assert.Equal(state->FirstArrayOffset, (byte*)array - (byte*)state);
            Assert.Equal(0, (nint)state % CpuMemoryInfo.Current.PageSize);
            MemoryStackFunctions.Destroy(state);
        }
    }

    [Fact]
    public void WhenAStackIsMadeAndGrows_ThenBothAreCountedAsAllocationsWithTheirBytes()
    {
        unsafe
        {
            var before = MemoryThreadFunctions.FindAllocations();

            var state = Memory.Allocator.AllocateStack(default);
            var array = MemoryStackFunctions.AddArray(state, sizeof(byte), 0, 0);
            Assert.True(MemoryStackFunctions.GrowArray(array, 1_000_000));

            var after = MemoryThreadFunctions.FindAllocations();
            Assert.Equal(2, after.Count - before.Count);
            Assert.Equal(state->CapacityBytes, after.Bytes - before.Bytes);
            MemoryStackFunctions.Destroy(state);
        }
    }

    [Fact]
    public void WhenAStackAndAnArrayAreMade_ThenTheirGenerationsAreNumbersThatItemsRarelyAre()
    {
        unsafe
        {
            var state = Memory.Allocator.AllocateStack(default);
            var array = MemoryStackFunctions.AddArray(state, sizeof(int), 1, 0);

            Assert.True(state->Generation > 1_000_000_000);
            Assert.True(array->Generation > 1_000_000_000);
            Assert.True(MemoryStackFunctions.GetNextBlockGeneration() > 1_000_000_000);
            MemoryStackFunctions.Destroy(state);
        }
    }

    [Fact]
    public void GivenAStackOutOfGenerations_WhenAnArrayIsAdded_ThenTheyStartAgainWhereTheyFirstDid()
    {
        unsafe
        {
            var state = Memory.Allocator.AllocateStack(default);
            var firstGeneration = state->Generation;
            state->LastGeneration = uint.MaxValue;

            var array = MemoryStackFunctions.AddArray(state, sizeof(int), 1, 0);

            Assert.InRange(array->Generation, 1_000_000_000U, firstGeneration);
            MemoryStackFunctions.Destroy(state);
        }
    }

    private static nint[] AllocateStacks(int count)
    {
        var stacks = new nint[count];
        for (var i = 0; i < count; i++)
        {
            stacks[i] = (nint)Memory.Allocator.AllocateStack(default);
        }

        return stacks;
    }

    private static MemoryStack[] CreateStacks(int count)
    {
        var stacks = new MemoryStack[count];
        for (var i = 0; i < count; i++)
        {
            stacks[i] = MemoryStack.Create(Memory.Allocator);
        }

        return stacks;
    }

    private static MemoryStackArray* AddEmptyArray(int itemBytes)
    {
        return MemoryStackFunctions.AddArray(Memory.Allocator.AllocateStack(default), itemBytes, 0, 0);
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
