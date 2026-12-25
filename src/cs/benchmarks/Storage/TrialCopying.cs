// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialCopying(
    int itemCount,
    int repeatCount,
    int itemsBetween) : IBenchmark
{
    private ArrayDynamic<Item> _first;
    private ArrayDynamic<Item> _next;

    public void Prepare()
    {
        _first = ArrayDynamic.Create<Item>(Memory.Allocator);
        _next = ArrayDynamic.Create<Item>(Memory.Allocator);
        for (var i = 0; i < itemCount + itemsBetween; i++)
        {
            _ = _first.Add(new Item((ulong)i, 1));
            _ = _next.Add(default);
        }

        _ = Run();
    }

    public readonly ulong Run()
    {
        var first = _first.AsSpan()[..itemCount];
        var next = _next.AsSpan().Slice(itemsBetween, itemCount);
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            Copy(first, next);
            Copy(next, first);
        }

        return first[0].Key;
    }

    public readonly void Finish()
    {
        _next.Destroy();
        _first.Destroy();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Copy(ReadOnlySpan<Item> from, Span<Item> to)
    {
        for (var i = 0; i < from.Length; i++)
        {
            to[i] = new Item(from[i].Key + 1, from[i].Value);
        }
    }
}
