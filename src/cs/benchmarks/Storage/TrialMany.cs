// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialMany(
    int arrayCount,
    int distance,
    int stepCount,
    bool isAdding) : IBenchmark
{
    private const int ItemCount = 16;
    private ArrayBounded<ArrayDynamic<Item>> _arrays;
    private ArrayBounded<int> _order;

    public void Prepare()
    {
        _arrays = ArrayBounded.Create<ArrayDynamic<Item>>(Memory.Allocator, arrayCount * distance);
        for (var i = 0; i < arrayCount * distance; i++)
        {
            var items = ArrayDynamic.Create<Item>(Memory.Allocator);
            for (var j = 0; j < ItemCount; j++)
            {
                _ = items.Add(new Item((ulong)j, 1));
            }

            _ = _arrays.Add(items);
        }

        _order = ArrayBounded.Create<int>(Memory.Allocator, stepCount);
        var state = 12345UL;
        for (var i = 0; i < stepCount; i++)
        {
            state = (state * 6364136223846793005UL) + 1442695040888963407UL;
            _ = _order.Add((int)((state >> 33) % (ulong)arrayCount) * distance);
        }

        _ = Run();
    }

    public readonly ulong Run()
    {
        return isAdding ? Add() : Read();
    }

    public readonly void Finish()
    {
        foreach (ref readonly var items in _arrays)
        {
            items.Destroy();
        }

        _arrays.Destroy();
        _order.Destroy();
    }

    private readonly ulong Add()
    {
        var arrays = _arrays.AsSpan();
        foreach (ref readonly var which in _order)
        {
            var items = arrays[which];
            if (items.Count >= ItemCount)
            {
                items.Clear();
            }

            _ = items.Add(new Item((ulong)which, 1));
        }

        return (ulong)arrays[0].Count;
    }

    private readonly ulong Read()
    {
        var sum = 0UL;
        var arrays = _arrays.AsSpan();
        foreach (ref readonly var which in _order)
        {
            sum += arrays[which][0].Value;
        }

        return sum;
    }
}
