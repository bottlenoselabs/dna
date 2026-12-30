// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class ProfilerClock
{
    public static void WaitForTicks(long ticks)
    {
        while (Stopwatch.GetTimestamp() < ticks)
        {
        }
    }

    public static void Advance(TimeSpan time)
    {
        var ticks = (long)(time.TotalSeconds * Stopwatch.Frequency);
        unsafe
        {
            var state = Memory.GetSharedState<ProfilerState>("Profiler"u8, out _);
            state->FrameStartTicks -= ticks;
            for (var i = 0; i < state->OpenCount; i++)
            {
                state->Open[i].StartTicks -= ticks;
            }
        }
    }
}
