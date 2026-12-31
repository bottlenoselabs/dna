// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class BlendTests : IDisposable
{
    private const int Size = 16;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 4096;
    private const long VerticesOffset = 256;

    private static readonly Vector4 HalfRed = new(1, 0, 0, 0.5f);
    private static readonly Vector4 HalfWhite = new(1, 1, 1, 0.5f);
    private static readonly ColorSrgb Blue = new(0, 0, 255);
    private static readonly ColorSrgb Black = new(0, 0, 0);

    public void Dispose()
    {
        GpuDevice.Shutdown();
    }

    [Fact]
    public void GivenAPipelineThatBlends_WhenItDraws_ThenItsColorIsMixedWithTheRenderTargetsByItsAlpha()
    {
        var pixel = DrawOver(GpuFormat.Rgba8Unorm, GpuBlend.Alpha, HalfRed, Blue);

        Assert.InRange(pixel[0], 127, 128);
        Assert.Equal(0, pixel[1]);
        Assert.InRange(pixel[2], 127, 128);
        Assert.Equal(255, pixel[3]);
    }

    [Fact]
    public void GivenAPipelineThatDoesNotBlend_WhenItDraws_ThenItsColorReplacesTheRenderTargets()
    {
        var pixel = DrawOver(GpuFormat.Rgba8Unorm, GpuBlend.None, HalfRed, Blue);

        Assert.Equal(255, pixel[0]);
        Assert.Equal(0, pixel[1]);
        Assert.Equal(0, pixel[2]);
        Assert.InRange(pixel[3], 127, 128);
    }

    [Fact]
    public void GivenAnSrgbRenderTarget_WhenHalfOfWhiteIsDrawnOverBlack_ThenItIsBrighterThanHalfGray()
    {
        var pixel = DrawOver(GpuFormat.Rgba8Srgb, GpuBlend.Alpha, HalfWhite, Black);

        Assert.InRange(pixel[0], 187, 188);
        Assert.InRange(pixel[1], 187, 188);
        Assert.InRange(pixel[2], 187, 188);
        Assert.Equal(255, pixel[3]);
    }

    private static byte[] DrawOver(
        GpuFormat format,
        GpuBlend blend,
        Vector4 color,
        ColorSrgb clearColor)
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);

        var target = GpuDevice.CreateRenderTexture(Size, Size, format).Value;
        var heap = GpuDevice.CreateHeap(HeapSize).Value;
        var shader = Shaders.Triangle;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = format,
            Blend = blend
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var completion = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;

        var vertices = heap.GetSpan<TriangleVertex>(VerticesOffset, 3);
        vertices[0] = new TriangleVertex
        {
            Position = new Vector4(-1, -1, 0, 1),
            Color = color
        };
        vertices[1] = new TriangleVertex
        {
            Position = new Vector4(1, -1, 0, 1),
            Color = color
        };
        vertices[2] = new TriangleVertex
        {
            Position = new Vector4(0, 1, 0, 1),
            Color = color
        };
        heap.Get<Triangle>(0) = new Triangle { Vertices = heap.GetGpuSpan<TriangleVertex>(VerticesOffset, 3) };

        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = clearColor
        };
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(pipeline);
        commands.Draw(heap.GpuAddressAt(0), 3);
        commands.EndRenderPass();
        commands.End();
        GpuDevice.Submit(commands, completion, 1);
        completion.Wait(1);

        var pixels = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(pixels);
        commandPool.Destroy();
        completion.Destroy();
        pipeline.Destroy();
        heap.Destroy();
        target.Destroy();

        var center = (((Size / 2) * Size) + (Size / 2)) * BytesPerPixel;
        return pixels[center..(center + BytesPerPixel)];
    }
}
