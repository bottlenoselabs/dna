// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ThreadBackOff
{
    private const int RetryCount = 10;
    private const int YieldCount = 20;
    private const int SleepMilliseconds = 1;

    private int _waitCount;

    public void Wait()
    {
        _waitCount++;
        if (_waitCount <= RetryCount)
        {
            return;
        }

        if (_waitCount <= RetryCount + YieldCount)
        {
            Threads.Yield();
            return;
        }

        Threads.Sleep(SleepMilliseconds);
    }
}
