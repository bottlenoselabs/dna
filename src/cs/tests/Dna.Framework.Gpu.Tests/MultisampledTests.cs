// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class MultisampledTests : IDisposable
{
    private const int Size = 16;
    private const int PixelsSize = Size * Size * 4;
    private const int SampleCount = 4;
    private const long HeapSize = 4096;
    private const long TriangleSize = 512;
    private const long VerticesOffset = 256;
    private const long ImageOffset = 3072;
    private const float Far = 0.25f;
    private const float Near = 0.75f;

    private static readonly Vector4 Red = new(1, 0, 0, 1);
    private static readonly Vector4 Green = new(0, 1, 0, 1);
    private static readonly Color Black = new(0, 0, 0);
    private static readonly Vector2[] HalfWithSlantedEdge = [new(-1, -1), new(0.3f, -1), new(-1, 3)];
    private static readonly Vector2[] Everything = [new(-1, -1), new(3, -1), new(-1, 3)];

    private readonly GpuHeap _heap;
    private readonly GpuTimeline _completion;
    private readonly GpuCommands _commands;
    private readonly GpuTexture _image;
    private readonly GpuTexture _color;
    private readonly GpuTexture _depth;
    private int _triangleCount;

    public MultisampledTests()
    {
        LogMessages.Capture();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _heap = Gpu.CreateHeap(HeapSize).Value;
        _completion = Gpu.CreateTimeline().Value;
        _commands = Gpu.CreateCommandPool().Value.Begin();
        _image = CreateTexture(GpuPixelFormat.Rgba8Unorm, isMultisampled: false);
        _color = CreateTexture(GpuPixelFormat.Rgba8Unorm, isMultisampled: true);
        _depth = CreateTexture(GpuPixelFormat.Depth32Float, isMultisampled: true);
    }

    public void Dispose()
    {
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAnEdgeIsDrawn_ThenItsPixelsHaveTheShareOfTheSamplesThatItCovers()
    {
        TestGpu.SkipUnlessItDraws();

        BeginRenderPass(_color, _image, default);
        _commands.BindPipeline(CreatePipeline(GpuPixelFormat.Rgba8Unorm, isMultisampled: true));
        DrawTriangle(HalfWithSlantedEdge, Red, Near);
        _commands.EndRenderPass();

        var reds = GetChannel(Finish(), 0);
        int[] shares = [0, 64, 128, 191, 255];
        Assert.All(reds, red => Assert.Contains(shares, share => Math.Abs(share - red) <= 1));
        Assert.Contains(reds, static red => red is (> 60 and < 68) or (> 187 and < 195));
        Assert.Contains(0, reds);
        Assert.Contains(255, reds);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenANearEdge_WhenSomethingFartherIsDrawnAfterIt_ThenEachSampleHasItsOwnDepth()
    {
        TestGpu.SkipUnlessItDraws();

        BeginRenderPass(_color, _image, _depth);
        _commands.BindPipeline(CreatePipeline(GpuPixelFormat.Rgba8Unorm, isMultisampled: true, GpuCompare.Greater));
        DrawTriangle(HalfWithSlantedEdge, Red, Near);
        DrawTriangle(Everything, Green, Far);
        _commands.EndRenderPass();

        var pixels = Finish();
        var reds = GetChannel(pixels, 0);
        var greens = GetChannel(pixels, 1);
        for (var i = 0; i < reds.Length; i++)
        {
            Assert.InRange(reds[i] + greens[i], 254, 256);
        }

        Assert.Contains(reds, static red => red is > 10 and < 245);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenColorsBrighterThanWhite_WhenALaterRenderPassSamplesTheResolveTarget_ThenItHasThem()
    {
        TestGpu.SkipUnlessItDraws();
        var bright = CreateTexture(GpuPixelFormat.Rgba16Float, isMultisampled: false);
        var brightMultisampled = CreateTexture(GpuPixelFormat.Rgba16Float, isMultisampled: true);
        _heap.Get<Image>(ImageOffset) = new Image
        {
            Texture = bright.GpuId,
            Pixelated = Gpu.CreateSampler(default).Value.GpuId
        };

        BeginRenderPass(brightMultisampled, bright, default);
        _commands.BindPipeline(CreatePipeline(GpuPixelFormat.Rgba16Float, isMultisampled: true));
        DrawTriangle(HalfWithSlantedEdge, Red * SampleCount, Near);
        _commands.EndRenderPass();
        _commands.BeginRenderPass(new GpuRenderPass { ColorTarget = _image });
        _commands.BindPipeline(CreatePipeline(Shaders.Image, GpuPixelFormat.Rgba8Unorm, isMultisampled: false, GpuCompare.None));
        _commands.Draw(_heap.GpuAddressAt(ImageOffset), 3);
        _commands.EndRenderPass();

        var reds = GetChannel(Finish(), 0);
        Assert.All(reds, static red => Assert.True(red is 0 or 255));
        Assert.Contains(0, reds);
        Assert.Contains(255, reds);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenAPipelineWithOtherSamplesThanTheRenderPass_WhenItIsBound_ThenItsDrawsAreSkippedWithAProblem(bool isPipelineMultisampled)
    {
        var color = isPipelineMultisampled ? _image : _color;
        BeginRenderPass(color, isPipelineMultisampled ? default : _image, default);

        _commands.BindPipeline(CreatePipeline(GpuPixelFormat.Rgba8Unorm, isPipelineMultisampled));

        DrawTriangle(Everything, Red, Near);
        _commands.EndRenderPass();
        Assert.All(GetChannel(Finish(), 0), static red => Assert.Equal(0, red));
        _ = Assert.Single(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Size, GpuPixelFormat.None, false)]
    [InlineData(Size * 2, GpuPixelFormat.Rgba8Unorm, false)]
    [InlineData(Size, GpuPixelFormat.Bgra8Srgb, false)]
    [InlineData(Size, GpuPixelFormat.Rgba8Unorm, true)]
    public void GivenAResolveTargetThatDoesNotMatch_WhenARenderPassBegins_ThenItIsAProblem(
        int width,
        GpuPixelFormat format,
        bool isMultisampled)
    {
        var resolveTarget = format == GpuPixelFormat.None ? default : Gpu.CreateRenderTexture(width, Size, format, isMultisampled).Value;

        BeginRenderPass(_color, resolveTarget, default);

        _commands.EndRenderPass();
        _ = Finish();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAColorTargetThatIsNotMultisampled_WhenARenderPassHasAResolveTarget_ThenItIsAProblem()
    {
        var resolveTarget = CreateTexture(GpuPixelFormat.Rgba8Unorm, isMultisampled: false);

        BeginRenderPass(_image, resolveTarget, default);

        _commands.EndRenderPass();
        _ = Finish();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenADepthTargetWithOtherSamplesThanTheColorTarget_WhenARenderPassBegins_ThenItIsAProblem(bool isDepthMultisampled)
    {
        var depth = CreateTexture(GpuPixelFormat.Depth32Float, isDepthMultisampled);

        BeginRenderPass(isDepthMultisampled ? _image : _color, isDepthMultisampled ? default : _image, depth);

        _commands.EndRenderPass();
        _ = Finish();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAMultisampledDepthTarget_WhenItIsKept_ThenItIsAProblem()
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ResolveTarget = _image,
            DepthTarget = _depth,
            IsDepthKept = true
        };

        _commands.BeginRenderPass(renderPass);

        _commands.EndRenderPass();
        _ = Finish();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenItIsCopiedTo_ThenItIsAProblem()
    {
        _commands.CopyToTexture(_heap, 0, _color);

        _ = Finish();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenItsPixelsAreRead_ThenItIsAProblem()
    {
        _color.ReadPixels(new byte[PixelsSize]);

        _ = Finish();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenItIsMade_ThenShadersCannotReadIt()
    {
        var textures = new[] { _color, _depth };

        Assert.All(textures, static texture => Assert.Equal(0ul, texture.GpuId));
        Assert.All(textures, static texture => Assert.True(texture.IsMultisampled));
        Assert.False(_image.IsMultisampled);
        _commands.End();
    }

    private static GpuTexture CreateTexture(GpuPixelFormat format, bool isMultisampled)
    {
        return Gpu.CreateRenderTexture(Size, Size, format, isMultisampled).Value;
    }

    private static GpuRenderPipeline CreatePipeline(
        GpuPixelFormat format,
        bool isMultisampled,
        GpuCompare depthCompare = GpuCompare.None)
    {
        return CreatePipeline(Shaders.Triangle, format, isMultisampled, depthCompare);
    }

    private static GpuRenderPipeline CreatePipeline(
        GpuShader shader,
        GpuPixelFormat format,
        bool isMultisampled,
        GpuCompare depthCompare)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = format,
            IsMultisampled = isMultisampled,
            DepthCompare = depthCompare,
            IsDepthWritten = depthCompare != GpuCompare.None
        };
        var pipeline = Gpu.CreateRenderPipeline(options).Value;
        shader.Destroy();
        return pipeline;
    }

    private static int[] GetChannel(byte[] pixels, int channel)
    {
        var values = new int[pixels.Length / 4];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = pixels[(i * 4) + channel];
        }

        return values;
    }

    private void BeginRenderPass(
        GpuTexture colorTarget,
        GpuTexture resolveTarget,
        GpuTexture depthTarget)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = colorTarget,
            ClearColor = Black,
            ResolveTarget = resolveTarget,
            DepthTarget = depthTarget
        };
        _commands.BeginRenderPass(renderPass);
    }

    private void DrawTriangle(
        ReadOnlySpan<Vector2> corners,
        Vector4 color,
        float depth)
    {
        var offset = _triangleCount * TriangleSize;
        _triangleCount++;
        var vertices = _heap.GetSpan<TriangleVertex>(offset + VerticesOffset, corners.Length);
        for (var i = 0; i < corners.Length; i++)
        {
            vertices[i] = new TriangleVertex
            {
                Position = new Vector4(corners[i], depth, 1),
                Color = color
            };
        }

        _heap.Get<Triangle>(offset) = new Triangle { Vertices = _heap.GetGpuSpan<TriangleVertex>(offset + VerticesOffset, corners.Length) };
        _commands.Draw(_heap.GpuAddressAt(offset), corners.Length);
    }

    private byte[] Finish()
    {
        _commands.End();
        Gpu.Submit(_commands, _completion, 1);
        _completion.Wait(1);
        var pixels = new byte[PixelsSize];
        _image.ReadPixels(pixels);
        return pixels;
    }
}
