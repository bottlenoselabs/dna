// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[CollectionDefinition(nameof(Gpu), DisableParallelization = true)]
[Collection(nameof(Gpu))]
public sealed class AppReplayViewTests : IDisposable
{
    private const int WindowSize = 16;
    private const int BytesPerPixel = 4;

    private static readonly byte[] Bar = [0, 0, 0, 255];
    private static readonly byte[] Orange = [231, 89, 0, 255];

    public void Dispose()
    {
        Gpu.Shutdown();
    }

    [Theory]
    [InlineData(1280, 720, 1280, 720, 0, 0, 1280, 720)]
    [InlineData(1280, 720, 2560, 1440, 0, 0, 2560, 1440)]
    [InlineData(1280, 720, 1280, 800, 0, 40, 1280, 720)]
    [InlineData(1280, 720, 1600, 720, 160, 0, 1280, 720)]
    [InlineData(1280, 720, 1280, 723, 0, 1, 1280, 720)]
    [InlineData(1280, 720, 1283, 720, 1, 0, 1280, 720)]
    [InlineData(2000, 1000, 1000, 1000, 0, 250, 1000, 500)]
    public void WhenAnImageIsFit_ThenItKeepsItsShapeInTheMiddleOfTheWindow(
        int imageWidth,
        int imageHeight,
        int windowWidth,
        int windowHeight,
        int left,
        int top,
        int width,
        int height)
    {
        var viewport = AppReplayView.Fit(new Vector2(imageWidth, imageHeight), new Vector2(windowWidth, windowHeight));

        Assert.Equal(new Vector2(left, top), viewport.Position);
        Assert.Equal(new Vector2(width, height), viewport.Size);
    }

    [Fact]
    public void GivenAnImageThatIsWiderThanTheWindow_WhenItIsDrawn_ThenItHasBarsAboveAndBelow()
    {
        InitializeOrSkip();
        var image = Gpu.CreateRenderTexture(8, 4, GpuPixelFormat.Rgba8Srgb).Value;

        var pixels = Draw(image);

        Assert.Equal(Bar, GetPixel(pixels, 8, 3));
        Assert.Equal(Orange, GetPixel(pixels, 0, 4));
        Assert.Equal(Orange, GetPixel(pixels, 15, 11));
        Assert.Equal(Bar, GetPixel(pixels, 8, 12));
    }

    [Fact]
    public void GivenAFrameWithoutAnImage_WhenItIsDrawn_ThenTheWindowIsBlack()
    {
        InitializeOrSkip();

        var pixels = Draw(default);

        Assert.Equal(Bar, GetPixel(pixels, 0, 0));
        Assert.Equal(Bar, GetPixel(pixels, 8, 8));
    }

    [Fact]
    public void GivenFrameMemoryWithoutRoom_WhenAnImageIsDrawn_ThenTheWindowIsBlack()
    {
        InitializeOrSkip();
        var image = Gpu.CreateRenderTexture(8, 4, GpuPixelFormat.Rgba8Srgb).Value;

        var pixels = Draw(image, 0);

        Assert.Equal(Bar, GetPixel(pixels, 0, 4));
        Assert.Equal(Bar, GetPixel(pixels, 8, 8));
    }

    private static void InitializeOrSkip()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private static byte[] Draw(GpuTexture image, long frameMemoryBytes = 256)
    {
        var window = Gpu.CreateRenderTexture(WindowSize, WindowSize, GpuPixelFormat.Rgba8Srgb).Value;
        Assert.False(AppReplayView.Create(GpuPixelFormat.Rgba8Srgb, out var view).IsError);
        var completion = Gpu.CreateTimeline().Value;
        var commandPool = Gpu.CreateCommandPool(frameMemoryBytes).Value;
        var commands = commandPool.Begin();
        if (image.IsAlive)
        {
            var renderPass = new GpuRenderPass
            {
                ColorTarget = image,
                ClearColor = new Color(Orange[0], Orange[1], Orange[2])
            };
            commands.BeginRenderPass(renderPass);
            commands.EndRenderPass();
        }

        view.Draw(commands, image, window);
        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);
        var pixels = new byte[WindowSize * WindowSize * BytesPerPixel];
        window.ReadPixels(pixels);
        commandPool.Destroy();
        completion.Destroy();
        view.Destroy();
        window.Destroy();
        image.Destroy();
        return pixels;
    }

    private static byte[] GetPixel(
        byte[] pixels,
        int x,
        int y)
    {
        var start = ((y * WindowSize) + x) * BytesPerPixel;
        return pixels[start..(start + BytesPerPixel)];
    }
}
