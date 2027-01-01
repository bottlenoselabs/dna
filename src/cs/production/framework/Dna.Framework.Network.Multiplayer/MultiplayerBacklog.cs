// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerBacklog
{
    public const int Most = 15;

    private static readonly TimeSpan MeasuredTime = TimeSpan.FromMilliseconds(500);

    private bool _isMeasuring;
    private TimeSpan _start;
    private int _lowest;

    public int TakeExcess(int waitingCount, TimeSpan now)
    {
        if (waitingCount > Most)
        {
            _isMeasuring = false;
            return waitingCount;
        }

        if (!_isMeasuring)
        {
            _isMeasuring = true;
            _start = now;
            _lowest = waitingCount;
            return 0;
        }

        _lowest = Math.Min(_lowest, waitingCount);
        if (now - _start < MeasuredTime)
        {
            return 0;
        }

        _isMeasuring = false;
        return _lowest;
    }
}
