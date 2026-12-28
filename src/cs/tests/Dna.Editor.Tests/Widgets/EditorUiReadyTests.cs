// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiReadyTests : IDisposable
{
    private const int Size = 128;

    public EditorUiReadyTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAFrameBegins_ThenTheWidgetsAreReady()
    {
        InitializeOrSkip();

        EditorUiTestFrame.Begin(Size, Size, 1);

        Assert.True(EditorUi.IsReady);
    }

    [Fact]
    public void GivenWidgetsThatWereShutDown_WhenAFrameBegins_ThenTheyArentReady()
    {
        InitializeOrSkip();
        EditorUi.Shutdown();

        EditorUiTestFrame.Begin(Size, Size, 1);

        Assert.False(EditorUi.IsReady);
    }

    [Fact]
    public void GivenWidgetsThatWereReady_WhenOnlyTheUiBeginsAFrame_ThenTheyArentReady()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);

        Ui.BeginFrame(
            Size,
            Size,
            1,
            TimeSpan.Zero);

        Assert.False(EditorUi.IsReady);
    }

    [Fact]
    public void GivenTheStateOfAnotherBuild_WhenTheWidgetsAreInitialized_ThenTheirStateReplacesItAndNoMemoryIsLost()
    {
        InitializeOrSkip();
        ref var shared = ref Plugin.GetSharedState<EditorUiShared>("EditorUi"u8);
        shared.StateLayoutHash++;
        Assert.False(EditorUi.IsInitialized);
        var liveCountBefore = Memory.Allocator.LiveCount;

        Assert.False(EditorUi.Initialize().IsError);

        Assert.True(EditorUi.IsInitialized);
        Assert.Equal(liveCountBefore, Memory.Allocator.LiveCount);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
