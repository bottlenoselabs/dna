// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct PlainAdding(int itemCount) : IBenchmark
{
    private MemoryBlock _items;

    public void Prepare()
    {
        _items = Memory.Allocator.Allocate<Item>(itemCount);
        _items.Bytes.Fill(1);
    }

    public readonly ulong Run()
    {
        var items = _items.AsSpan<Item>();
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = new Item((ulong)i, 1);
        }

        return items[^1].Key;
    }

    public readonly void Finish()
    {
        Memory.Allocator.Free(_items);
    }
}
