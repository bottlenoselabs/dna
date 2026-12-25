// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct ArrayAdding(
    int arrayCount,
    int itemCount,
    bool isOnSharedStack) : IBenchmark
{
    private MemoryStack _stack;

    public void Prepare()
    {
        _stack = MemoryStack.Create(Memory.Allocator);
    }

    public readonly ulong Run()
    {
        var sum = 0UL;
        for (var array = 0; array < arrayCount; array++)
        {
            var items = isOnSharedStack ? ArrayDynamic.Create<Item>(_stack) : ArrayDynamic.Create<Item>(Memory.Allocator);
            for (var i = 0; i < itemCount; i++)
            {
                _ = items.Add(new Item((ulong)i, 1));
            }

            sum += items[itemCount - 1].Key;
            items.Destroy();
        }

        return sum;
    }

    public readonly void Finish()
    {
        _stack.Destroy();
    }
}
