// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FramePacingTests
{
    [Theory]
    [InlineData(0, 60, 1)]
    [InlineData(0, 240, 1)]
    [InlineData(60, 60, 1)]
    [InlineData(60, 75, 1)]
    [InlineData(60, 119, 2)]
    [InlineData(60, 120, 2)]
    [InlineData(60, 144, 2)]
    [InlineData(60, 240, 4)]
    [InlineData(30, 59, 2)]
    [InlineData(30, 60, 2)]
    [InlineData(30, 144, 4)]
    [InlineData(30, 0, 1)]
    public void WhenAFrameIsPaced_ThenItIsShownForTheMostRefreshesThatKeepTheTarget(
        int target,
        int displayFrameRate,
        int expected)
    {
        var pacing = FramePacing.Create(target, displayFrameRate);

        Assert.Equal(expected, pacing.RefreshCount);
    }

    [Fact]
    public void WhenAFrameIsShownForTwoRefreshes_ThenItsMinimumTimeEndsBetweenThem()
    {
        var pacing = FramePacing.Create(30, 60);

        Assert.Equal(TimeSpan.FromMilliseconds(25), pacing.MinimumFrameTime);
    }

    [Fact]
    public void WhenEachRefreshShowsAFrame_ThenThereIsNoMinimumTime()
    {
        var pacing = FramePacing.Create(60, 60);

        Assert.Equal(TimeSpan.Zero, pacing.MinimumFrameTime);
    }

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(1, 17, true)]
    [InlineData(1, 33, false)]
    [InlineData(0, 26, true)]
    [InlineData(0, 90, true)]
    [InlineData(1, 90, false)]
    [InlineData(2, 17, false)]
    public void WhenAFrameIsShownForTwoRefreshes_ThenItWaitsForOneAndThenUntilItIsDue(
        int waitedRefreshCount,
        int elapsedMilliseconds,
        bool expected)
    {
        var pacing = FramePacing.Create(30, 60);

        Assert.Equal(expected, pacing.IsRefreshNeeded(waitedRefreshCount, TimeSpan.FromMilliseconds(elapsedMilliseconds)));
    }

    [Fact]
    public void WhenEachRefreshShowsAFrame_ThenItWaitsForNone()
    {
        var pacing = FramePacing.Create(0, 60);

        Assert.False(pacing.IsRefreshNeeded(0, TimeSpan.Zero));
    }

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

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenWindows_WhenTheDisplayIsAsked_ThenItGivesItsFrameRateAndWaitsForARefresh()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has this.");

        WindowsRefreshes.Initialize();

        Assert.True(WindowsRefreshes.ReadFrameRate() > 0);
        Assert.True(WindowsRefreshes.WaitForOne());
    }
}
