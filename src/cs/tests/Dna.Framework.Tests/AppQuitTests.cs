// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AppQuitTests : IDisposable
{
    private const string Warning = "changes that weren't saved";

    public AppQuitTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenNothingUnsaved_WhenTheGameIsAskedToQuit_ThenItEndsAfterThatFrame()
    {
        PlayOrSkip(static _ => App.AskToQuit());

        Assert.Equal(1, QuittingGame.FrameCount);
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains(Warning, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenUnsavedWork_WhenTheGameIsAskedToQuit_ThenItGoesOnAndSaysThatItIsAsked()
    {
        var isAsked = false;

        PlayOrSkip(frame =>
        {
            App.HasUnsavedWork = true;
            isAsked = App.IsQuitAsked;
            App.AskToQuit();
        });

        Assert.True(isAsked);
        Assert.Equal(QuittingGame.LastFrame, QuittingGame.FrameCount);
    }

    [Fact]
    public void GivenAnAskedGame_WhenItQuitsWithoutSaving_ThenItEndsWithoutAWarning()
    {
        PlayOrSkip(static frame =>
        {
            App.HasUnsavedWork = true;
            App.AskToQuit();
            if (frame == 2)
            {
                App.QuitWithoutSaving();
            }
        });

        Assert.Equal(2, QuittingGame.FrameCount);
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains(Warning, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAGameThatIsNotAskedToQuit_WhenItQuitsWithoutSaving_ThenItEnds()
    {
        PlayOrSkip(static _ =>
        {
            App.HasUnsavedWork = true;
            App.QuitWithoutSaving();
        });

        Assert.Equal(1, QuittingGame.FrameCount);
    }

    [Fact]
    public void GivenAnAskedGame_WhenQuittingIsCancelledAndTheWorkIsSaved_ThenItGoesOn()
    {
        PlayOrSkip(static frame =>
        {
            App.HasUnsavedWork = frame < 3;
            if (frame == 1)
            {
                App.AskToQuit();
            }
            else if (frame == 2)
            {
                App.CancelQuit();
            }
        });

        Assert.Equal(QuittingGame.LastFrame, QuittingGame.FrameCount);
    }

    [Fact]
    public void GivenUnsavedWork_WhenTheGameEndsByItself_ThenTheLogWarns()
    {
        PlayOrSkip(static _ => App.HasUnsavedWork = true);

        _ = Assert.Single(LogMessages.Messages, static message => message.Contains(Warning, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAGameThatQuitWithoutSaving_WhenAnotherStarts_ThenItGoesOn()
    {
        PlayOrSkip(static _ =>
        {
            App.HasUnsavedWork = true;
            App.QuitWithoutSaving();
        });

        PlayOrSkip(static _ => { });

        Assert.Equal(QuittingGame.LastFrame, QuittingGame.FrameCount);
        Assert.False(App.HasUnsavedWork);
    }

    private static void PlayOrSkip(Action<int> play)
    {
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var gpu = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        Assert.SkipWhen(gpu.IsError && gpu.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        QuittingGame.Play = play;
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16
        };

        Assert.Equal(0, App.Run<QuittingGame>(appOptions));
    }
}
