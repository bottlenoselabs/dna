// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialSteps(
    int arrayCount,
    int itemCount,
    int repeatCount,
    bool isDynamic,
    int itemsBetweenStarts) : IBenchmark
{
    private ArrayBounded<ArrayBounded<float>> _bounded;
    private ArrayBounded<ArrayDynamic<float>> _dynamic;

    public void Prepare()
    {
        var wholeCount = itemCount + (arrayCount * itemsBetweenStarts);
        _bounded = ArrayBounded.Create<ArrayBounded<float>>(Memory.Allocator, arrayCount);
        _dynamic = ArrayBounded.Create<ArrayDynamic<float>>(Memory.Allocator, arrayCount);
        for (var i = 0; i < arrayCount; i++)
        {
            if (isDynamic)
            {
                var items = ArrayDynamic.Create<float>(Memory.Allocator);
                for (var j = 0; j < wholeCount; j++)
                {
                    _ = items.Add(j);
                }

                _ = _dynamic.Add(items);
            }
            else
            {
                var items = ArrayBounded.Create<float>(Memory.Allocator, wholeCount);
                for (var j = 0; j < wholeCount; j++)
                {
                    _ = items.Add(j);
                }

                _ = _bounded.Add(items);
            }
        }

        _ = Run();
    }

    public readonly ulong Run()
    {
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            if (arrayCount == 6)
            {
                TrialStepping.StepSix(Get(0), Get(1), Get(2), Get(3), Get(4), Get(5));
            }
            else
            {
                TrialStepping.StepTwelve(Get(0), Get(1), Get(2), Get(3), Get(4), Get(5), Get(6), Get(7), Get(8), Get(9), Get(10), Get(11));
            }
        }

        return (ulong)Get(0)[1];
    }

    public readonly void Finish()
    {
        foreach (ref readonly var items in _bounded)
        {
            items.Destroy();
        }

        foreach (ref readonly var items in _dynamic)
        {
            items.Destroy();
        }

        _bounded.Destroy();
        _dynamic.Destroy();
    }

    private readonly Span<float> Get(int index)
    {
        var items = isDynamic ? _dynamic[index].AsSpan() : _bounded[index].AsSpan();
        return items.Slice(index * itemsBetweenStarts, itemCount);
    }
}
