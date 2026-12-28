// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Runtime.Tests;

internal readonly struct SleeperJob : IJob
{
    public int* IsStarted { get; init; }

    public int* IsOtherAsleep { get; init; }

    public JobsState* State { get; init; }

    public void Execute()
    {
        var startTicks = Stopwatch.GetTimestamp();
        unsafe
        {
            Volatile.Write(ref *IsStarted, 1);
            while (Volatile.Read(ref State->SleepingOwnStackCount) == 0 && Stopwatch.GetElapsedTime(startTicks) < TimeSpan.FromSeconds(5))
            {
                Thread.Sleep(1);
            }

            *IsOtherAsleep = Volatile.Read(ref State->SleepingOwnStackCount);
        }
    }
}
