// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GpuApiTests : IDisposable
{
    private const int Size = 4;

    public void Dispose()
    {
        Gpu.Shutdown();
    }

    [Fact]
    public void WhenTheGpuIsInitializedWithoutAGpu_ThenNothingIsDrawn()
    {
        var initialized = Gpu.Initialize(new GpuOptions { IsWithoutGpu = true });

        Assert.False(initialized.IsError);
        Assert.Equal(GpuApi.None, Gpu.Api);
        Assert.All(DrawAndRead(), value => Assert.Equal(0, value));
    }

    [Fact]
    public void GivenAGameWithoutAGpu_WhenAShaderIsRead_ThenItsFileIsNotOpened()
    {
        _ = Gpu.Initialize(new GpuOptions { IsWithoutGpu = true });
        LogMessages.Capture();

        var shader = GpuShader.ReadFromFile("Shaders/Missing.shader"u8);
        string[] messages = [.. LogMessages.Messages];
        LogMessages.Release();

        Assert.True(shader.Bytes.IsEmpty);
        Assert.Empty(messages);
    }

    [Fact]
    public void GivenAGameWithoutAGpu_WhenTheGpuIsShutDown_ThenTheApiIsTheBuildsAgain()
    {
        _ = Gpu.Initialize(default);
        var apiOfTheBuild = Gpu.Api;
        Gpu.Shutdown();
        _ = Gpu.Initialize(new GpuOptions { IsWithoutGpu = true });

        Gpu.Shutdown();

        Assert.Equal(apiOfTheBuild, Gpu.Api);
    }

    private static byte[] DrawAndRead()
    {
        var target = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var pool = Gpu.CreateCommandPool().Value;
        var completion = Gpu.CreateTimeline().Value;
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = new Color(255, 255, 255)
        };

        var commands = pool.Begin();
        commands.BeginRenderPass(renderPass);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);

        var pixels = new byte[Size * Size * GpuTexture.BytesPerPixel];
        pixels.AsSpan().Fill(byte.MaxValue);
        target.ReadPixels(pixels);
        return pixels;
    }
}
