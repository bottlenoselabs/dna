// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct OverBudgetGame : IGame
{
    private static readonly TimeSpan SpinTime = TimeSpan.FromMilliseconds(1);

    public static int Run()
    {
        while (Game.BeginFrame(out var frame))
        {
            Profiler.Begin("Step"u8);
            Profiler.Begin("Air"u8, budgetShare: 0.25f);
            var start = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(start) < SpinTime)
            {
                System.Threading.Thread.SpinWait(16);
            }

            Profiler.End();
            Profiler.End();
            frame.End();
        }

        return 0;
    }
}
