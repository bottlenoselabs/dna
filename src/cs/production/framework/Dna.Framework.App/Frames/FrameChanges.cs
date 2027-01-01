// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct FrameChanges
{
    private const int SettledFrameCount = 2;
    private const long LongestWaitTicks = TimeSpan.TicksPerSecond;

    private int _lastChangeCount;
    private int _unchangedFrameCount;

    public readonly bool IsSettled => _unchangedFrameCount >= SettledFrameCount;

    public void BeginFrame(int changeCount)
    {
        _unchangedFrameCount = changeCount == _lastChangeCount ? _unchangedFrameCount + 1 : 0;
        _lastChangeCount = changeCount;
    }

    public readonly void WaitForNext(TimeSpan longest)
    {
        if (IsSettled)
        {
            Display.WaitForChange(_lastChangeCount, TimeSpan.FromTicks(Math.Min(longest.Ticks, LongestWaitTicks)));
        }
    }
}
