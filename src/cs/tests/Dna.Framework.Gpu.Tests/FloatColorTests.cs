// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class FloatColorTests : IDisposable
{
    private const int Size = 16;
    private const int PixelsSize = Size * Size * 4;
    private const long HeapSize = 4096;
    private const long TriangleSize = 256;
    private const long VerticesOffset = 64;
    private const long ImageOffset = 2048;

    private static readonly Color HalfOfTheLight = new(188, 188, 188);

    private readonly GpuHeap _heap;
    private readonly GpuTexture _colors;

    public FloatColorTests()
    {
        TestGpu.SkipUnlessItDraws();
        LogMessages.Capture();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _heap = Gpu.CreateHeap(HeapSize).Value;
        _colors = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba16Float).Value;
    }

    public void Dispose()
    {
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAColorBrighterThanWhiteIsDrawn_ThenItIsKept()
    {
        var brightRed = new Vector4(2, 0, 0, 1);
        var threeQuartersBlack = new Vector4(0, 0, 0, 0.75f);

        var pixel = DrawAndShow(GpuPixelFormat.Rgba16Float, brightRed, threeQuartersBlack);

        Assert.InRange(pixel[0], 127, 128);
        Assert.Equal(0, pixel[1]);
    }

    [Fact]
    public void WhenItIsCleared_ThenTheClearColorIsLinear()
    {
        var pixel = DrawAndShow(GpuPixelFormat.Rgba16Float);

        Assert.InRange(pixel[0], 127, 129);
    }

    [Fact]
    public void GivenAPipelineOfAnotherFormat_WhenItIsBound_ThenItsDrawsAreSkippedWithAProblem()
    {
        var pixel = DrawAndShow(GpuPixelFormat.Rgba8Unorm, Vector4.One);

        Assert.InRange(pixel[0], 127, 129);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenItsPixelsAreRead_ThenItIsAProblem()
    {
        _colors.ReadPixels(new byte[PixelsSize]);

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenPixelsAreCopiedToIt_ThenItIsAProblem()
    {
        var commands = Gpu.CreateCommandPool().Value.Begin();

        commands.CopyToTexture(_heap, 0, _colors);

        commands.End();
        _ = Assert.Single(LogMessages.Messages);
    }

    private static GpuRenderPipeline CreatePipeline(GpuShader shader, GpuPixelFormat format)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = format,
            Blend = GpuBlend.Alpha
        };
        var pipeline = Gpu.CreateRenderPipeline(options).Value;
        shader.Destroy();
        return pipeline;
    }

    private byte[] DrawAndShow(GpuPixelFormat triangleFormat, params ReadOnlySpan<Vector4> triangleColors)
    {
        var commandPool = Gpu.CreateCommandPool().Value;
        var completion = Gpu.CreateTimeline().Value;
        var target = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var commands = commandPool.Begin();
        var colorsPass = new GpuRenderPass
        {
            ColorTarget = _colors,
            ClearColor = HalfOfTheLight
        };
        commands.BeginRenderPass(colorsPass);
        if (!triangleColors.IsEmpty)
        {
            commands.BindPipeline(CreatePipeline(Shaders.Triangle, triangleFormat));
        }

        for (var i = 0; i < triangleColors.Length; i++)
        {
            var offset = i * TriangleSize;
            WriteTriangle(offset, triangleColors[i]);
            commands.Draw(_heap.GpuAddressAt(offset), 3);
        }

        commands.EndRenderPass();

        _heap.Get<Image>(ImageOffset) = new Image
        {
            Texture = _colors.GpuId,
            Pixelated = Gpu.CreateSampler(default).Value.GpuId
        };
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = target });
        commands.BindPipeline(CreatePipeline(Shaders.Image, GpuPixelFormat.Rgba8Unorm));
        commands.Draw(_heap.GpuAddressAt(ImageOffset), 3);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);

        var pixels = new byte[PixelsSize];
        target.ReadPixels(pixels);
        var center = ((Size / 2 * Size) + (Size / 2)) * 4;
        return pixels[center..(center + 4)];
    }

    private void WriteTriangle(long offset, Vector4 color)
    {
        var verticesOffset = offset + VerticesOffset;
        ReadOnlySpan<Vector4> corners = [new(-1, -1, 0, 1), new(1, -1, 0, 1), new(0, 1, 0, 1)];
        var vertices = _heap.GetSpan<TriangleVertex>(verticesOffset, corners.Length);
        for (var i = 0; i < corners.Length; i++)
        {
            vertices[i] = new TriangleVertex
            {
                Position = corners[i],
                Color = color
            };
        }

        _heap.Get<Triangle>(offset) = new Triangle { Vertices = _heap.GetGpuSpan<TriangleVertex>(verticesOffset, corners.Length) };
    }
}
