// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GpuShaderReloadTests : IDisposable
{
    private readonly string _name = "reload-" + Guid.NewGuid().ToString("N");

    public GpuShaderReloadTests()
    {
        TestGpu.SkipUnlessItDraws();
        LogMessages.Capture();
    }

    private string CookedPath => Shaders.GetCookedPath(_name);

    private string ChangedListPath => Path.Combine(CookedAssets.Folder, _name);

    public void Dispose()
    {
        Gpu.Shutdown();
        HotReload.Shutdown();
        LogMessages.Release();
        System.IO.File.Delete(CookedPath);
        System.IO.File.Delete(ChangedListPath);
    }

    [Fact]
    public void GivenAPipeline_WhenItsShaderChanges_ThenItGetsTheShaderAgain()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        var image = Read("image");
        System.IO.File.WriteAllBytes(CookedPath, image);

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount + 1, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.IsAlive);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains(_name, message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPipelineThatCullsBackFaces_WhenItsShaderChanges_ThenItStillCullsThem()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"), GpuCull.Back);
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        var image = Read("image");
        System.IO.File.WriteAllBytes(CookedPath, image);

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount + 1, GpuShaderReloads.ReloadedCount);
        Assert.Equal(GpuCull.Back, pipeline.State.Cull);
    }

    [Fact]
    public void GivenAMultisampledPipeline_WhenItsShaderChanges_ThenItIsStillMultisampled()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"), isMultisampled: true);
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        var image = Read("image");
        System.IO.File.WriteAllBytes(CookedPath, image);

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount + 1, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.State.IsMultisampled);
    }

    [Fact]
    public void GivenAWatchedCookedFolder_WhenAShaderInItChanges_ThenTheShaderIsReloaded()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        HotReload.Initialize();
        Assert.True(DirectoryWatcher.IsStarted);

        var image = Read("image");
        System.IO.File.WriteAllBytes(CookedPath, image);
        System.IO.File.WriteAllText(ChangedListPath, "test");

        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        while (GpuShaderReloads.ReloadedCount == reloadedCount && System.Diagnostics.Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(5))
        {
            HotReload.Poll();
            GpuShaderReloads.Poll();
            System.Threading.Thread.Sleep(10);
        }

        Assert.Equal(reloadedCount + 1, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.IsAlive);
    }

    [Fact]
    public void GivenAShaderThatDidNotChange_WhenShadersAreReloaded_ThenItIsNotReloaded()
    {
        InitializeOrSkip();
        _ = CreatePipeline(Read("triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        System.IO.File.SetLastWriteTimeUtc(CookedPath, DateTime.UtcNow);

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount, GpuShaderReloads.ReloadedCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPipeline_WhenItsShaderNoLongerCompiles_ThenItKeepsTheOneFromBefore()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        System.IO.File.WriteAllBytes(CookedPath, "broken"u8.ToArray());

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.IsAlive);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("keeps the one from before", message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADestroyedPipeline_WhenItsShaderChanges_ThenItIsNotReloaded()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"));
        pipeline.Destroy();
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        System.IO.File.WriteAllBytes(CookedPath, "changed"u8.ToArray());

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount, GpuShaderReloads.ReloadedCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenThreePipelinesAndOneThatIsDestroyed_WhenTheirShaderChangesAndChangesBack_ThenTheOthersGetItTwice()
    {
        InitializeOrSkip();
        var triangle = Read("triangle");
        var first = CreatePipeline(triangle);
        var second = CreatePipeline(triangle);
        var third = CreatePipeline(triangle);
        second.Destroy();
        var reloadedCount = GpuShaderReloads.ReloadedCount;

        var image = Read("image");
        System.IO.File.WriteAllBytes(CookedPath, image);
        GpuShaderReloads.Reload();
        System.IO.File.WriteAllBytes(CookedPath, triangle);
        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount + 4, GpuShaderReloads.ReloadedCount);
        Assert.True(first.IsAlive);
        Assert.True(third.IsAlive);
    }

    private static byte[] Read(string name)
    {
        return System.IO.File.ReadAllBytes(Shaders.GetCookedPath(name));
    }

    private static void InitializeOrSkip()
    {
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private GpuRenderPipeline CreatePipeline(
        byte[] bytes,
        GpuCull cull = GpuCull.None,
        bool isMultisampled = false)
    {
        System.IO.File.WriteAllBytes(CookedPath, bytes);
        var shader = GpuShader.ReadFromFile(Encoding.UTF8.GetBytes($"Shaders/{_name}.shader"));
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuPixelFormat.Rgba8Unorm,
            Cull = cull,
            IsMultisampled = isMultisampled
        };
        var pipeline = Gpu.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        return pipeline;
    }
}
