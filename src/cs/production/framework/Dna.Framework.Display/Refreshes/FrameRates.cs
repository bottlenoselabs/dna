// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class FrameRates
{
    public const int BestPerformance = 0;
    public const int Balanced = 60;
    public const int BestPowerEfficiency = 30;

    private static ReadOnlySpan<int> Targets => [BestPerformance, Balanced, BestPowerEfficiency];

    public static bool IsTarget(int target)
    {
        return Targets.Contains(target);
    }

    public static int GetOffered(int target, int displayFrameRate)
    {
        return IsOffered(target, displayFrameRate) ? target : BestPerformance;
    }

    public static int Change(
        int target,
        int change,
        int displayFrameRate)
    {
        var targets = Targets;
        var index = targets.IndexOf(target);
        do
        {
            index = (index + Math.Sign(change) + targets.Length) % targets.Length;
        }
        while (change != 0 && !IsOffered(targets[index], displayFrameRate));

        return targets[index];
    }

    private static bool IsOffered(int target, int displayFrameRate)
    {
        return target == BestPerformance || FramePacing.Create(target, displayFrameRate).RefreshCount > 1;
    }
}
