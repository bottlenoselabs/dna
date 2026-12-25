// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialWide(
    int itemCount,
    int pickCount,
    bool isDynamic) : IBenchmark
{
    private ArrayDynamic<TrialWideItem> _dynamic;
    private ArrayBounded<TrialWideItem> _bounded;
    private ArrayBounded<int> _order;

    public void Prepare()
    {
        _dynamic = ArrayDynamic.Create<TrialWideItem>(Memory.Allocator);
        _bounded = ArrayBounded.Create<TrialWideItem>(Memory.Allocator, itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            var item = new TrialWideItem
            {
                A = (ulong)i,
                H = 1
            };
            _ = isDynamic ? _dynamic.Add(item) : _bounded.Add(item);
        }

        _order = ArrayBounded.Create<int>(Memory.Allocator, pickCount);
        var state = 12345UL;
        for (var i = 0; i < pickCount; i++)
        {
            state = (state * 6364136223846793005UL) + 1442695040888963407UL;
            _ = _order.Add((int)((state >> 33) % (ulong)itemCount));
        }

        _ = Run();
    }

    public readonly ulong Run()
    {
        var sum = 0UL;
        var items = isDynamic ? _dynamic.AsSpan() : _bounded.AsSpan();
        foreach (ref readonly var which in _order)
        {
            ref readonly var item = ref items[which];
            sum += item.A + item.H;
        }

        return sum;
    }

    public readonly void Finish()
    {
        _dynamic.Destroy();
        _bounded.Destroy();
        _order.Destroy();
    }
}
