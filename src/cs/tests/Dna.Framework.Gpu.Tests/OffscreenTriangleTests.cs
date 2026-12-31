// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
[CollectionDefinition(nameof(GpuDevice), DisableParallelization = true)]
public sealed class OffscreenTriangleTests : IDisposable
{
    private const int Size = 64;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 4096;
    private const long VerticesOffset = 256;

    private static readonly Vector4 TriangleColor = new(1, 0, 0, 1);
    private static readonly ColorSrgb ClearColor = new(0, 0, 255);

    public void Dispose()
    {
        GpuDevice.Shutdown();
    }

    [Fact]
    public void WhenAShaderReadsATriangleThroughItsArguments_ThenTheTriangleIsDrawn()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);

        var target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var heap = GpuDevice.CreateHeap(HeapSize).Value;
        var shader = Shaders.Triangle;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var completion = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;

        var vertices = heap.GetSpan<TriangleVertex>(VerticesOffset, 3);
        vertices[0] = new TriangleVertex
        {
            Position = new Vector4(-1, -1, 0, 1),
            Color = TriangleColor
        };
        vertices[1] = new TriangleVertex
        {
            Position = new Vector4(1, -1, 0, 1),
            Color = TriangleColor
        };
        vertices[2] = new TriangleVertex
        {
            Position = new Vector4(0, 1, 0, 1),
            Color = TriangleColor
        };
        heap.Get<Triangle>(0) = new Triangle { Vertices = heap.GetGpuSpan<TriangleVertex>(VerticesOffset, 3) };

        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = ClearColor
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

        Assert.Equal([255, 0, 0, 255], ReadPixel(pixels, Size / 2, Size / 2));
        Assert.Equal([255, 0, 0, 255], ReadPixel(pixels, Size / 2, Size - 2));
        Assert.Equal([0, 0, 255, 255], ReadPixel(pixels, 1, 1));
        Assert.Equal([0, 0, 255, 255], ReadPixel(pixels, Size - 2, 1));
    }

    private static byte[] ReadPixel(
        byte[] pixels,
        int x,
        int y)
    {
        var offset = ((y * Size) + x) * BytesPerPixel;
        return pixels[offset..(offset + BytesPerPixel)];
    }
}
