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
    public void AnArrayNeverMovesItsItems()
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
    public void AnItemIsInsertedAnywhere()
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
    public void AnArrayThatCantGrowKeepsItsItems()
    {
        var items = ArrayDynamic.Create<long>(_allocator);
        Assert.True(items.Add(1));

        Assert.False(items.Reserve(int.MaxValue));

        Assert.Equal([1], items.AsSpan().ToArray());
        Assert.True(items.Add(2));
        Assert.Contains("of 1 items couldn't grow to 2147483647: it gets at most 2048 MB", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public void AnArrayNeverGrowsIntoTheNext()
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
            Assert.False(items.Reserve(itemCountOf2Gigabytes));
        }

        Assert.Equal(arrays.Length, FailedChecks.Messages.Count);
        for (var i = 0; i < arrays.Length; i++)
        {
            Assert.Equal([i], arrays[i].AsSpan().ToArray());
            arrays[i].Destroy();
        }
    }

    [Fact]
    public void AnArrayGrowsToTheEndOfItsRange()
    {
        const int largestCapacity = int.MaxValue - 63;
        var items = ArrayDynamic.Create<byte>(_allocator, largestCapacity - 500_000);

        Assert.True(items.Reserve(largestCapacity));
        Assert.False(items.Reserve(largestCapacity + 1));

        Assert.Equal(largestCapacity, items.Capacity);
        items.Destroy();
    }

    [Fact]
    public void ALargeArrayGrowsByAMegabyte()
    {
        var items = ArrayDynamic.Create<int>(_allocator, 1_000_000);
        var before = _allocator.AllocatedBytes;

        Assert.True(items.Reserve(items.Capacity + 1));

        Assert.Equal(1 << 20, _allocator.AllocatedBytes - before);
        items.Destroy();
    }

    [Fact]
    public void ADestroyedArrayGivesItsMemoryBack()
    {
        var before = Memory.GeneralBudget.Allocated;
        var items = ArrayDynamic.Create<int>(_allocator, 1_000_000);
        Assert.True(items.Add(1));
        ref var far = ref Unsafe.Add(ref items[0], 500_000);
        far = 7;
        Assert.InRange(_allocator.AllocatedBytes, 4_000_000, 6_000_000);
        Assert.Equal(_allocator.AllocatedBytes, GetCapacityBytes());

        items.Destroy();

        Assert.Equal(0, _allocator.AllocatedBytes);
        Assert.Equal(0, _allocator.LiveCount);
        Assert.Equal(0, GetCapacityBytes());
        Assert.Equal(before, Memory.GeneralBudget.Allocated);

        var next = ArrayDynamic.Create<int>(_allocator);
        Assert.True(next.Add(2));
        Assert.InRange(_allocator.AllocatedBytes, 1, 65_536);
        Assert.True(next.Reserve(1_000_000));
        Assert.True(Unsafe.AreSame(ref far, ref Unsafe.Add(ref next[0], 500_000)));
        Assert.Equal(0, far);
        next.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void ADestroyedArrayDoesntReachTheOneInItsPlace()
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
    public void AnArrayEndsWithItsAllocatorAndNoOther()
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
    public void ThreadsMakeAndDestroyArraysOfTheirOwn()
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
    public void EveryArrayThatThreadsLeakIsReported()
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

    private static long GetCapacityBytes()
    {
        var statistics = new MemoryAllocatorStatistics[Memory.AllocatorCount];
        var count = Memory.GetStatistics(statistics);
        return statistics.Take(count).Single(static allocator => allocator.Name == new StringInline("Arrays"u8)).CapacityBytes;
    }
}
