// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class ShadowTests : IDisposable
{
    private const int Size = 8;
    private const int ShadowMapSize = 16;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 4096;
    private const long CornersOffset = 512;
    private const float CasterDepth = 0.75f;
    private const float ReceiverDepth = 0.5f;
    private const uint Red = 0xFF0000FF;
    private const uint Black = 0xFF000000;

    private GpuHeap _heap;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private GpuTexture _shadowMap;
    private GpuSampler _comparison;
    private GpuRenderPipeline _caster;
    private GpuRenderPipeline _receiver;

    public ShadowTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenADepthOnlyRenderPass_WhenALaterOneReadsItsDepth_ThenThereIsAShadow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var commands = _commandPool.Begin();
        BeginShadowPass(commands, isDepthKept: true);
        commands.BindPipeline(_caster);
        commands.Draw(_heap.GpuAddressAt(0), 6);
        commands.EndRenderPass();
        BeginColorPass(commands);
        commands.BindPipeline(_receiver);
        commands.Draw(_heap.GpuAddressAt(0), 3);
        commands.EndRenderPass();

        AssertHalves(Finish(commands), Black, Red);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenADepthOnlyRenderPassDoesNotKeepItsDepth_ThenItIsAProblem()
    {
        InitializeOrSkip();

        var commands = _commandPool.Begin();
        BeginShadowPass(commands, isDepthKept: false);
        commands.EndRenderPass();
        _ = Finish(commands);

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPipelineWithoutColor_WhenItDrawsInARenderPassWithColor_ThenItIsAProblem()
    {
        InitializeOrSkip();

        var commands = _commandPool.Begin();
        BeginColorPass(commands);
        commands.BindPipeline(_caster);
        commands.Draw(_heap.GpuAddressAt(0), 6);
        commands.EndRenderPass();

        var pixels = Finish(commands);
        if (TestGpu.Draws)
        {
            AssertHalves(pixels, Black, Black);
        }

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPipelineWithColor_WhenItDrawsInARenderPassWithoutColor_ThenItIsAProblem()
    {
        InitializeOrSkip();

        var commands = _commandPool.Begin();
        BeginShadowPass(commands, isDepthKept: true);
        commands.BindPipeline(_receiver);
        commands.Draw(_heap.GpuAddressAt(0), 3);
        commands.EndRenderPass();
        _ = Finish(commands);

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenAPipelineIsMadeWithADepthFormatAsItsColorFormat_ThenItIsAnError()
    {
        InitializeOrSkip();

        var created = CreatePipeline("receiverMain"u8, "litMain"u8, GpuFormat.Depth32Float, GpuCompare.None);

        Assert.True(created.IsError);
        Assert.Equal(ErrorCode.NotSupported, created.Error.Code);
    }

    [Fact]
    public void WhenAPipelineWithAColorFormatIsMadeWithoutAFragmentEntryPoint_ThenItIsAnError()
    {
        InitializeOrSkip();

        var created = CreatePipeline("receiverMain"u8, default, GpuFormat.Rgba8Unorm, GpuCompare.None);

        Assert.True(created.IsError);
        Assert.Equal(ErrorCode.NotFound, created.Error.Code);
    }

    [Fact]
    public void WhenAPipelineIsMadeWithoutColorOrDepth_ThenItIsAnError()
    {
        InitializeOrSkip();

        var created = CreatePipeline("casterMain"u8, default, GpuFormat.None, GpuCompare.None);

        Assert.True(created.IsError);
        Assert.Equal(ErrorCode.NotSupported, created.Error.Code);
    }

    private static Result<GpuRenderPipeline> CreatePipeline(
        ReadOnlySpan<byte> vertexEntryPoint,
        ReadOnlySpan<byte> fragmentEntryPoint,
        GpuFormat colorFormat,
        GpuCompare depthCompare)
    {
        var shader = Shaders.Shadow;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = vertexEntryPoint,
            FragmentEntryPoint = fragmentEntryPoint,
            ColorFormat = colorFormat,
            DepthCompare = depthCompare,
            IsDepthWritten = depthCompare != GpuCompare.None
        };
        var created = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        return created;
    }

    private static void AssertHalves(
        uint[] pixels,
        uint left,
        uint right)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(x < Size / 2 ? left : right, pixels[(y * Size) + x]);
            }
        }
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _heap = GpuDevice.CreateHeap(HeapSize).Value;
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        _shadowMap = GpuDevice.CreateRenderTexture(ShadowMapSize, ShadowMapSize, GpuFormat.Depth32Float).Value;
        var samplerOptions = new GpuSamplerOptions { DepthCompare = GpuCompare.GreaterOrEqual };
        _comparison = GpuDevice.CreateSampler(samplerOptions).Value;
        _caster = CreatePipeline("casterMain"u8, default, GpuFormat.None, GpuCompare.Greater).Value;
        _receiver = CreatePipeline("receiverMain"u8, "litMain"u8, GpuFormat.Rgba8Unorm, GpuCompare.None).Value;

        Vector4[] corners =
        [
            new(-1, -1, CasterDepth, 1),
            new(0, -1, CasterDepth, 1),
            new(-1, 1, CasterDepth, 1),
            new(-1, 1, CasterDepth, 1),
            new(0, -1, CasterDepth, 1),
            new(0, 1, CasterDepth, 1)
        ];
        corners.CopyTo(_heap.GetSpan<Vector4>(CornersOffset, corners.Length));
        _heap.Get<Shadow>(0) = new Shadow
        {
            CasterCorners = _heap.GetGpuSpan<Vector4>(CornersOffset, corners.Length),
            ShadowMap = _shadowMap.GpuId,
            Comparison = _comparison.GpuId,
            ReceiverDepth = ReceiverDepth,
            ImageSize = Size
        };
    }

    private void BeginShadowPass(GpuCommands commands, bool isDepthKept)
    {
        var renderPass = new GpuRenderPass
        {
            DepthTarget = _shadowMap,
            IsDepthKept = isDepthKept
        };
        commands.BeginRenderPass(renderPass);
    }

    private void BeginColorPass(GpuCommands commands)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
    }

    private uint[] Finish(GpuCommands commands)
    {
        commands.End();
        GpuDevice.Submit(commands, _completion, 1);
        _completion.Wait(1);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
