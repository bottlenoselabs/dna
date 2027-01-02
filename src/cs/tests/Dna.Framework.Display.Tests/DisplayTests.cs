// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[CollectionDefinition(nameof(Display), DisableParallelization = true)]
[Collection(nameof(Display))]
public sealed class DisplayTests : IDisposable
{
    public void Dispose()
    {
        Display.Shutdown();
    }

    [Fact]
    public void GivenNoInput_WhenTheDisplayIsInitialized_ThenItIsAnError()
    {
        Input.Shutdown();

        var result = Display.Initialize(default);

        Assert.Equal(ErrorCode.NotInitialized, result.Error.Code);
    }

    [Fact]
    public void GivenChangedSettings_WhenTheDisplayIsShutDown_ThenTheyAreTheDefaultsAgain()
    {
        Display.IsFullScreen = true;
        Display.IsMouseKeptInWindow = true;
        Display.IsMouseHidden = true;
        Display.FrameRateTarget = FrameRates.Balanced;
        Display.Settings.IsShownInStudio = true;

        Display.Shutdown();

        Assert.False(Display.IsFullScreen);
        Assert.False(Display.IsMouseKeptInWindow);
        Assert.False(Display.IsMouseHidden);
        Assert.Equal(FrameRates.BestPerformance, Display.FrameRateTarget);
        Assert.False(Display.Settings.IsShownInStudio);
    }

    [Fact]
    public void WhenFullScreenIsAskedFor_ThenTheMouseIsNotKept()
    {
        Display.IsFullScreen = true;

        Assert.True(Display.IsFullScreen);
        Assert.False(Display.IsMouseKeptInWindow);
    }
}
