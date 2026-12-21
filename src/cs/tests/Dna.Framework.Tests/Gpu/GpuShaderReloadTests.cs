// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GpuShaderReloadTests : IDisposable
{
    private readonly string _name = "Shaders/Reload-" + Guid.NewGuid().ToString("N") + ".shader";

    public GpuShaderReloadTests()
    {
        LogMessages.Capture();
    }

    private string CookedPath => Path.Combine(Shaders.CookedFolder, _name);

    public void Dispose()
    {
        GpuDevice.Shutdown();
        Files.StopWatchingAssets();
        LogMessages.Release();
        System.IO.File.Delete(CookedPath);
    }

    [Fact]
    public void APipelineGetsItsShaderAgainWhenTheShaderChanges()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("Triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        var picture = Read("Picture");
        System.IO.File.WriteAllBytes(CookedPath, picture.Length > 0 ? picture : "changed"u8.ToArray());

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount + 1, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.IsAlive);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains(_name, message, StringComparison.Ordinal);
    }

    [Fact]
    public void ABeganFrameReloadsAShaderWhenTheCookedFolderWatcher()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("Triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        Files.StartWatchingAssets();
        Assert.True(FolderWatcher.IsStarted);
        var picture = Read("Picture");
        System.IO.File.WriteAllBytes(CookedPath, picture.Length > 0 ? picture : "changed"u8.ToArray());
        var changesPath = Path.Combine(Shaders.CookedFolder, ".cooked");
        System.IO.File.WriteAllText(changesPath + ".writing", "test");
        System.IO.File.Move(changesPath + ".writing", changesPath, true);

        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        while (GpuShaderReloads.ReloadedCount == reloadedCount && System.Diagnostics.Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(5))
        {
            Files.PollAssets();
            GpuShaderReloads.Poll();
            System.Threading.Thread.Sleep(10);
        }

        Assert.Equal(reloadedCount + 1, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.IsAlive);
    }

    [Fact]
    public void AShaderThatDoesntChangeIsntReloaded()
    {
        InitializeOrSkip();
        _ = CreatePipeline(Read("Triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        System.IO.File.SetLastWriteTimeUtc(CookedPath, DateTime.UtcNow);

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount, GpuShaderReloads.ReloadedCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AShaderThatDoesntCompileKeepsThePipelineFromBefore()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("Triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        System.IO.File.WriteAllBytes(CookedPath, "broken"u8.ToArray());

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.IsAlive);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("keeps the one from before", message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADestroyedPipelineIsntReloaded()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("Triangle"));
        pipeline.Destroy();
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        System.IO.File.WriteAllBytes(CookedPath, "changed"u8.ToArray());

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount, GpuShaderReloads.ReloadedCount);
        Assert.Empty(LogMessages.Messages);
    }

    private static byte[] Read(string name)
    {
        return System.IO.File.ReadAllBytes(Path.Combine(Shaders.CookedFolder, "Shaders", name + ".shader"));
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private GpuRenderPipeline CreatePipeline(byte[] bytes)
    {
        System.IO.File.WriteAllBytes(CookedPath, bytes);
        var shader = GpuShader.ReadFromFile(Encoding.UTF8.GetBytes(_name));
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        return pipeline;
    }
}
