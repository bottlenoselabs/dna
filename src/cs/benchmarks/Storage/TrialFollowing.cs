// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialFollowing(ArrayFrozen<Item> items, int stepCount) : IBenchmark
{
    public static void Run(ReadOnlySpan<byte> name, long sizeBytes)
    {
        const int itemBytes = 16;
        const int stepCount = 1_000_000;
        var itemCount = (int)(sizeBytes / itemBytes);
        var order = ArrayFrozen.Create<int>(Memory.Allocator, itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            order[i] = i;
        }

        Shuffle(order.AsSpan());
        var items = ArrayFrozen.Create<Item>(Memory.Allocator, itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            items[order[i]] = new Item((ulong)order[(i + 1) % itemCount], 1);
        }

        order.Destroy();
        BenchmarkRunner.Run(new TrialFollowing(items, stepCount), name, stepCount);
        items.Destroy();
    }

    public readonly void Prepare()
    {
    }

    public readonly ulong Run()
    {
        var at = 0UL;
        for (var step = 0; step < stepCount; step++)
        {
            at = items[(int)at].Key;
        }

        return at;
    }

    public readonly void Finish()
    {
    }

    private static void Shuffle(Span<int> order)
    {
        var state = 12345UL;
        for (var i = order.Length - 1; i > 0; i--)
        {
            state = (state * 6364136223846793005UL) + 1442695040888963407UL;
            var other = (int)((state >> 33) % (ulong)(i + 1));
            (order[i], order[other]) = (order[other], order[i]);
        }
    }
}
