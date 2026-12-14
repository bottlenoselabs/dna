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
        Game.Stop();
        Game.IsRunningWhileHidden = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void AFrameBeforeTheGameIsStartedIsAProblem()
    {
        Assert.False(Game.BeginFrame(out var frame));
        frame.End();
        _ = Assert.Throws<NullReferenceException>(() => frame.Commands);
        _ = Assert.Throws<NullReferenceException>(() => frame.TryGetRenderTarget(out _));

        Assert.Equal(4, LogMessages.Messages.Count);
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
    public void StoppingAGameThatIsntStartedDoesNothing()
    {
        Game.Stop();

        Assert.False(Game.IsStarted);
        Assert.True(Memory.IsInitialized);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AGameDoesntTakeOverMemoryThatIsInitialized()
    {
        var started = Game.Start(new GameOptions());

        Assert.True(started.IsError);
        Assert.Equal(ErrorCode.NotSupported, started.Error.Code);
        Assert.False(Game.IsStarted);
        Assert.True(Memory.IsInitialized);
    }

    [Fact]
    public void AGameThatCantStartInitializesNothing()
    {
        Memory.Shutdown();

        var started = Game.Start(new GameOptions { Memory = new MemoryOptions { MinimumSize = long.MaxValue } });

        Assert.True(started.IsError);
        Assert.Equal(ErrorCode.OutOfMemory, started.Error.Code);
        Assert.False(Game.IsStarted);
        Assert.False(Memory.IsInitialized);
    }

    [Fact]
    public void AGameWithoutAWindowGivesItsMemoryBack()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "This would open a window.");
        Memory.Shutdown();

        var started = Game.Start(new GameOptions());

        Assert.True(started.IsError);
        Assert.Equal(ErrorCode.NotSupported, started.Error.Code);
        Assert.False(Game.IsStarted);
        Assert.False(Memory.IsInitialized);
    }
}
