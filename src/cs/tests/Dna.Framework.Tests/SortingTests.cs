// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GC))]
public sealed class SortingTests
{
    private static readonly int[] Counts = [0, 1, 2, 3, 7, 16, 100, 1000];

    [Fact]
    public void KeysAreSortedAsDotNetSortsThem()
    {
        foreach (var count in Counts)
        {
            foreach (var range in new[] { 3L, 1_000_000L })
            {
                var keys = CreateKeys(count, range);
                var expected = keys.ToArray();
                Array.Sort(expected);

                Sorting.SortByKey(keys.AsSpan(), CreateItems(keys).AsSpan());

                Assert.Equal(expected, keys);
            }
        }
    }

    [Fact]
    public void ItemsMoveWithTheirKeys()
    {
        foreach (var count in Counts)
        {
            var keys = CreateKeys(count, 50);
            var items = CreateItems(keys);

            Sorting.SortByKey(keys.AsSpan(), items.AsSpan());

            for (var i = 0; i < count; i++)
            {
                Assert.Equal(keys[i], items[i]);
            }
        }
    }

    [Fact]
    public void SortedAndReversedKeysAreSorted()
    {
        var sorted = Enumerable.Range(0, 100).Select(i => (long)i).ToArray();
        var reversed = sorted.Reverse().ToArray();

        Sorting.SortByKey(reversed.AsSpan(), CreateItems(reversed).AsSpan());
        var stillSorted = sorted.ToArray();
        Sorting.SortByKey(stillSorted.AsSpan(), CreateItems(stillSorted).AsSpan());

        Assert.Equal(sorted, reversed);
        Assert.Equal(sorted, stillSorted);
    }

    [Fact]
    public void SortingDoesNotAllocate()
    {
        var keys = CreateKeys(1000, 1_000_000);
        var items = CreateItems(keys);
        Sorting.SortByKey(keys.AsSpan(), items.AsSpan());
        keys = CreateKeys(1000, 1_000_000);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Sorting.SortByKey(keys.AsSpan(), items.AsSpan());

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static long[] CreateKeys(int count, long range)
    {
        var keys = new long[count];
        for (var i = 0; i < count; i++)
        {
            keys[i] = (long)(GetSample((ulong)i) % (ulong)range);
        }

        return keys;
    }

    private static long[] CreateItems(long[] keys)
    {
        return keys.ToArray();
    }

    private static ulong GetSample(ulong index)
    {
        var bits = (index + 1) * 0x9E3779B97F4A7C15UL;
        bits ^= bits >> 31;
        bits *= 0xBF58476D1CE4E5B9UL;
        return bits ^ (bits >> 29);
    }
}
