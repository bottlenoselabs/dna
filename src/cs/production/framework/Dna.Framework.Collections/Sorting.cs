// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Sorting
{
    private const int DigitCount = 8;
    private const int BitsPerDigit = 8;
    private const int ValuesPerDigit = 256;

    public static void SortByKey<T>(
        Span<ulong> keys,
        Span<T> items)
        where T : unmanaged
    {
        if (keys.Length != items.Length)
        {
            Checks.Fail("{0} keys can't sort {1} items: there needs to be one key for each item."u8, keys.Length, items.Length);
            return;
        }

        var count = keys.Length;
        for (var root = (count / 2) - 1; root >= 0; root--)
        {
            SiftDown(keys, items, root, count);
        }

        for (var end = count - 1; end > 0; end--)
        {
            Swap(keys, items, 0, end);
            SiftDown(keys, items, 0, end);
        }
    }

    public static void SortByKey<T>(
        Span<ulong> keys,
        Span<T> items,
        Span<ulong> keysScratch,
        Span<T> itemsScratch)
        where T : unmanaged
    {
        var count = keys.Length;
        if (count != items.Length)
        {
            Checks.Fail("{0} keys can't sort {1} items: there needs to be one key for each item."u8, count, items.Length);
            return;
        }

        if (keysScratch.Length < count || itemsScratch.Length < count)
        {
            Checks.Fail("{0} keys can't be sorted with scratch memory for {1} keys and {2} items: it needs room for all of them."u8, count, keysScratch.Length, itemsScratch.Length);
            return;
        }

        if (count == 0)
        {
            return;
        }

        keysScratch = keysScratch[..count];
        itemsScratch = itemsScratch[..count];
        Span<int> countsOfDigits = stackalloc int[DigitCount * ValuesPerDigit];
        countsOfDigits.Clear();
        foreach (var key in keys)
        {
            for (var digit = 0; digit < DigitCount; digit++)
            {
                countsOfDigits[(digit * ValuesPerDigit) + GetDigit(key, digit)]++;
            }
        }

        var isInScratch = false;
        for (var digit = 0; digit < DigitCount; digit++)
        {
            var counts = countsOfDigits.Slice(digit * ValuesPerDigit, ValuesPerDigit);
            var isSameInEveryKey = counts[GetDigit(keys[0], digit)] == count;
            if (isSameInEveryKey)
            {
                continue;
            }

            TurnCountsIntoStarts(counts);
            if (isInScratch)
            {
                MoveByDigit(keysScratch, itemsScratch, keys, items, counts, digit);
            }
            else
            {
                MoveByDigit(keys, items, keysScratch, itemsScratch, counts, digit);
            }

            isInScratch = !isInScratch;
        }

        if (isInScratch)
        {
            keysScratch.CopyTo(keys);
            itemsScratch.CopyTo(items);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetDigit(ulong key, int digit)
    {
        return (int)((key >> (digit * BitsPerDigit)) % ValuesPerDigit);
    }

    private static void TurnCountsIntoStarts(Span<int> counts)
    {
        var start = 0;
        for (var value = 0; value < counts.Length; value++)
        {
            var count = counts[value];
            counts[value] = start;
            start += count;
        }
    }

    private static void MoveByDigit<T>(
        ReadOnlySpan<ulong> keys,
        ReadOnlySpan<T> items,
        Span<ulong> sortedKeys,
        Span<T> sortedItems,
        Span<int> starts,
        int digit)
        where T : unmanaged
    {
        for (var i = 0; i < keys.Length; i++)
        {
            var key = keys[i];
            ref var next = ref starts[GetDigit(key, digit)];
            sortedKeys[next] = key;
            sortedItems[next] = items[i];
            next++;
        }
    }

    private static void SiftDown<T>(
        Span<ulong> keys,
        Span<T> items,
        int root,
        int count)
        where T : unmanaged
    {
        while (true)
        {
            var child = (2 * root) + 1;
            if (child >= count)
            {
                return;
            }

            if (child + 1 < count && keys[child + 1] > keys[child])
            {
                child++;
            }

            if (keys[root] >= keys[child])
            {
                return;
            }

            Swap(keys, items, root, child);
            root = child;
        }
    }

    private static void Swap<T>(
        Span<ulong> keys,
        Span<T> items,
        int first,
        int second)
        where T : unmanaged
    {
        (keys[first], keys[second]) = (keys[second], keys[first]);
        (items[first], items[second]) = (items[second], items[first]);
    }
}
