// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class TrialEntityPausing
{
    private const int RoundCount = 21;

    public static void Run(ReadOnlySpan<byte> name, int count)
    {
        Span<double> longest = stackalloc double[RoundCount];
        var kind = default(EntityKind).With<Position>().With<Velocity>().With<Health>();
        for (var round = 0; round < RoundCount; round++)
        {
            var world = World.Create("Benchmark"u8);
            var most = 0L;
            var before = Stopwatch.GetTimestamp();
            for (var i = 0; i < count; i++)
            {
                _ = world.CreateEntity(kind);
                var after = Stopwatch.GetTimestamp();
                if (after - before > most)
                {
                    most = after - before;
                }

                before = after;
            }

            world.Destroy();
            longest[round] = most * 1e9 / Stopwatch.Frequency;
        }

        longest.Sort();
        Log.Info("{0}: {1} ns, fastest {2} ns, sum {3}"u8, name, Math.Round(longest[RoundCount / 2], 2), Math.Round(longest[0], 2), 0L);
    }
}
