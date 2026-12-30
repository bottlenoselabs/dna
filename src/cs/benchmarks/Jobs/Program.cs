// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.
using System.Diagnostics;
using bottlenoselabs.Dna.Benchmarks.Jobs;

const int BatchCount = 20_000;
const int WarmUpCount = 3;
const int RoundCount = 15;

var result = Memory.Initialize(new MemoryOptions());
if (result.IsError)
{
    Log.Error("The benchmarks couldn't start: {0}"u8, result.Error);
    return 1;
}

ReadOnlySpan<int> workerCounts = [0, 1, 3, 6, 9];
ReadOnlySpan<int> spinTimes = [0, 1, 10];
Span<double> nanoseconds = stackalloc double[RoundCount];
foreach (var workerCount in workerCounts)
{
    result = Jobs.Initialize(new JobsOptions { WorkerThreadCount = workerCount });
    if (result.IsError)
    {
        Log.Error("The jobs couldn't start: {0}"u8, result.Error);
        return 1;
    }

    foreach (var spinMicroseconds in spinTimes)
    {
        var job = new SpinningJob { SpinMicroseconds = spinMicroseconds };
        for (var round = -WarmUpCount; round < RoundCount; round++)
        {
            var start = Stopwatch.GetTimestamp();
            Jobs.ScheduleBatches(job, BatchCount, 1).Wait();
            var ticks = Stopwatch.GetTimestamp() - start;
            if (round >= 0)
            {
                nanoseconds[round] = ticks * 1e9 / Stopwatch.Frequency / BatchCount;
            }
        }

        nanoseconds.Sort();
        Log.Info("{0} workers, batches of {1} microseconds: {2} ns a batch, fastest {3} ns"u8, workerCount, spinMicroseconds, Math.Round(nanoseconds[RoundCount / 2], 1), Math.Round(nanoseconds[0], 1));
    }

    Jobs.Shutdown();
}

Memory.Shutdown();
return 0;
