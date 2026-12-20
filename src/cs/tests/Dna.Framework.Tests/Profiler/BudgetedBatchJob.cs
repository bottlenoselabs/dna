// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BudgetedBatchJob : IJobBatch
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(2);

    public TimeSpan SpinTime { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var startTicks = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(startTicks) < SpinTime)
        {
            System.Threading.Thread.SpinWait(16);
        }
    }
}
