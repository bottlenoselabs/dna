// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialNew(
    int itemCount,
    int repeatCount,
    int kind) : IBenchmark
{
    private ArrayDynamic<Item> _items;
    private MemoryStack _stack;

    public void Prepare()
    {
        _items = ArrayDynamic.Create<Item>(Memory.Allocator);
        _stack = MemoryStack.Create(Memory.Allocator);
        _ = Refill(_items, itemCount);
    }

    public readonly ulong Run()
    {
        var sum = 0UL;
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            sum += kind switch
            {
                0 => Refill(_items, itemCount),
                1 => Fill(_items, itemCount),
                2 => Make(_stack, itemCount),
                _ => MakeWithAdder(_stack, itemCount)
            };
        }

        return sum;
    }

    public readonly void Finish()
    {
        _items.Destroy();
        _stack.Destroy();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong Refill(ArrayDynamic<Item> items, int count)
    {
        items.Clear();
        var adder = items.BeginAdding();
        for (var i = 0; i < count; i++)
        {
            _ = adder.Add(new Item((ulong)i, 1));
        }

        adder.End();
        return items[count - 1].Key;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong Fill(ArrayDynamic<Item> items, int count)
    {
        items.Clear();
        var added = items.AddMany(count);
        for (var i = 0; i < added.Length; i++)
        {
            added[i] = new Item((ulong)i, 1);
        }

        return items[count - 1].Key;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong Make(MemoryStack stack, int count)
    {
        var items = ArrayDynamic.Create<Item>(stack);
        for (var i = 0; i < count; i++)
        {
            _ = items.Add(new Item((ulong)i, 1));
        }

        var last = items[count - 1].Key;
        items.Destroy();
        return last;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong MakeWithAdder(MemoryStack stack, int count)
    {
        var items = ArrayDynamic.Create<Item>(stack);
        var adder = items.BeginAdding();
        for (var i = 0; i < count; i++)
        {
            _ = adder.Add(new Item((ulong)i, 1));
        }

        adder.End();
        var last = items[count - 1].Key;
        items.Destroy();
        return last;
    }
}
