// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct ArrayRefilling(int itemCount) : IBenchmark
{
    private ArrayDynamic<Item> _items;

    public void Prepare()
    {
        _items = ArrayDynamic.Create<Item>(Memory.Allocator, itemCount);
        _ = Run();
    }

    public readonly ulong Run()
    {
        _items.Clear();
        for (var i = 0; i < itemCount; i++)
        {
            _ = _items.Add(new Item((ulong)i, 1));
        }

        return _items[itemCount - 1].Key;
    }

    public readonly void Finish()
    {
        _items.Destroy();
    }
}
