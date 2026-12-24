// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class BenchmarkRunner
{
    private const int WarmUpCount = 5;
    private const int RoundCount = 21;

    public static void Run<T>(
        T benchmark,
        ReadOnlySpan<byte> name,
        int itemCount)
        where T : struct, IBenchmark
    {
        Span<double> nanoseconds = stackalloc double[RoundCount];
        var sum = 0UL;
        for (var round = -WarmUpCount; round < RoundCount; round++)
        {
            benchmark.Prepare();
            var start = Stopwatch.GetTimestamp();
            sum = benchmark.Run();
            var ticks = Stopwatch.GetTimestamp() - start;
            benchmark.Finish();
            if (round >= 0)
            {
                nanoseconds[round] = ticks * 1e9 / Stopwatch.Frequency / itemCount;
            }
        }

        nanoseconds.Sort();
        var fastest = Math.Round(nanoseconds[0], 3);
        var middle = Math.Round(nanoseconds[RoundCount / 2], 3);
        Log.Info("{0}: {1} ns, fastest {2} ns, sum {3}"u8, name, middle, fastest, (long)(sum % 1000000007));
    }
}
