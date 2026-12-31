// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
[CollectionDefinition(nameof(GpuDevice), DisableParallelization = true)]
public sealed class StudioViewTests : IDisposable
{
    private GpuSharedTextures _textures;

    public void Dispose()
    {
        _textures.Destroy();
        GpuDevice.Shutdown();
    }

    [Fact]
    public void GivenANewerFrameInAnEarlierTexture_WhenBothAreFinished_ThenTheOlderIsAnnouncedFirst()
    {
        _textures = StudioTextures.CreateOrSkip();
        Assert.False(StudioView.Initialize(default).IsError);
        var isStillLent = !GpuSharedTextures.OpenLent(out var lent).IsError;
        lent.Destroy();
        _ = StudioView.TakeTarget(default);
        StudioView.Submit(7);
        _ = StudioView.TakeTarget(default);
        StudioView.Submit(6);

        var isAnyFinished = StudioView.TryFindOldestFinished(5, out _);
        var isOldestFinished = StudioView.TryFindOldestFinished(7, out var index);
        StudioView.Shutdown();

        Assert.False(isStillLent);
        Assert.False(isAnyFinished);
        Assert.True(isOldestFinished);
        Assert.Equal(1, index);
    }

    [Fact]
    public void GivenAViewThatIsShutDown_WhenItIsShutDownAgain_ThenNothingIsDestroyedTwice()
    {
        _textures = StudioTextures.CreateOrSkip();
        Assert.False(StudioView.Initialize(default).IsError);
        StudioView.Shutdown();
        LogMessages.Capture();

        StudioView.Shutdown();

        var messages = LogMessages.Messages;
        LogMessages.Release();
        Assert.Empty(messages);
    }
}
