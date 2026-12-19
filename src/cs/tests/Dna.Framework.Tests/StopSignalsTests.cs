// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class StopSignalsTests : IDisposable
{
    public StopSignalsTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void AGameStopsWhenItsAskedToWithASignal()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Only macOS and Windows catch stop signals, and Windows has no signal to send to itself alone.");
        Memory.Shutdown();
        var actionBefore = SignalledGame.GetInterruptAction();
        var gameOptions = new GameOptions
        {
            HasWindow = false,
            Width = 16,
            Height = 16
        };

        Assert.Equal(0, Game.Run<SignalledGame>(gameOptions));

        Assert.InRange(SignalledGame.FrameCount, SignalledGame.SignalFrame, SignalledGame.MaximumFrameCount - 1);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("asked to with Ctrl+C", message, StringComparison.Ordinal);
        var actionAfter = SignalledGame.GetInterruptAction();
        Assert.Equal(actionBefore.Handler, actionAfter.Handler);
        Assert.Equal(actionBefore.Flags, actionAfter.Flags);
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void TheFirstCtrlCIsCaughtAndTheSecondIsnt()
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
    public void ClosingTheConsoleIsntCaught()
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
    public void CatchingStopSignalsAgainStartsOver()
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
