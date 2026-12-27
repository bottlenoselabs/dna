// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Runtime.Tests;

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
    public void GivenAnArrayWithAnItem_WhenMoreAreAddedThanItCanHave_ThenItIsAProblemAndNothingIsAdded()
    {
        var items = ArrayDynamic.Create<long>(_allocator);
        Assert.True(items.Add(1));

        Assert.True(items.AddMany(int.MaxValue).IsEmpty);

        Assert.Equal([1], items.AsSpan().ToArray());
        Assert.True(items.Add(2));
        Assert.Contains("couldn't grow to 2147483648 items: it holds at most 2147483647 items and at most 2147483648 bytes", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public void GivenAnArrayThatFillsItsStack_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        using var memory = UseMemory(64 * 1024);
        var items = ArrayDynamic.Create<byte>(Memory.Allocator);
        Assert.Equal(64 * 1024, items.AddMany(64 * 1024).Length);

        Assert.False(items.Add(1));

        Assert.Equal(64 * 1024, items.Count);
        Assert.Contains("at most 65536 bytes, as MemoryOptions.MaximumStackBytes says", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public unsafe void GivenAnArrayWithTheMostItemsItCanHave_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        using var memory = UseMemory(4L << 30);
        var array = MemoryStackFunctions.AddArray(Memory.Allocator.AllocateStack(default), sizeof(byte), 0, 0);
        Assert.True(MemoryStackFunctions.GrowArray(array, int.MaxValue));
        array->Count = int.MaxValue;
        var items = new ArrayDynamic<byte>(array);

        Assert.False(items.Add(1));
        var adder = items.BeginAdding();
        Assert.False(adder.Add(1));
        adder.End();

        Assert.Equal(int.MaxValue, items.Count);
        Assert.Equal(2, FailedChecks.Messages.Count(static message => message.Contains("couldn't grow to 2147483648 items", StringComparison.Ordinal)));
        items.Destroy();
    }

    [Fact]
    public void GivenArrays_WhenMoreIsAddedToEachThanFitsOnItsStack_ThenItIsAProblemAndEachKeepsItsItem()
    {
        const int itemCountOf2Gigabytes = 1 << 28;
        var arrays = new ArrayDynamic<long>[8];
        for (var i = 0; i < arrays.Length; i++)
        {
            arrays[i] = ArrayDynamic.Create<long>(_allocator);
            Assert.True(arrays[i].Add(i));
        }

        foreach (var items in arrays)
        {
            Assert.True(items.AddMany(itemCountOf2Gigabytes).IsEmpty);
        }

        Assert.Equal(arrays.Length, FailedChecks.Messages.Count);
        for (var i = 0; i < arrays.Length; i++)
        {
            Assert.Equal([i], arrays[i].AsSpan().ToArray());
            arrays[i].Destroy();
        }
    }

    [Fact]
    public void GivenALargeArray_WhenItGrows_ThenItTakesAMegabyteMore()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        Assert.Equal(1_000_000, items.AddMany(1_000_000).Length);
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
        FillArrays<byte>(200_000, 7);
        FillArrays(10_000, (1L, 2L, 3L, 4L, 5L));

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAClearedArray_WhenManyItemsAreAddedAtOnce_ThenTheyAreZeroAndCanChange()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        for (var i = 0; i < 10; i++)
        {
            Assert.True(items.Add(7));
        }

        items.Clear();
        Assert.True(items.Add(1));

        var added = items.AddMany(3);

        Assert.Equal([0, 0, 0], added.ToArray());
        added[2] = 4;
        Assert.True(items.Add(5));
        Assert.Equal([1, 0, 0, 4, 5], items.AsSpan().ToArray());
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayWithItems_WhenZeroItemsAreAdded_ThenItIsNotAProblemAndTheCountStays()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        Assert.Equal(5, items.AddMany(5).Length);

        Assert.True(items.AddMany(0).IsEmpty);

        Assert.Equal(5, items.Count);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayWithItems_WhenANegativeCountIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        var items = ArrayDynamic.Create<int>(_allocator);
        Assert.Equal(5, items.AddMany(5).Length);

        Assert.True(items.AddMany(-1).IsEmpty);

        Assert.Equal(5, items.Count);
        Assert.Contains("asked to add -1 items", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public void GivenALargeArray_WhenItIsDestroyed_ThenItGivesItsMemoryBack()
    {
        var before = Memory.GeneralBudget.Allocated;
        var items = ArrayDynamic.Create<int>(_allocator);
        items.AddMany(1_000_000).Fill(7);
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
        items.AddMany(1_000_000).Fill(7);
        ref var far = ref items[500_000];
        items.Destroy();

        var next = ArrayDynamic.Create<int>(_allocator);
        Assert.True(next.Add(2));
        while (next.Count <= 500_000)
        {
            Assert.True(next.Add(3));
        }

        Assert.True(Unsafe.AreSame(ref far, ref next[500_000]));
        Assert.Equal(0, Unsafe.Add(ref far, 1));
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
        Assert.Equal(byteCount, earlier.AddMany(byteCount).Length);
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
        Assert.Equal(5, FailedChecks.Messages.Count(static message => message.Contains("after it was destroyed", StringComparison.Ordinal)));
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

        _ = Parallel.For(0, 8, thread =>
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
        var other = new System.Threading.Thread(() =>
        {
            for (var i = 1; i <= roundCount; i++)
            {
                WaitFor(ref round, i);
                items.Destroy();
                stack.Destroy();
                Volatile.Write(ref round, -i);
            }
        });
        other.Start();

        for (var i = 1; i <= roundCount; i++)
        {
            var isArray = i % 2 == 0;
            items = isArray ? ArrayDynamic.Create<int>(_allocator) : default;
            stack = isArray ? default : MemoryStack.Create(_allocator);
            Volatile.Write(ref round, i);
            WaitALittle(i);
            items.Destroy();
            stack.Destroy();
            WaitFor(ref round, -i);
        }

        other.Join();

        Assert.Equal(roundCount, FailedChecks.Messages.Count);
        Assert.Equal(0, _allocator.LiveCount);
        Assert.Equal(0, _allocator.AllocatedBytes);
    }

    [Fact]
    public unsafe void GivenAnArrayInADestroyedOnesPlace_WhenALateDestroyReachesIt_ThenItIsAProblemAndItStays()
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

    [Fact]
    public void GivenArraysThatThreadsMadeAtOnce_WhenTheirAllocatorIsDestroyed_ThenEachIsCountedAsALeak()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Leaking"u8);
        var threads = new System.Threading.Thread[8];
        using var start = new Barrier(threads.Length);
        for (var i = 0; i < threads.Length; i++)
        {
            threads[i] = new System.Threading.Thread(() =>
            {
                start.SignalAndWait();
                for (var array = 0; array < 50; array++)
                {
                    _ = ArrayDynamic.Create<int>(allocator);
                }
            });
            threads[i].Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        allocator.Destroy();

        Assert.Contains("'Leaking' was destroyed with 400 blocks", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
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

    private static void WaitFor(ref int round, int expected)
    {
        while (Volatile.Read(ref round) != expected)
        {
            System.Threading.Thread.SpinWait(1);
        }
    }

    private static void WaitALittle(int round)
    {
        const int longest = 200;
        for (var i = round % longest; i > 0; i--)
        {
            _ = Volatile.Read(ref i);
        }
    }

    private static MemoryAllocatorStatistics GetStatistics()
    {
        var statistics = new MemoryAllocatorStatistics[Memory.AllocatorCount];
        var count = Memory.GetStatistics(statistics);
        return statistics.Take(count).Single(static allocator => allocator.Name == new StringInline("Arrays"u8));
    }

    private void FillArrays<T>(int count, T item)
        where T : unmanaged, IEquatable<T>
    {
        var added = ArrayDynamic.Create<T>(_allocator);
        var adder = added.BeginAdding();
        for (var i = 0; i < count; i++)
        {
            _ = adder.Add(item);
        }

        adder.End();
        long sizeBytes = count * Unsafe.SizeOf<T>();
        Assert.InRange(_allocator.AllocatedBytes, sizeBytes, (sizeBytes * 2) + (1 << 16));

        var items = ArrayDynamic.Create<T>(_allocator);
        for (var i = 0; i < count; i++)
        {
            _ = items.Add(item);
        }

        Assert.Equal(count, items.Count);
        Assert.False(items.AsSpan().ContainsAnyExcept(item));
        Assert.True(items.AsSpan().SequenceEqual(added.AsSpan()));
        items.Destroy();
        added.Destroy();
    }
}
