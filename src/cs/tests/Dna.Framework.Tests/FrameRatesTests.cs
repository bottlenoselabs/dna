// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FrameRatesTests
{
    [Theory]
    [InlineData(0, 60, 0)]
    [InlineData(60, 60, 0)]
    [InlineData(60, 120, 60)]
    [InlineData(30, 60, 30)]
    [InlineData(30, 0, 0)]
    public void WhenTheDisplayCannotShowTheTarget_ThenBestPerformanceIsOffered(
        int target,
        int displayFrameRate,
        int expected)
    {
        Assert.Equal(expected, FrameRates.GetOffered(target, displayFrameRate));
    }

    [Theory]
    [InlineData(0, 1, 120, 60)]
    [InlineData(60, 1, 120, 30)]
    [InlineData(30, 1, 120, 0)]
    [InlineData(0, -1, 120, 30)]
    [InlineData(0, 1, 60, 30)]
    [InlineData(30, 1, 60, 0)]
    [InlineData(0, 1, 0, 0)]
    public void WhenTheTargetIsChanged_ThenOnesThatTheDisplayCannotShowAreSkipped(
        int target,
        int change,
        int displayFrameRate,
        int expected)
    {
        Assert.Equal(expected, FrameRates.Change(target, change, displayFrameRate));
    }
}
