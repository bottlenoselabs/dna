// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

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
    public void GivenMacOS_WhenAGameIsAskedToStopWithASignal_ThenItStopsAndSaysWhy()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "With .NET, only macOS and Windows catch stop signals, and Windows has no signal to send to itself alone.");
        Memory.Shutdown();
        var actionBefore = SignalledGame.GetInterruptAction();
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16
        };

        Assert.Equal(0, App.Run<SignalledGame>(appOptions));

        Assert.InRange(SignalledGame.FrameCount, SignalledGame.SignalFrame, SignalledGame.MaximumFrameCount - 1);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains($"stops after frame {SignalledGame.FrameCount}, because it was asked to with Ctrl+C", message, StringComparison.Ordinal);
        var actionAfter = SignalledGame.GetInterruptAction();
        Assert.Equal(actionBefore.Handler, actionAfter.Handler);
        Assert.Equal(actionBefore.Flags, actionAfter.Flags);
    }
}
