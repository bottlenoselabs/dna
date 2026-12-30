// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiReadyTests : IDisposable
{
    private const int Size = 128;

    public StudioUiReadyTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAFrameBegins_ThenTheWidgetsAreReady()
    {
        InitializeOrSkip();

        StudioUiTestFrame.Begin(Size, Size, 1);

        Assert.True(StudioUi.IsReady);
    }

    [Fact]
    public void GivenWidgetsThatWereShutDown_WhenAFrameBegins_ThenTheyArentReady()
    {
        InitializeOrSkip();
        StudioUi.Shutdown();

        StudioUiTestFrame.Begin(Size, Size, 1);

        Assert.False(StudioUi.IsReady);
    }

    [Fact]
    public void GivenWidgetsThatWereReady_WhenOnlyTheUiBeginsAFrame_ThenTheyArentReady()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);

        Ui.BeginFrame(
            Size,
            Size,
            1,
            TimeSpan.Zero);

        Assert.False(StudioUi.IsReady);
    }

    [Fact]
    public void GivenTheStateOfAnotherBuild_WhenTheWidgetsAreInitialized_ThenTheirStateReplacesItAndNoMemoryIsLost()
    {
        InitializeOrSkip();
        ref var shared = ref Plugin.GetSharedState<StudioUiShared>("StudioUi"u8);
        shared.StateLayoutHash++;
        Assert.False(StudioUi.IsInitialized);
        var liveCountBefore = Memory.Allocator.LiveCount;

        Assert.False(StudioUi.Initialize().IsError);

        Assert.True(StudioUi.IsInitialized);
        Assert.Equal(liveCountBefore, Memory.Allocator.LiveCount);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
    }
}
