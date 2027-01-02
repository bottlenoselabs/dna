// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GpuSurfaceTests : IDisposable
{
    private nint _layer;

    public void Dispose()
    {
        Gpu.Shutdown();
        LogMessages.Release();
        if (TargetPlatform.IsMacOS && _layer != 0)
        {
            Objects.Release(_layer);
        }
    }

    [Fact]
    public void GivenASurface_WhenAFrameIsAcquired_ThenItHasTheSizeThatWasAskedFor()
    {
        InitializeWithoutAGpu(new GpuSurface(1));

        var size = AcquireSize(64, 32);

        Assert.Equal((64, 32), size);
    }

    [Theory]
    [InlineData(0, 32)]
    [InlineData(64, 0)]
    public void GivenASurface_WhenAFrameIsAcquiredWithoutASize_ThenThereIsNone(int width, int height)
    {
        InitializeWithoutAGpu(new GpuSurface(1));

        Assert.False(Gpu.Acquire(width, height).IsAcquired);
    }

    [Fact]
    public void GivenASurface_WhenAFrameIsAcquiredWithANegativeSize_ThenACheckFails()
    {
        InitializeWithoutAGpu(new GpuSurface(1));
        LogMessages.Capture();

        var frame = Gpu.Acquire(-1, 32);

        Assert.False(frame.IsAcquired);
        Assert.Contains("negative size", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoSurface_WhenAFrameIsAcquired_ThenThereIsNone()
    {
        InitializeWithoutAGpu(default);

        Assert.False(Gpu.Acquire(64, 32).IsAcquired);
    }

    [Fact]
    public void GivenASurfaceWithoutAHandle_WhenItIsMade_ThenItIsNotNone()
    {
        Assert.False(new GpuSurface(0).IsNone);
        Assert.True(default(GpuSurface).IsNone);
    }

    [Theory]
    [InlineData(64, 32)]
    [InlineData(48, 32)]
    [InlineData(64, 48)]
    public void GivenALayer_WhenItsNextFrameIsAcquired_ThenItHasTheSizeThatWasAskedFor(int width, int height)
    {
        if (!TargetPlatform.IsMacOS)
        {
            Assert.Skip("Only Metal draws to a layer without a window.");
            return;
        }

        TestGpu.SkipUnlessItDraws();
        _layer = Objects.New("CAMetalLayer"u8);
        Assert.NotEqual(0, _layer);
        var options = new GpuOptions
        {
            Surface = new GpuSurface(_layer),
            SwapchainFormat = GpuPixelFormat.Bgra8Srgb
        };
        var initialized = Gpu.Initialize(options);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);

        Assert.Equal((64, 32), AcquireSize(64, 32));

        var size = AcquireSize(width, height);

        Assert.Equal((width, height), size);
    }

    [Fact]
    public void WhenTheSwapchainsFormatIsRgba16Float_ThenItIsAnError()
    {
        var options = new GpuOptions
        {
            SwapchainFormat = GpuPixelFormat.Rgba16Float,
            IsWithoutGpu = true
        };

        Assert.Equal(ErrorCode.NotSupported, Gpu.Initialize(options).Error.Code);
    }

    private static void InitializeWithoutAGpu(GpuSurface surface)
    {
        var options = new GpuOptions
        {
            Surface = surface,
            IsWithoutGpu = true
        };
        Assert.False(Gpu.Initialize(options).IsError);
    }

    private static (int Width, int Height) AcquireSize(int width, int height)
    {
        var frame = Gpu.Acquire(width, height);
        Assert.True(frame.IsAcquired);
        var target = frame.RenderTarget;
        var size = (target.Width, target.Height);
        frame.Release();
        return size;
    }
}
