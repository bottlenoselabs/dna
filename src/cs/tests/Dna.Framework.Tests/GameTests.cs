// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class GameTests : IDisposable
{
    public GameTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Game.IsRunningWhileHidden = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void AFrameWithoutARunningGameIsAProblem()
    {
        Assert.False(Game.BeginFrame(out var frame));
        frame.End();
        _ = Assert.Throws<NullReferenceException>(() => frame.Commands);
        _ = Assert.Throws<NullReferenceException>(() => frame.TryGetRenderTarget(out _));
        _ = Assert.Throws<NullReferenceException>(() => frame.ElapsedTime);

        Assert.Equal(5, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("A frame was", message, StringComparison.Ordinal));
    }

    [Fact]
    public void AGameOnlyRunsWhileHiddenIfItAsksTo()
    {
        Assert.False(Game.IsRunningWhileHidden);

        Game.IsRunningWhileHidden = true;

        Assert.True(Game.IsRunningWhileHidden);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AGameDoesntTakeOverMemoryThatIsInitialized()
    {
        AssertCantStart(new GameOptions(), "one of them already is");

        Assert.True(Memory.IsInitialized);
    }

    [Fact]
    public void AGameThatCantStartInitializesNothing()
    {
        Memory.Shutdown();

        AssertCantStart(new GameOptions { Memory = new MemoryOptions { MinimumSize = long.MaxValue } }, "memory");

        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void AGameWithoutAWindowGivesItsMemoryBack()
    {
        Memory.Shutdown();

        AssertCantStart(new GameOptions(), "macOS");

        Assert.False(Memory.IsInitialized);
    }

    private static void AssertCantStart(
        in GameOptions options,
        string reason)
    {
        UnusedGame.RunCount = 0;

        Assert.NotEqual(0, Game.Run<UnusedGame>(options));

        Assert.Equal(0, UnusedGame.RunCount);
        Assert.False(Game.IsRunning);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The game couldn't start", message, StringComparison.Ordinal);
        Assert.Contains(reason, message, StringComparison.Ordinal);
    }
}
