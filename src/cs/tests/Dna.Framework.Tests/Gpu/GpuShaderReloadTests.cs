// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GpuShaderReloadTests : IDisposable
{
    private readonly string _name = "shaders/reload-" + Guid.NewGuid().ToString("N") + ".shader";

    public GpuShaderReloadTests()
    {
        LogMessages.Capture();
    }

    private string CookedPath => Path.Combine(Shaders.CookedFolder, _name);

    public void Dispose()
    {
        GpuDevice.Shutdown();
        Assets.StopWatching();
        LogMessages.Release();
        System.IO.File.Delete(CookedPath);
    }

    [Fact]
    public void GivenAPipeline_WhenItsShaderChanges_ThenItGetsTheShaderAgain()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        var image = Read("image");
        System.IO.File.WriteAllBytes(CookedPath, image.Length > 0 ? image : "changed"u8.ToArray());

        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount + 1, GpuShaderReloads.ReloadedCount);
        Assert.True(pipeline.IsAlive);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains(_name, message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAWatchedCookedFolder_WhenAShaderInItChanges_ThenTheShaderIsReloaded()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(Read("triangle"));
        var reloadedCount = GpuShaderReloads.ReloadedCount;
        Assets.StartWatching();
        Assert.True(DirectoryWatcher.IsStarted);

        var image = Read("image");
        System.IO.File.WriteAllBytes(CookedPath, image.Length > 0 ? image : "changed"u8.ToArray());
        var changesPath = Path.Combine(Shaders.CookedFolder, ".assets");
        System.IO.File.WriteAllText(changesPath + ".writing", "test");
        System.IO.File.Move(changesPath + ".writing", changesPath, true);

        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        while (GpuShaderReloads.ReloadedCount == reloadedCount && System.Diagnostics.Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(5))
        {
            Assets.PollCooked();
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
        TestGpu.SkipUnlessItDraws();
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
        System.IO.File.WriteAllBytes(CookedPath, image.Length > 0 ? image : "changed"u8.ToArray());
        GpuShaderReloads.Reload();
        System.IO.File.WriteAllBytes(CookedPath, triangle);
        GpuShaderReloads.Reload();

        Assert.Equal(reloadedCount + 4, GpuShaderReloads.ReloadedCount);
        Assert.True(first.IsAlive);
        Assert.True(third.IsAlive);
    }

    private static byte[] Read(string name)
    {
        return System.IO.File.ReadAllBytes(Path.Combine(Shaders.CookedFolder, "shaders", name + ".shader"));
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
