// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct ArrayReading(int itemCount, bool isSpan) : IBenchmark
{
    private ArrayDynamic<Item> _items;

    public void Prepare()
    {
        _items = ArrayDynamic.Create<Item>(Memory.Allocator, itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            _ = _items.Add(new Item((ulong)i, 1));
        }
    }

    public readonly ulong Run()
    {
        var sum = 0UL;
        if (isSpan)
        {
            foreach (ref readonly var item in _items.AsSpan())
            {
                sum += item.Key;
            }

            return sum;
        }

        for (var i = 0; i < _items.Count; i++)
        {
            sum += _items[i].Key;
        }

        return sum;
    }

    public readonly void Finish()
    {
        _items.Destroy();
    }
}
