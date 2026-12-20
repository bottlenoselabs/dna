// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    public static long TimedFrameCount => IsEnabled ? State.FrameNumber : 0;

    private static long GetTicks(TimeSpan budget)
    {
        var seconds = budget.Ticks / (double)TimeSpan.TicksPerSecond;
        return Math.Max((long)(seconds * Stopwatch.Frequency), 0);
    }
}
