// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class ComputeTests : IDisposable
{
    private const int ValueCount = 256;
    private const int GroupSize = 64;
    private const int Size = 12;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 8192;
    private const long SecondArgumentsOffset = 256;
    private const long VerticesOffset = 1024;
    private const long ValuesOffset = 4096;

    private GpuHeap _heap;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;

    public ComputeTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAComputeShaderRuns_ThenItWritesThroughItsArguments()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline("add"u8);
        var values = WriteValues();
        const int count = GroupSize + 1;
        var arguments = WriteArguments(0, count, 7);

        var commands = _commandPool.Begin();
        commands.Compute(pipeline, arguments, count);
        Finish(commands);

        for (var i = 0; i < ValueCount; i++)
        {
            Assert.Equal((uint)(i < count ? (i * 2) + 7 : i), values[i]);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, GroupSize)]
    [InlineData(GroupSize, GroupSize)]
    [InlineData(GroupSize + 1, GroupSize * 2)]
    public void WhenAComputeShaderRunsForACount_ThenItRunsInWholeGroups(int count, int expectedRuns)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline("countRuns"u8);
        var values = _heap.GetSpan<uint>(ValuesOffset, ValueCount);
        values.Clear();

        var commands = _commandPool.Begin();
        commands.Compute(pipeline, WriteArguments(0, ValueCount, 0), count);
        Finish(commands);

        Assert.Equal(expectedRuns, values.Length - values.Count(0u));
    }

    [Fact]
    public void WhenComputesFollowEachOther_ThenEachSeesWhatTheOneBeforeWrote()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline("add"u8);
        var values = WriteValues();
        var addOne = WriteArguments(0, ValueCount, 1);
        var addTwo = WriteArguments(SecondArgumentsOffset, ValueCount, 2);

        var commands = _commandPool.Begin();
        for (var i = 0; i < 4; i++)
        {
            commands.Compute(pipeline, addOne, ValueCount);
            commands.Compute(pipeline, addTwo, ValueCount);
        }

        Finish(commands);

        for (var i = 0; i < ValueCount; i++)
        {
            var expected = (uint)i;
            for (var j = 0; j < 4; j++)
            {
                expected = (((expected * 2) + 1) * 2) + 2;
            }

            Assert.Equal(expected, values[i]);
        }
    }

    [Fact]
    public void WhenAComputeShaderWritesVertices_ThenADrawSeesThem()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var moveCorners = CreatePipeline("makeTriangle"u8, 3);
        var target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var shader = Shaders.Triangle;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };
        var drawTriangle = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        _heap.GetSpan<TriangleVertex>(VerticesOffset, 3).Clear();
        _heap.Get<Numbers>(0) = new Numbers { Vertices = _heap.GetGpuSpan<Vector4>(VerticesOffset, 6) };
        _heap.Get<Triangle>(SecondArgumentsOffset) = new Triangle { Vertices = _heap.GetGpuSpan<TriangleVertex>(VerticesOffset, 3) };

        var commands = _commandPool.Begin();
        commands.Compute(moveCorners, _heap.GpuAddressAt(0), 3);
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = target });
        commands.BindPipeline(drawTriangle);
        commands.Draw(_heap.GpuAddressAt(SecondArgumentsOffset), 3);
        commands.EndRenderPass();
        Finish(commands);

        var pixels = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(pixels);
        Assert.All(pixels, static value => Assert.Equal(byte.MaxValue, value));
    }

    [Fact]
    public void WhenAComputeShaderWritesATexture_ThenADrawSeesIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var paint = CreatePipeline("paint"u8, 8, 8);
        var textureOptions = new GpuTextureOptions
        {
            Width = Size,
            Height = Size,
            Format = GpuFormat.Rgba8Unorm,
            IsWrittenByShaders = true
        };
        var texture = GpuDevice.CreateTexture(textureOptions).Value;
        var target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var shader = Shaders.Image;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };
        var drawImage = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var pixelated = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Nearest }).Value;
        _heap.Get<Numbers>(0) = new Numbers { Texture = texture.GpuId };
        _heap.Get<Image>(SecondArgumentsOffset) = new Image
        {
            Texture = texture.GpuId,
            Pixelated = pixelated.GpuId
        };

        var commands = _commandPool.Begin();
        commands.Compute(paint, _heap.GpuAddressAt(0), Size, Size);
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = target });
        commands.BindPipeline(drawImage);
        commands.Draw(_heap.GpuAddressAt(SecondArgumentsOffset), 3);
        commands.EndRenderPass();
        Finish(commands);

        var pixels = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(pixels);
        for (var i = 0; i < Size * Size; i++)
        {
            Assert.Equal(i % Size, pixels[i * BytesPerPixel]);
            Assert.Equal(i / Size, pixels[(i * BytesPerPixel) + 1]);
            Assert.Equal(byte.MaxValue, pixels[(i * BytesPerPixel) + 3]);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenACountBelowZeroOrInARenderPassIsComputed_ThenEachIsAProblemAndNothingRuns()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline("add"u8);
        var values = WriteValues();
        var arguments = WriteArguments(0, ValueCount, 1);
        var target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;

        var commands = _commandPool.Begin();
        commands.Compute(pipeline, arguments, -1);
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = target });
        commands.Compute(pipeline, arguments, ValueCount);
        commands.EndRenderPass();
        Finish(commands);

        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.Equal(5u, values[5]);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("vertexMain")]
    public void GivenAnEntryPointThatIsNotAComputeFunction_WhenAPipelineIsMade_ThenItIsAnError(string entryPoint)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var shader = Shaders.Numbers;
        var pipelineOptions = new GpuComputePipelineOptions
        {
            Shader = shader,
            EntryPoint = System.Text.Encoding.UTF8.GetBytes(entryPoint),
            GroupWidth = GroupSize
        };

        var pipeline = GpuDevice.CreateComputePipeline(pipelineOptions);
        shader.Destroy();

        Assert.True(pipeline.IsError);
        Assert.Equal(ErrorCode.NotFound, pipeline.Error.Code);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 1)]
    [InlineData(8, -8)]
    [InlineData(1025, 1)]
    [InlineData(64, 32)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public void GivenAGroupSizeThatCannotWork_WhenAPipelineIsMade_ThenItIsAnError(int width, int height)
    {
        InitializeOrSkip();
        var shader = Shaders.Numbers;
        var pipelineOptions = new GpuComputePipelineOptions
        {
            Shader = shader,
            EntryPoint = "add"u8,
            GroupWidth = width,
            GroupHeight = height
        };

        var pipeline = GpuDevice.CreateComputePipeline(pipelineOptions);
        shader.Destroy();

        Assert.True(pipeline.IsError);
        Assert.Equal(ErrorCode.OutOfRange, pipeline.Error.Code);
    }

    [Fact]
    public void GivenAShaderThatDoesNotCompile_WhenAPipelineIsMade_ThenItIsAnError()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var shader = GpuShader.FromBytes("kernel"u8);
        var pipelineOptions = new GpuComputePipelineOptions
        {
            Shader = shader,
            EntryPoint = "computeMain"u8,
            GroupWidth = GroupSize
        };

        var pipeline = GpuDevice.CreateComputePipeline(pipelineOptions);
        shader.Destroy();

        Assert.True(pipeline.IsError);
        Assert.Equal(ErrorCode.NotParsed, pipeline.Error.Code);
    }

    [Fact]
    public void GivenAPipeline_WhenItIsDestroyed_ThenItsCopyIsNotAlive()
    {
        InitializeOrSkip();
        default(GpuComputePipeline).Destroy();
        var pipeline = CreatePipeline("add"u8);
        var copy = pipeline;
        Assert.True(copy.IsAlive);

        pipeline.Destroy();
        pipeline.Destroy();

        Assert.False(copy.IsAlive);
    }

    [Fact]
    public void WhenAnSrgbTextureThatShadersWriteIsMade_ThenItIsAnError()
    {
        InitializeOrSkip();
        var textureOptions = new GpuTextureOptions
        {
            Width = Size,
            Height = Size,
            Format = GpuFormat.Rgba8Srgb,
            IsWrittenByShaders = true
        };

        var texture = GpuDevice.CreateTexture(textureOptions);

        Assert.True(texture.IsError);
        Assert.Equal(ErrorCode.NotSupported, texture.Error.Code);
    }

    private static GpuComputePipeline CreatePipeline(
        ReadOnlySpan<byte> entryPoint,
        int groupWidth = GroupSize,
        int groupHeight = 1)
    {
        var shader = Shaders.Numbers;
        var pipelineOptions = new GpuComputePipelineOptions
        {
            Shader = shader,
            EntryPoint = entryPoint,
            GroupWidth = groupWidth,
            GroupHeight = groupHeight
        };
        var created = GpuDevice.CreateComputePipeline(pipelineOptions);
        shader.Destroy();
        return created.Value;
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _heap = GpuDevice.CreateHeap(HeapSize).Value;
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
    }

    private Span<uint> WriteValues()
    {
        var values = _heap.GetSpan<uint>(ValuesOffset, ValueCount);
        for (var i = 0; i < ValueCount; i++)
        {
            values[i] = (uint)i;
        }

        return values;
    }

    private ulong WriteArguments(
        long offset,
        int count,
        uint added)
    {
        _heap.Get<Numbers>(offset) = new Numbers
        {
            Values = _heap.GetGpuSpan<uint>(ValuesOffset, count),
            Added = added
        };
        return _heap.GpuAddressAt(offset);
    }

    private void Finish(GpuCommands commands)
    {
        commands.End();
        GpuDevice.Submit(commands, _completion, 1);
        _completion.Wait(1);
    }
}
