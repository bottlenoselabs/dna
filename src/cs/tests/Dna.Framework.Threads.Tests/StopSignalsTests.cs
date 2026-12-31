// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class StopSignalsTests
{
    private const string NotLinux = "Only a game built with Zero C# for Linux catches signals this way.";
    private const nint DefaultAction = 0;
    private const nint IgnoreAction = 1;
    private const int InterruptSignal = 2;
    private const int TerminateSignal = 15;

    [Theory]
    [InlineData(InterruptSignal)]
    [InlineData(TerminateSignal)]
    [SupportedOSPlatform("linux")]
    public void GivenLinux_WhenASignalToEndIsSent_ThenAStopIsRequestedAndTheNextOneEndsTheProgram(int signal)
    {
        if (!TargetPlatform.IsLinux || !TargetPlatform.IsZeroCSharp)
        {
            Assert.Skip(NotLinux);
            return;
        }

        Assert.False(StopSignals.Initialize().IsError);

        _ = Unix.SendSignal(Linux.GetProcessId(), signal);

        var isRequested = StopSignals.IsRequested;
        var interruptAction = Unix.SetSignalAction(InterruptSignal, DefaultAction);
        var terminateAction = Unix.SetSignalAction(TerminateSignal, DefaultAction);
        StopSignals.Shutdown();
        Assert.True(isRequested);
        Assert.Equal(DefaultAction, interruptAction);
        Assert.Equal(DefaultAction, terminateAction);
    }

    [Theory]
    [InlineData(InterruptSignal)]
    [InlineData(TerminateSignal)]
    [SupportedOSPlatform("linux")]
    public void GivenLinux_WhenSignalsAreNoLongerCaught_ThenTheirActionIsWhatItWas(int signal)
    {
        if (!TargetPlatform.IsLinux || !TargetPlatform.IsZeroCSharp)
        {
            Assert.Skip(NotLinux);
            return;
        }

        var actionBefore = Unix.SetSignalAction(signal, IgnoreAction);
        Assert.False(StopSignals.Initialize().IsError);

        StopSignals.Shutdown();

        Assert.Equal(IgnoreAction, Unix.SetSignalAction(signal, actionBefore));
    }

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
