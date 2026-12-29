// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using Process = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GpuApiTests : IDisposable
{
    private const int Size = 4;

    public void Dispose()
    {
        GpuDevice.Shutdown();
    }

    [Fact]
    public void WhenTheGpuIsInitializedWithoutAGpu_ThenNothingIsDrawn()
    {
        var initialized = GpuDevice.Initialize(new GpuOptions { Api = GpuApi.None });

        Assert.False(initialized.IsError);
        Assert.Equal(GpuApi.None, GpuDevice.Api);
        Assert.All(DrawAndRead(), value => Assert.Equal(0, value));
    }

    [Fact]
    public void GivenAGameWithoutAGpu_WhenAShaderIsRead_ThenItsFileIsNotOpened()
    {
        _ = GpuDevice.Initialize(new GpuOptions { Api = GpuApi.None });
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
        _ = GpuDevice.Initialize(default);
        var apiOfTheBuild = GpuDevice.Api;
        GpuDevice.Shutdown();
        _ = GpuDevice.Initialize(new GpuOptions { Api = GpuApi.None });

        GpuDevice.Shutdown();

        Assert.Equal(apiOfTheBuild, GpuDevice.Api);
    }

    [Fact]
    public void GivenAMac_WhenTheGpuIsInitializedWithVulkan_ThenItDraws()
    {
        InitializeWithVulkanOnAMac();

        Assert.Equal(GpuApi.Vulkan, GpuDevice.Api);
        Assert.All(DrawAndRead(), value => Assert.Equal(byte.MaxValue, value));
    }

    [Fact]
    public void GivenVulkanAfterMetal_WhenTheGpusMemoryIsRead_ThenItDoesNotSayHowMuchIsUsed()
    {
        _ = GpuDevice.Initialize(default);
        _ = GpuMemoryInfo.Current.IsKnown;
        GpuDevice.Shutdown();
        InitializeWithVulkanOnAMac();

        var gpu = GpuMemoryInfo.Current;

        Assert.True(gpu.IsKnown);
        Assert.Equal(0, gpu.GetUsed());
    }

    [Fact]
    public void WhenTheGpuIsInitializedWithAnApiThatTheBuildDoesNotHave_ThenItIsAnError()
    {
        var initialized = GpuDevice.Initialize(new GpuOptions { Api = GpuApi.WebGpu });

        Assert.True(initialized.IsError);
        Assert.Equal(ErrorCode.NotSupported, initialized.Error.Code);
        Assert.False(GpuDevice.IsInitialized);
    }

    [Fact]
    public async Task WhenAGameIsStartedWithoutAGpu_ThenItsGpuIsNone()
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, ["--gpu-api", "None"]) { UseShellExecute = false };
        start.Environment[WithoutGpuProcess.Variable] = "1";

        using var process = Process.Start(start)!;
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(WithoutGpuGame.WithoutGpu, process.ExitCode);
    }

    private static void InitializeWithVulkanOnAMac()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS() && TestGpu.Draws, "Only a build for macOS has Vulkan beside its own graphics API.");
        Assert.SkipUnless(VulkanFunctions.LoadGlobal(), "This computer has no Vulkan driver.");
        var initialized = GpuDevice.Initialize(new GpuOptions { Api = GpuApi.Vulkan });
        Assert.False(initialized.IsError);
    }

    private static byte[] DrawAndRead()
    {
        var target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var pool = GpuDevice.CreateCommandPool().Value;
        var completion = GpuDevice.CreateTimeline().Value;
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = Vector4.One
        };

        var commands = pool.Begin();
        commands.BeginRenderPass(renderPass);
        commands.EndRenderPass();
        commands.End();
        GpuDevice.Submit(commands, completion, 1);
        completion.Wait(1);

        var pixels = new byte[Size * Size * GpuTexture.BytesPerPixel];
        pixels.AsSpan().Fill(1);
        target.ReadPixels(pixels);
        return pixels;
    }
}
