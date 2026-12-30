// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

internal struct ThreadBackOff
{
    private const int SpinMicroseconds = 50;
    private const int SleepMilliseconds = 1;

    private long _spinStartTicks;

    public bool IsSpinning()
    {
        var ticks = Stopwatch.GetTimestamp();
        if (_spinStartTicks == 0)
        {
            _spinStartTicks = ticks;
            return true;
        }

        var spun = Stopwatch.GetElapsedTime(_spinStartTicks, ticks);
        return spun.TotalMicroseconds < SpinMicroseconds;
    }

    public void Wait()
    {
        if (IsSpinning())
        {
            return;
        }

        Thread.Sleep(SleepMilliseconds);
    }
}
