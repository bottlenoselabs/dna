// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class TrialArrayPausing
{
    private const int RoundCount = 21;

    public static void Run(ReadOnlySpan<byte> name, int count)
    {
        Span<double> longest = stackalloc double[RoundCount];
        for (var round = 0; round < RoundCount; round++)
        {
            var items = ArrayDynamic.Create<Item>(Memory.Allocator);
            var most = 0L;
            var before = Stopwatch.GetTimestamp();
            for (var i = 0; i < count; i++)
            {
                _ = items.Add(new Item((ulong)i, 1));
                var after = Stopwatch.GetTimestamp();
                if (after - before > most)
                {
                    most = after - before;
                }

                before = after;
            }

            items.Destroy();
            longest[round] = most * 1e9 / Stopwatch.Frequency;
        }

        longest.Sort();
        Log.Info("{0}: {1} ns, fastest {2} ns, sum {3}"u8, name, Math.Round(longest[RoundCount / 2], 2), Math.Round(longest[0], 2), 0L);
    }
}
