// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class SortingTests
{
    private static readonly int[] Counts = [0, 1, 2, 3, 7, 16, 100, 1000];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenKeysAreSorted_ThenTheyAreAsDotNetSortsThem(bool hasScratch)
    {
        foreach (var count in Counts)
        {
            foreach (var range in new[] { 3UL, 1_000_000UL, ulong.MaxValue })
            {
                var keys = CreateKeys(count, range);
                ulong[] expected = [.. keys];
                expected.AsSpan().Sort(Comparer<ulong>.Default);

                Sort(keys, CreateItems(keys), hasScratch);

                Assert.Equal(expected, keys);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenKeysAreSorted_ThenTheirItemsMoveWithThem(bool hasScratch)
    {
        foreach (var count in Counts)
        {
            var keys = CreateKeys(count, 50);
            var items = CreateItems(keys);

            Sort(keys, items, hasScratch);

            for (var i = 0; i < count; i++)
            {
                Assert.Equal(keys[i], items[i]);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenReversedKeys_WhenTheyAreSorted_ThenTheyAreInOrder(bool hasScratch)
    {
        var sorted = CreateSortedKeys();
        ulong[] reversed = [.. sorted];
        reversed.AsSpan().Reverse();

        Sort(reversed, CreateItems(reversed), hasScratch);

        Assert.Equal(sorted, reversed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenSortedKeys_WhenTheyAreSorted_ThenTheyStayInOrder(bool hasScratch)
    {
        var sorted = CreateSortedKeys();
        ulong[] stillSorted = [.. sorted];

        Sort(stillSorted, CreateItems(stillSorted), hasScratch);

        Assert.Equal(sorted, stillSorted);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenKeysWithTheirTopBitSet_WhenKeysAreSorted_ThenTheyAreTheLargest(bool hasScratch)
    {
        ulong[] keys = [ulong.MaxValue, 1, 1UL << 63, 0];

        Sort(keys, CreateItems(keys), hasScratch);

        Assert.Equal([0UL, 1UL, 1UL << 63, ulong.MaxValue], keys);
    }

    [Fact]
    public void WhenKeysAreSorted_ThenNoGarbageIsMade()
    {
        var keys = CreateKeys(1000, 1_000_000);
        var items = CreateItems(keys);
        var keysScratch = new ulong[keys.Length];
        var itemsScratch = new ulong[keys.Length];
        Sorting.SortByKey(keys.AsSpan(), items.AsSpan());
        Sorting.SortByKey(keys.AsSpan(), items.AsSpan(), keysScratch.AsSpan(), itemsScratch.AsSpan());
        keys = CreateKeys(1000, 1_000_000);
        var otherKeys = CreateKeys(1000, 1_000_000);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Sorting.SortByKey(keys.AsSpan(), items.AsSpan());
        Sorting.SortByKey(otherKeys.AsSpan(), items.AsSpan(), keysScratch.AsSpan(), itemsScratch.AsSpan());

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void GivenScratchMemory_WhenItemsWithTheSameKeyAreSorted_ThenTheyStayInOrder()
    {
        foreach (var count in Counts)
        {
            var keys = CreateKeys(count, 5);
            var places = new int[count];
            for (var i = 0; i < count; i++)
            {
                places[i] = i;
            }

            Sorting.SortByKey(keys.AsSpan(), places.AsSpan(), new ulong[count], new int[count]);

            for (var i = 1; i < count; i++)
            {
                Assert.True(keys[i - 1] < keys[i] || places[i - 1] < places[i]);
            }
        }
    }

    [Theory]
    [InlineData(0xFFUL)]
    [InlineData(0xFFFFUL)]
    [InlineData(0xFF00FFUL)]
    [InlineData(0xFF00_0000_0000_00FFUL)]
    [InlineData(0x00FF_FFFF_0000_0000UL)]
    public void GivenScratchMemory_WhenKeysThatDifferInSomeBytesAreSorted_ThenTheyAreInOrder(ulong differing)
    {
        const ulong same = 0x1234_5678_9ABC_DEF0UL;
        var keys = CreateKeys(1000, ulong.MaxValue);
        for (var i = 0; i < keys.Length; i++)
        {
            keys[i] = (keys[i] & differing) | (same & ~differing);
        }

        ulong[] expected = [.. keys];
        expected.AsSpan().Sort(Comparer<ulong>.Default);

        Sort(keys, CreateItems(keys), hasScratch: true);

        Assert.Equal(expected, keys);
    }

    [Fact]
    public void GivenScratchMemoryLargerThanNeeded_WhenKeysAreSorted_ThenTheyAreInOrder()
    {
        var keys = CreateKeys(100, 1_000_000);
        var items = CreateItems(keys);
        ulong[] expected = [.. keys];
        expected.AsSpan().Sort(Comparer<ulong>.Default);

        Sorting.SortByKey(keys.AsSpan(), items.AsSpan(), new ulong[150], new ulong[120]);

        Assert.Equal(expected, keys);
        Assert.Equal(expected, items);
    }

    [Fact]
    public void GivenScratchMemoryThatIsTooSmall_WhenKeysAreSorted_ThenACheckFailsAndTheyDoNotMove()
    {
        FailedChecks.Capture();
        ulong[] keys = [3, 1, 2];
        ulong[] items = [3, 1, 2];

        Sorting.SortByKey(keys.AsSpan(), items.AsSpan(), new ulong[2], new ulong[3]);
        Sorting.SortByKey(keys.AsSpan(), items.AsSpan(), new ulong[3], new ulong[2]);

        var messageCount = FailedChecks.Messages.Count;
        FailedChecks.Release();
        Assert.Equal(2, messageCount);
        Assert.Equal([3UL, 1UL, 2UL], keys);
    }

    private static void Sort(
        ulong[] keys,
        ulong[] items,
        bool hasScratch)
    {
        if (hasScratch)
        {
            Sorting.SortByKey(keys.AsSpan(), items.AsSpan(), new ulong[keys.Length], new ulong[items.Length]);
        }
        else
        {
            Sorting.SortByKey(keys.AsSpan(), items.AsSpan());
        }
    }

    private static ulong[] CreateKeys(int count, ulong range)
    {
        var keys = new ulong[count];
        for (var i = 0; i < count; i++)
        {
            keys[i] = GetSample((ulong)i) % range;
        }

        return keys;
    }

    private static ulong[] CreateSortedKeys()
    {
        var keys = new ulong[100];
        for (var i = 0; i < keys.Length; i++)
        {
            keys[i] = (ulong)i;
        }

        return keys;
    }

    private static ulong[] CreateItems(ulong[] keys)
    {
        return [.. keys];
    }

    private static ulong GetSample(ulong index)
    {
        var bits = (index + 1) * 0x9E3779B97F4A7C15UL;
        bits ^= bits >> 31;
        bits *= 0xBF58476D1CE4E5B9UL;
        return bits ^ (bits >> 29);
    }
}
