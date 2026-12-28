// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Benchmarks.Jobs;

internal readonly struct SpinningJob : IJobBatch
{
    public int SpinMicroseconds { get; init; }

    public void Execute(
        int start,
        int end)
    {
        if (SpinMicroseconds == 0)
        {
            return;
        }

        var startTicks = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(startTicks).TotalMicroseconds < SpinMicroseconds)
        {
        }
    }
}
