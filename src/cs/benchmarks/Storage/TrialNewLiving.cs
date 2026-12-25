// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialNewLiving(
    MemoryStack stack,
    int itemCount,
    bool isReading) : IBenchmark
{
    private ArrayDynamic<Item> _items;
    private ArrayBounded<int> _order;

    public void Prepare()
    {
        _items = ArrayDynamic.Create<Item>(stack);
        _order = ArrayBounded.Create<int>(Memory.Allocator, itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            _ = _items.Add(new Item((ulong)i, 1));
            _ = _order.Add(i);
        }

        var state = 12345UL;
        var order = _order.AsSpan();
        for (var i = itemCount - 1; i > 0; i--)
        {
            state = (state * 6364136223846793005UL) + 1442695040888963407UL;
            var other = (int)((state >> 33) % (ulong)(i + 1));
            (order[i], order[other]) = (order[other], order[i]);
        }
    }

    public readonly ulong Run()
    {
        return isReading ? Read() : Refill();
    }

    public readonly void Finish()
    {
        _items.Destroy();
        _order.Destroy();
    }

    private readonly ulong Read()
    {
        var sum = 0UL;
        foreach (ref readonly var index in _order)
        {
            sum += _items[index].Key;
        }

        return sum;
    }

    private readonly ulong Refill()
    {
        _items.Clear();
        for (var i = 0; i < itemCount; i++)
        {
            _ = _items.Add(new Item((ulong)i, 1));
        }

        return _items[itemCount - 1].Key;
    }
}
