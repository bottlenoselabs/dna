// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class CullTests : IDisposable
{
    private const int Size = 16;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 4096;
    private const long VerticesOffset = 256;

    private static readonly Vector4 BottomLeft = new(-1, -1, 0, 1);
    private static readonly Vector4 BottomRight = new(1, -1, 0, 1);
    private static readonly Vector4 Top = new(0, 1, 0, 1);
    private static readonly Vector4[] Counterclockwise = [BottomLeft, BottomRight, Top];
    private static readonly Vector4[] Clockwise = [BottomLeft, Top, BottomRight];

    public CullTests()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    public void Dispose()
    {
        Gpu.Shutdown();
    }

    [Fact]
    public void GivenAPipelineThatCullsBackFaces_WhenATriangleIsCounterclockwise_ThenItIsDrawn()
    {
        var isDrawn = IsDrawn(Counterclockwise, GpuCull.Back);

        Assert.True(isDrawn);
    }

    [Fact]
    public void GivenAPipelineThatCullsBackFaces_WhenATriangleIsClockwise_ThenItIsNotDrawn()
    {
        var isDrawn = IsDrawn(Clockwise, GpuCull.Back);

        Assert.False(isDrawn);
    }

    [Fact]
    public void GivenAPipelineThatCullsNothing_WhenItIsBoundAfterOneThatCulls_ThenAClockwiseTriangleIsDrawn()
    {
        var isDrawn = IsDrawn(Clockwise, GpuCull.Back, GpuCull.None);

        Assert.True(isDrawn);
    }

    private static bool IsDrawn(ReadOnlySpan<Vector4> corners, params ReadOnlySpan<GpuCull> cullOfEachBound)
    {
        var target = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var heap = Gpu.CreateHeap(HeapSize).Value;
        var completion = Gpu.CreateTimeline().Value;
        var commandPool = Gpu.CreateCommandPool().Value;
        var vertices = heap.GetSpan<TriangleVertex>(VerticesOffset, corners.Length);
        for (var i = 0; i < corners.Length; i++)
        {
            vertices[i] = new TriangleVertex
            {
                Position = corners[i],
                Color = Vector4.One
            };
        }

        heap.Get<Triangle>(0) = new Triangle { Vertices = heap.GetGpuSpan<TriangleVertex>(VerticesOffset, corners.Length) };
        var pipelines = new GpuRenderPipeline[cullOfEachBound.Length];
        for (var i = 0; i < pipelines.Length; i++)
        {
            pipelines[i] = CreatePipeline(cullOfEachBound[i]);
        }

        var commands = commandPool.Begin();
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = target });
        foreach (var pipeline in pipelines)
        {
            commands.BindPipeline(pipeline);
        }

        commands.Draw(heap.GpuAddressAt(0), corners.Length);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);

        var pixels = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(pixels);
        foreach (var pipeline in pipelines)
        {
            pipeline.Destroy();
        }

        commandPool.Destroy();
        completion.Destroy();
        heap.Destroy();
        target.Destroy();
        var center = (((Size / 2) * Size) + (Size / 2)) * BytesPerPixel;
        return pixels[center] == byte.MaxValue;
    }

    private static GpuRenderPipeline CreatePipeline(GpuCull cull)
    {
        var shader = Shaders.Triangle;
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuPixelFormat.Rgba8Unorm,
            Cull = cull
        };
        var pipeline = Gpu.CreateRenderPipeline(options).Value;
        shader.Destroy();
        return pipeline;
    }
}
