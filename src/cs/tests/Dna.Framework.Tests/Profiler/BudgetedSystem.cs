// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BudgetedSystem : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(1);

    public TimeSpan SpinTime { get; init; }

    public void Run(World world)
    {
        var startTicks = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(startTicks) < SpinTime)
        {
            System.Threading.Thread.SpinWait(16);
        }
    }

    public void Destroy()
    {
    }
}
