// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class WaitForInputTests : IDisposable
{
    public WaitForInputTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        WaitingGame.IsWaitingInAFrame = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenAGameWithoutAWindow_WhenItWaitsForInput_ThenItRunsOn()
    {
        RunGame();

        Assert.Equal(WaitingGame.FrameCount, WaitingGame.RunCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGameWaitsForInputInsideAFrame_ThenACheckFails()
    {
        WaitingGame.IsWaitingInAFrame = true;

        RunGame();

        Assert.Contains(LogMessages.Messages, static message => message.Contains("goes between two frames", StringComparison.Ordinal));
    }

    private static void RunGame()
    {
        Memory.Shutdown();
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16
        };
        Assert.Equal(0, App.Run<WaitingGame>(appOptions));
    }
}
