// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ArrayDynamicTests : IDisposable
{
    private readonly MemoryAllocator _allocator;

    public ArrayDynamicTests()
    {
        FailedChecks.Capture();
        _allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Arrays"u8);
        ArrayDynamic.Create<int>(_allocator).Destroy();
    }

    public void Dispose()
    {
        _allocator.Destroy();
        FailedChecks.Release();
    }

    [Fact]
    public void GivenAReferenceToAnItem_WhenAMillionMoreAreAdded_ThenTheItemStaysWhereItIs()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        Assert.True(items.Add(-1));
        ref var first = ref items[0];
        var span = items.AsSpan();

        for (var i = 0; i < 1_000_000; i++)
        {
            _ = items.Add(i);
        }

        first = 7;
        Assert.Equal(7, items[0]);
        Assert.True(Unsafe.AreSame(ref span[0], ref items[0]));
        Assert.Equal(1_000_001, items.Count);
        Assert.Equal(999_999, items[1_000_000]);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenRangesAreAdded_ThenTheyAreAfterTheItemsInOrder()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        var many = new int[1_000_000];
        for (var i = 0; i < many.Length; i++)
        {
            many[i] = i + 1;
        }

        Assert.True(items.Add(0));

        Assert.True(items.AddRange(many));
        Assert.True(items.AddRange(default));
        Assert.True(items.AddRange([1_000_001, 1_000_002]));

        Assert.Equal(1_000_003, items.Count);
        var isInOrder = true;
        for (var i = 0; i < items.Count; i++)
        {
            isInOrder &= items[i] == i;
        }

        Assert.True(isInOrder);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayOfBytes_WhenRangesFillItsMemoryExactly_ThenItGrowsForTheNextOne()
    {
        const int count = 300_000;
        var items = ArrayDynamic.Create<byte>(_allocator);

        for (var i = 0; i < count; i++)
        {
            _ = items.AddRange([(byte)i]);
        }

        Assert.Equal(count, items.Count);
        var isInOrder = true;
        for (var i = 0; i < items.Count; i++)
        {
            isInOrder &= items[i] == (byte)i;
        }

        Assert.True(isInOrder);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenTwoArrays_WhenBothGrowInTurns_ThenEachHasItsItems()
    {
        const int count = 100_000;
        var first = ArrayDynamic.Create<int>(_allocator);
        var second = ArrayDynamic.Create<long>(_allocator);

        for (var i = 0; i < count; i++)
        {
            Assert.True(first.Add(1));
            Assert.True(second.Add(2));
        }

        Assert.Equal(count, first.Count);
        Assert.Equal(count, second.Count);
        Assert.False(first.AsSpan().ContainsAnyExcept(1));
        Assert.False(second.AsSpan().ContainsAnyExcept(2));
        first.Destroy();
        second.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenItemsAreInsertedAnywhere_ThenTheyAreInOrder()
    {
        var items = ArrayDynamic.Create<int>(_allocator);

        Assert.True(items.Insert(0, 2));
        Assert.True(items.Insert(1, 4));
        Assert.True(items.Insert(0, 1));
        Assert.True(items.Insert(2, 3));

        Assert.Equal([1, 2, 3, 4], items.AsSpan().ToArray());
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenForeachChangesEachItem_ThenEveryItemIsChanged()
    {
        var items = ArrayDynamic.Create<int>(Memory.Allocator);
        Assert.True(items.Add(1));
        Assert.True(items.Add(2));

        foreach (ref var item in items)
        {
            item *= 10;
        }

        Assert.Equal([10, 20], items.AsSpan().ToArray());
        items.Destroy();
    }

    [Fact]
    public void GivenAnArrayThatFillsItsStack_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        using var memory = UseMemory(64 * 1024);
        var items = ArrayDynamic.Create<byte>(Memory.Allocator);
        AddItems(items, 64 * 1024, (byte)1);

        Assert.False(items.Add(1));

        Assert.Equal(64 * 1024, items.Count);
        Assert.Contains("at most 65536 bytes, as MemoryOptions.MaximumStackBytes says", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public void GivenAnArrayWithTheMostItemsItCanHave_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        unsafe
        {
            using var memory = UseMemory(4L << 30);
            var array = MemoryStackFunctions.AddArray(Memory.Allocator.AllocateStack(default), sizeof(byte), 0, 0);
            Assert.True(MemoryStackFunctions.GrowArray(array, int.MaxValue));
            array->Count = int.MaxValue;
            var items = new ArrayDynamic<byte>(array);

            Assert.False(items.Add(1));

            Assert.Equal(int.MaxValue, items.Count);
            Assert.Contains("couldn't grow to 2147483648 items", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
            items.Destroy();
        }
    }

    [Fact]
    public void GivenALargeArray_WhenItGrows_ThenItTakesAMegabyteMore()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        AddItems(items, 1_000_000, 1);
        var before = _allocator.AllocatedBytes;

        while (_allocator.AllocatedBytes == before)
        {
            Assert.True(items.Add(1));
        }

        Assert.Equal(1 << 20, _allocator.AllocatedBytes - before);
        items.Destroy();
    }

    [Fact]
    public void WhenArraysAreFilledWithItemsOfAnySize_ThenEachHasAllItsItems()
    {
        FillArray<byte>(200_000, 7);
        FillArray(10_000, (1L, 2L, 3L, 4L, 5L));

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenALargeArray_WhenItIsDestroyed_ThenItGivesItsMemoryBack()
    {
        var before = Memory.GeneralBudget.Allocated;
        var items = ArrayDynamic.Create<int>(_allocator);
        AddItems(items, 1_000_000, 7);
        var allocated = _allocator.AllocatedBytes;
        Assert.InRange(allocated, 4_000_000, 6_000_000);
        Assert.Equal(allocated, GetStatistics().CapacityBytes);

        items.Destroy();

        Assert.Equal(0, _allocator.AllocatedBytes);
        Assert.Equal(0, _allocator.LiveCount);
        Assert.Equal(0, GetStatistics().CapacityBytes);
        Assert.Equal(allocated, GetStatistics().PeakBytes);
        Assert.Equal(before, Memory.GeneralBudget.Allocated);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenADestroyedArray_WhenAnotherTakesItsPlace_ThenTheOldItemsAreGone()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        AddItems(items, 1_000_000, 7);
        ref var far = ref items[500_000];
        items.Destroy();

        var next = ArrayDynamic.Create<int>(_allocator);
        Assert.True(next.Add(2));
        while (next.Count <= 500_000)
        {
            Assert.True(next.Add(3));
        }

        Assert.True(Unsafe.AreSame(ref far, ref next[500_000]));
        unsafe
        {
            Assert.Equal(0, Unsafe.Add(ref far, 1));
        }

        next.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4_000)]
    [InlineData(16_000)]
    [InlineData(40_000)]
    [InlineData(1_000_000)]
    public void WhenItemsAreAddedOneByOne_ThenTheArrayTakesAtMostTwiceWhatItNeeds(int byteCount)
    {
        var bytes = ArrayDynamic.Create<byte>(_allocator);

        for (var i = 0; i < byteCount; i++)
        {
            _ = bytes.Add(1);
        }

        Assert.InRange(_allocator.AllocatedBytes, byteCount, 2 * (byteCount + Memory.Cpu.PageSize));
        bytes.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Theory]
    [InlineData(40_000)]
    [InlineData(4_000_000)]
    public void GivenADestroyedArrayOfAnySize_WhenAnotherIsMade_ThenItCountsAsOnePageOfMemory(int byteCount)
    {
        var earlier = ArrayDynamic.Create<byte>(_allocator);
        AddItems(earlier, byteCount, (byte)1);
        earlier.Destroy();

        var items = ArrayDynamic.Create<byte>(_allocator);

        Assert.Equal(Memory.Cpu.PageSize, _allocator.AllocatedBytes);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenADestroyedArrayWithAnotherInItsPlace_WhenItIsUsed_ThenItIsAProblemAndTheOtherStays()
    {
        var destroyed = ArrayDynamic.Create<int>(_allocator);
        Assert.True(destroyed.Add(1));
        ref var place = ref destroyed[0];
        destroyed.Destroy();
        var items = ArrayDynamic.Create<int>(_allocator);
        Assert.True(items.Add(2));
        Assert.True(Unsafe.AreSame(ref place, ref items[0]));

        Assert.False(destroyed.IsAlive);
        Assert.Equal(0, destroyed.Count);
        Assert.False(destroyed.Add(3));
        _ = Assert.Throws<IndexOutOfRangeException>(() => destroyed[0]);
        destroyed.Clear();
        destroyed.Destroy();

        Assert.True(items.IsAlive);
        Assert.Equal([2], items.AsSpan().ToArray());
        Assert.Equal(5, FailedChecks.Count("after it was destroyed"));
        items.Destroy();
    }

    [Fact]
    public void GivenArraysOfTwoAllocators_WhenOneAllocatorIsDestroyed_ThenOnlyItsArrayEndsAndIsALeak()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Ended"u8);
        var ended = ArrayDynamic.Create<int>(allocator);
        var items = ArrayDynamic.Create<int>(_allocator);
        Assert.True(ended.Add(1));
        Assert.True(items.Add(2));

        allocator.Destroy();

        Assert.False(ended.IsAlive);
        Assert.False(ended.Add(3));
        Assert.Equal([2], items.AsSpan().ToArray());
        Assert.Contains("'Ended' was destroyed with 1 blocks", FailedChecks.Messages[0], StringComparison.Ordinal);
        Assert.Contains(nameof(ArrayDynamicTests) + ".cs", FailedChecks.Messages[0], StringComparison.Ordinal);
        Assert.Contains("after it was destroyed", FailedChecks.Messages[1], StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public void WhenArraysAreMadeAndDestroyedOnManyThreads_ThenEachHasItsItemsAndNoneIsLeft()
    {
        const int itemCount = 10_000;
        var wrongCount = 0;

        var threads = TestThreads.Start(8, thread =>
        {
            for (var round = 0; round < 100; round++)
            {
                var items = ArrayDynamic.Create<long>(_allocator);
                for (var i = 0; i < itemCount; i++)
                {
                    _ = items.Add(thread);
                }

                if (items.Count != itemCount || items.AsSpan().ContainsAnyExcept(thread))
                {
                    _ = Interlocked.Increment(ref wrongCount);
                }

                items.Destroy();
            }
        });
        TestThreads.Join(threads);

        Assert.Equal(0, wrongCount);
        Assert.Equal(0, _allocator.LiveCount);
        Assert.Equal(0, _allocator.AllocatedBytes);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenTwoThreadsDestroyTheSameArrayOrStack_ThenItIsAProblemAndItIsDestroyedOnce()
    {
        const int roundCount = 500;
        var items = default(ArrayDynamic<int>);
        var stack = default(MemoryStack);
        var round = 0;
        var other = TestThreads.Start(1, _ =>
        {
            for (var i = 1; i <= roundCount; i++)
            {
                TestThreads.WaitFor(ref round, i);
                items.Destroy();
                stack.Destroy();
                Volatile.Write(ref round, -i);
            }
        });

        for (var i = 1; i <= roundCount; i++)
        {
            var isArray = i % 2 == 0;
            items = isArray ? ArrayDynamic.Create<int>(_allocator) : default;
            stack = isArray ? default : MemoryStack.Create(_allocator);
            Volatile.Write(ref round, i);
            WaitALittle(i);
            items.Destroy();
            stack.Destroy();
            TestThreads.WaitFor(ref round, -i);
        }

        TestThreads.Join(other);

        Assert.Equal(roundCount, FailedChecks.Messages.Count);
        Assert.Equal(0, _allocator.LiveCount);
        Assert.Equal(0, _allocator.AllocatedBytes);
    }

    [Fact]
    public void GivenAnArrayInADestroyedOnesPlace_WhenALateDestroyReachesIt_ThenItIsAProblemAndItStays()
    {
        unsafe
        {
            var items = ArrayDynamic.Create<int>(_allocator);
            Assert.True(items.Add(1));
            var array = (MemoryStackArray*)Unsafe.AsPointer(ref items[0]) - 1;
            var generation = array->Generation;
            items.Destroy();
            var next = ArrayDynamic.Create<int>(_allocator);
            Assert.True(next.Add(2));
            Assert.Equal((nint)(array + 1), (nint)Unsafe.AsPointer(ref next[0]));

            ArrayFunctions.Destroy(array, generation);

            Assert.Equal([2], next.AsSpan().ToArray());
            Assert.Contains("Two threads", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
            next.Destroy();
        }
    }

    [Fact]
    public void GivenArraysThatThreadsMadeAtOnce_WhenTheirAllocatorIsDestroyed_ThenEachIsCountedAsALeak()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Leaking"u8);
        const int threadCount = 8;
        var readyCount = 0;
        var threads = TestThreads.Start(threadCount, thread =>
        {
            _ = Interlocked.Increment(ref readyCount);
            TestThreads.WaitFor(ref readyCount, threadCount);
            for (var array = 0; array < 50; array++)
            {
                _ = ArrayDynamic.Create<int>(allocator);
            }
        });
        TestThreads.Join(threads);

        allocator.Destroy();

        Assert.Contains("'Leaking' was destroyed with 400 blocks", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    private static void AddItems<T>(
        ArrayDynamic<T> items,
        int count,
        T item)
        where T : unmanaged
    {
        for (var i = 0; i < count; i++)
        {
            Assert.True(items.Add(item));
        }
    }

    private static TestMemory UseMemory(long maximumStackBytes)
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 3L << 30,
            MaximumStackBytes = maximumStackBytes
        };
        return TestMemory.Use(options);
    }

    private static void WaitALittle(int round)
    {
        for (var i = round; i > 0; i--)
        {
            _ = Volatile.Read(ref i);
        }
    }

    private static MemoryAllocatorStatistics GetStatistics()
    {
        Span<MemoryAllocatorStatistics> statistics = stackalloc MemoryAllocatorStatistics[Memory.AllocatorCount];
        var count = Memory.GetStatistics(statistics);
        var found = default(MemoryAllocatorStatistics);
        var foundCount = 0;
        for (var i = 0; i < count; i++)
        {
            if (statistics[i].Name == new StringInline("Arrays"u8))
            {
                found = statistics[i];
                foundCount++;
            }
        }

        Assert.Equal(1, foundCount);
        return found;
    }

    private void FillArray<T>(int count, T item)
        where T : unmanaged, IEquatable<T>
    {
        var items = ArrayDynamic.Create<T>(_allocator);
        AddItems(items, count, item);

        long sizeBytes = count * Unsafe.SizeOf<T>();
        Assert.InRange(_allocator.AllocatedBytes, sizeBytes, (sizeBytes * 2) + (1 << 16));
        Assert.Equal(count, items.Count);
        Assert.False(items.AsSpan().ContainsAnyExcept(item));
        items.Destroy();
    }
}
