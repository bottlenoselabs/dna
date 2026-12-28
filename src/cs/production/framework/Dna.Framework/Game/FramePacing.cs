// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct FramePacing
{
    private const int RoundedDownFrameRate = 1;
    private const double HalfARefresh = 0.5;

    public int RefreshCount { get; private init; }

    public TimeSpan MinimumFrameTime { get; private init; }

    public static FramePacing Create(int targetFrameRate, int displayFrameRate)
    {
        var refreshCount = targetFrameRate > 0 ? (displayFrameRate + RoundedDownFrameRate) / targetFrameRate : 1;
        if (refreshCount <= 1)
        {
            return new FramePacing { RefreshCount = 1 };
        }

        return new FramePacing
        {
            RefreshCount = refreshCount,
            MinimumFrameTime = TimeSpan.FromSeconds((refreshCount - HalfARefresh) / displayFrameRate)
        };
    }

    public bool IsRefreshNeeded(int waitedRefreshCount, TimeSpan elapsedTime)
    {
        if (RefreshCount <= 1)
        {
            return false;
        }

        return waitedRefreshCount == 0 || (waitedRefreshCount < RefreshCount && elapsedTime < MinimumFrameTime);
    }
}
