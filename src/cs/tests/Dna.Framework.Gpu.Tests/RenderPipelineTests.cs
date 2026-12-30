// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class RenderPipelineTests : IDisposable
{
    public void Dispose()
    {
        GpuDevice.Shutdown();
    }

    [Theory]
    [InlineData("vertexMain", "fragmentMain", ErrorCode.None)]
    [InlineData("missing", "fragmentMain", ErrorCode.NotFound)]
    [InlineData("vertexMain", "missing", ErrorCode.NotFound)]
    [InlineData("fragmentMain", "vertexMain", ErrorCode.NotFound)]
    public void WhenAPipelineIsMade_ThenItsEntryPointsHaveToBeInTheShader(
        string vertexEntryPoint,
        string fragmentEntryPoint,
        ErrorCode expected)
    {
        Assert.SkipWhen(expected != ErrorCode.None && !TestGpu.Draws, "The tests run without a GPU, so shaders aren't compiled.");
        InitializeOrSkip();
        var shader = Shaders.Triangle;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = System.Text.Encoding.UTF8.GetBytes(vertexEntryPoint),
            FragmentEntryPoint = System.Text.Encoding.UTF8.GetBytes(fragmentEntryPoint),
            ColorFormat = GpuFormat.Rgba8Unorm
        };

        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();

        Assert.Equal(expected, pipeline.IsError ? pipeline.Error.Code : ErrorCode.None);
    }

    [Fact]
    public void GivenAShaderThatDoesNotCompile_WhenAPipelineIsMade_ThenItIsAnError()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var shader = GpuShader.FromBytes("vertex"u8);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };

        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();

        Assert.True(pipeline.IsError);
        Assert.Equal(ErrorCode.NotParsed, pipeline.Error.Code);
    }

    [Fact]
    public void GivenAShaderWithoutBytes_WhenAPipelineIsMade_ThenItIsAnError()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = default,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };

        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions);

        Assert.True(pipeline.IsError);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }
}
