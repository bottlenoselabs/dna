// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class TrialMaking
{
    public static void Run(ReadOnlySpan<byte> name, int count)
    {
        var arrays = ArrayBounded.Create<ArrayDynamic<Item>>(Memory.Allocator, count);
        var before = Stopwatch.GetTimestamp();
        for (var i = 0; i < count; i++)
        {
            var items = ArrayDynamic.Create<Item>(Memory.Allocator);
            _ = items.Add(new Item((ulong)i, 1));
            _ = arrays.Add(items);
        }

        var nanoseconds = Stopwatch.GetElapsedTime(before).TotalNanoseconds / count;
        foreach (ref readonly var items in arrays)
        {
            items.Destroy();
        }

        arrays.Destroy();
        Log.Info("{0}: {1} ns"u8, name, Math.Round(nanoseconds, 2));
    }
}
