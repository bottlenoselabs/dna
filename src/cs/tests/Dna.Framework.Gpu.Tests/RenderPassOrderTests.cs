// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class RenderPassOrderTests : IDisposable
{
    private const int Size = 256;
    private const int EnoughDrawsToTakeLong = 50;
    private const long HeapSize = 256;

    private static readonly Color Red = new(255, 0, 0, 128);
    private static readonly Color Blue = new(0, 0, 255, 128);

    private readonly GpuHeap _heap;
    private readonly GpuTexture _image;
    private readonly GpuTexture _window;

    public RenderPassOrderTests()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _heap = Gpu.CreateHeap(HeapSize).Value;
        _image = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        _window = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
    }

    public void Dispose()
    {
        Gpu.Shutdown();
    }

    [Fact]
    public void GivenAWindowThatShowsATexture_WhenTheNextFrameDrawsToTheTexture_ThenItWaits()
    {
        var pipeline = CreatePipeline();
        var completion = Gpu.CreateTimeline().Value;
        var frame = Gpu.CreateCommandPool().Value.Begin();
        var nextFrame = Gpu.CreateCommandPool().Value.Begin();
        _heap.Get<Image>(0) = new Image
        {
            Texture = _image.GpuId,
            Pixelated = Gpu.CreateSampler(default).Value.GpuId
        };
        Clear(frame, Red);
        _window.State.IsSwapchain = true;
        frame.BeginRenderPass(new GpuRenderPass { ColorTarget = _window });
        frame.BindPipeline(pipeline);
        frame.Draw(_heap.GpuAddressAt(0), 3, EnoughDrawsToTakeLong);
        frame.EndRenderPass();
        _window.State.IsSwapchain = false;
        frame.End();

        Clear(nextFrame, Blue);
        nextFrame.End();
        Gpu.Submit(frame, completion, 1);
        Gpu.Submit(nextFrame, completion, 2);
        completion.Wait(2);

        var pixels = new byte[Size * Size * 4];
        _window.ReadPixels(pixels);
        Assert.Equal(Size * Size, CountRed(pixels));
    }

    private static GpuRenderPipeline CreatePipeline()
    {
        var shader = Shaders.Image;
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuPixelFormat.Rgba8Unorm,
            Blend = GpuBlend.Alpha
        };
        var pipeline = Gpu.CreateRenderPipeline(options).Value;
        shader.Destroy();
        return pipeline;
    }

    private static int CountRed(ReadOnlySpan<byte> pixels)
    {
        var count = 0;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var isRed = pixels[i] > 0 && pixels[i + 2] == 0;
            count += isRed ? 1 : 0;
        }

        return count;
    }

    private void Clear(GpuCommands commands, Color color)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _image,
            ClearColor = color
        };
        commands.BeginRenderPass(renderPass);
        commands.EndRenderPass();
    }
}
