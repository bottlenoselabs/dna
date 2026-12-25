// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialSmall(
    int itemCount,
    int repeatCount,
    int kind) : IBenchmark
{
    private ArrayDynamic<Item> _items;

    public void Prepare()
    {
        _items = ArrayDynamic.Create<Item>(Memory.Allocator);
        for (var i = 0; i < itemCount; i++)
        {
            _ = _items.Add(new Item((ulong)i, 1));
        }
    }

    public readonly ulong Run()
    {
        var sum = 0UL;
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            sum += kind switch
            {
                0 => Refill(_items, itemCount),
                1 => ReadIndex(_items),
                2 => ReadSpan(_items),
                _ => Make(itemCount)
            };
        }

        return sum;
    }

    public readonly void Finish()
    {
        _items.Destroy();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong Refill(ArrayDynamic<Item> items, int count)
    {
        items.Clear();
        for (var i = 0; i < count; i++)
        {
            _ = items.Add(new Item((ulong)i, 1));
        }

        return items[count - 1].Key;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong ReadIndex(ArrayDynamic<Item> items)
    {
        var sum = 0UL;
        for (var i = 0; i < items.Count; i++)
        {
            sum += items[i].Key;
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong ReadSpan(ArrayDynamic<Item> items)
    {
        var sum = 0UL;
        foreach (ref readonly var item in items.AsSpan())
        {
            sum += item.Key;
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong Make(int count)
    {
        var items = ArrayDynamic.Create<Item>(Memory.Allocator);
        var last = Refill(items, count);
        items.Destroy();
        return last;
    }
}
