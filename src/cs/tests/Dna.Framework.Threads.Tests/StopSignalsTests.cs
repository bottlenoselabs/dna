// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class StopSignalsTests
{
    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenWindows_WhenCtrlCIsPressedTwice_ThenOnlyTheFirstIsCaught()
    {
        Assert.False(StopSignals.Initialize().IsError);

        var isFirstCaught = StopSignals.HandleConsoleControl(0);
        var isRequested = StopSignals.IsRequested;
        var isSecondCaught = StopSignals.HandleConsoleControl(0);
        StopSignals.Shutdown();

        Assert.True(isFirstCaught);
        Assert.True(isRequested);
        Assert.False(isSecondCaught);
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenWindows_WhenTheConsoleIsClosed_ThenAStopIsRequestedButNotCaught()
    {
        Assert.False(StopSignals.Initialize().IsError);

        var isCaught = StopSignals.HandleConsoleControl(2);
        var isRequested = StopSignals.IsRequested;
        StopSignals.Shutdown();

        Assert.False(isCaught);
        Assert.True(isRequested);
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenAStopThatWasRequestedOnWindows_WhenSignalsAreCaughtAgain_ThenNoneIsRequested()
    {
        Assert.False(StopSignals.Initialize().IsError);
        _ = StopSignals.HandleConsoleControl(0);
        StopSignals.Shutdown();

        Assert.False(StopSignals.Initialize().IsError);
        var isRequested = StopSignals.IsRequested;
        StopSignals.Shutdown();

        Assert.False(isRequested);
    }
}
