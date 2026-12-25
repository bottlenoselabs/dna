// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal readonly struct TrialNewThread(int itemCount, int repeatCount) : IBenchmark
{
    public void Prepare()
    {
    }

    public ulong Run()
    {
        var sum = 0UL;
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            sum += Make(itemCount);
        }

        return sum;
    }

    public void Finish()
    {
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong Make(int count)
    {
        var items = ArrayDynamic.Create<Item>(Memory.Stack);
        for (var i = 0; i < count; i++)
        {
            _ = items.Add(new Item((ulong)i, 1));
        }

        var key = items[count - 1].Key;
        items.Destroy();
        return key;
    }
}
