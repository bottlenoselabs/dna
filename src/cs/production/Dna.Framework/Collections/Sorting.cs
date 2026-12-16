// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class Sorting
{
    public static void SortByKey<T>(
        Span<long> keys,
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

    private static void SiftDown<T>(
        Span<long> keys,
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
        Span<long> keys,
        Span<T> items,
        int first,
        int second)
        where T : unmanaged
    {
        (keys[first], keys[second]) = (keys[second], keys[first]);
        (items[first], items[second]) = (items[second], items[first]);
    }
}
