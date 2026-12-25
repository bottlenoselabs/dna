// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialNewFar(
    int itemCount,
    int repeatCount,
    bool isReading) : IBenchmark
{
    private MemoryStack _stack;
    private ArrayDynamic<int> _under;
    private ArrayDynamic<Item> _items;

    public void Prepare()
    {
        _stack = MemoryStack.Create(Memory.Allocator);
        _under = ArrayDynamic.Create<int>(_stack);
        _ = _under.AddMany(100_000);
        _items = ArrayDynamic.Create<Item>(_stack);
        _ = Refill(_items, itemCount);
    }

    public readonly ulong Run()
    {
        var sum = 0UL;
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            sum += isReading ? ReadIndex(_items) : Refill(_items, itemCount);
        }

        return sum;
    }

    public readonly void Finish()
    {
        _items.Destroy();
        _under.Destroy();
        _stack.Destroy();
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
}
