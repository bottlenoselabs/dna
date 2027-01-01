// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GpuIdTests : IDisposable
{
    private const int Size = 16;
    private const int ThreadCount = 8;
    private const int RepeatCount = 500;

    private long _liveCount;

    public void Dispose()
    {
        LogMessages.Release();
        Gpu.Shutdown();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenNoMemory_WhenTheGpuIsInitialized_ThenItIsAnError()
    {
        Memory.Shutdown();

        var initialized = Gpu.Initialize(default);

        Assert.True(initialized.IsError);
        Assert.Equal(ErrorCode.NotInitialized, initialized.Error.Code);
        Assert.False(Gpu.IsInitialized);
    }

    [Fact]
    public void GivenObjectsThatWereNeverMade_WhenTheyAreDestroyed_ThenTheyAreNotAlive()
    {
        default(GpuHeap).Destroy();
        default(GpuTexture).Destroy();
        default(GpuSampler).Destroy();
        default(GpuRenderPipeline).Destroy();
        default(GpuTimeline).Destroy();
        default(GpuCommandPool).Destroy();

        Assert.False(default(GpuHeap).IsAlive);
        Assert.False(default(GpuTexture).IsAlive);
        Assert.False(default(GpuSampler).IsAlive);
        Assert.False(default(GpuRenderPipeline).IsAlive);
        Assert.False(default(GpuTimeline).IsAlive);
        Assert.False(default(GpuCommandPool).IsAlive);
        Assert.False(default(GpuSwapchainFrame).IsAcquired);
    }

    [Fact]
    public void GivenAGamesTexture_WhenALibraryReadsItsSize_ThenItIsTheTextures()
    {
        var texture = GamesTexture.Create(64, 32);

        var isAlive = texture.IsAlive;
        var width = isAlive ? texture.Width : 0;
        var height = isAlive ? texture.Height : 0;
        GamesTexture.Destroy();

        Assert.False(Gpu.IsInitialized);
        Assert.Equal(64, width);
        Assert.Equal(32, height);
        Assert.False(texture.IsAlive);
    }

    [Fact]
    public void GivenObjects_WhenTheyAreDestroyed_ThenTheyAndTheirCopiesAreNotAlive()
    {
        InitializeOrSkip();
        var heap = Gpu.CreateHeap(Size).Value;
        var texture = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var sampler = Gpu.CreateSampler(default).Value;
        var timeline = Gpu.CreateTimeline().Value;
        var commandPool = Gpu.CreateCommandPool().Value;
        Assert.True(heap.IsAlive);
        Assert.True(texture.IsAlive);
        Assert.True(sampler.IsAlive);
        Assert.True(timeline.IsAlive);
        Assert.True(commandPool.IsAlive);
        var copy = heap;

        heap.Destroy();
        texture.Destroy();
        sampler.Destroy();
        timeline.Destroy();
        commandPool.Destroy();
        copy.Destroy();

        Assert.False(copy.IsAlive);
        Assert.False(texture.IsAlive);
        Assert.False(sampler.IsAlive);
        Assert.False(timeline.IsAlive);
        Assert.False(commandPool.IsAlive);
        LogMessages.Capture();
        _ = Assert.Throws<NullReferenceException>(() => copy.Size);
        Assert.Contains("used after it was destroyed", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADestroyedHeap_WhenANewOneTakesItsPlace_ThenTheOldOneIsNotTheNewOne()
    {
        InitializeOrSkip();
        var old = Gpu.CreateHeap(Size).Value;
        old.Destroy();

        var heap = Gpu.CreateHeap(Size * 2).Value;
        old.Destroy();

        Assert.False(old.IsAlive);
        Assert.True(heap.IsAlive);
        Assert.Equal(Size * 2, heap.Size);
    }

    [Fact]
    public void GivenObjectsThatAreLeft_WhenTheGpuIsShutDown_ThenTheyAreDestroyed()
    {
        InitializeOrSkip();
        var heap = Gpu.CreateHeap(Size).Value;
        var texture = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var sampler = Gpu.CreateSampler(default).Value;
        var timeline = Gpu.CreateTimeline().Value;
        var commandPool = Gpu.CreateCommandPool().Value;

        Gpu.Shutdown();

        Assert.False(heap.IsAlive);
        Assert.False(texture.IsAlive);
        Assert.False(sampler.IsAlive);
        Assert.False(timeline.IsAlive);
        Assert.False(commandPool.IsAlive);
        heap.Destroy();
        Assert.Equal(_liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void WhenObjectsAreMadeAndDestroyedOnManyThreads_ThenEachIsRightAndNoneIsLeft()
    {
        InitializeOrSkip();
        var wrongCount = 0;

        _ = Parallel.For(0, ThreadCount, new ParallelOptions { MaxDegreeOfParallelism = ThreadCount }, thread =>
        {
            for (var i = 0; i < RepeatCount; i++)
            {
                var size = Size * ((thread * RepeatCount) + i + 1);
                var heap = Gpu.CreateHeap(size).Value;
                var timeline = Gpu.CreateTimeline().Value;
                if (!heap.IsAlive || heap.Size != size || !timeline.IsAlive)
                {
                    _ = Interlocked.Increment(ref wrongCount);
                }

                heap.Destroy();
                timeline.Destroy();
                if (heap.IsAlive || timeline.IsAlive)
                {
                    _ = Interlocked.Increment(ref wrongCount);
                }
            }
        });

        Assert.Equal(0, wrongCount);
        Assert.Equal(0, Gpu.Heaps.Count);
        Assert.Equal(0, Gpu.Timelines.Count);
    }

    [Fact]
    public void WhenSamplersAreMade_ThenEachHasItsOwnGpuId()
    {
        InitializeOrSkip();
        var nearest = Gpu.CreateSampler(default).Value;
        var linearOptions = new GpuSamplerOptions
        {
            Filter = GpuFilter.Linear,
            MipmapFilter = GpuMipmapFilter.Linear,
            Wrap = GpuWrap.Repeat
        };
        var linear = Gpu.CreateSampler(linearOptions).Value;

        Assert.NotEqual(0UL, nearest.GpuId);
        Assert.NotEqual(0UL, linear.GpuId);
        Assert.NotEqual(nearest.GpuId, linear.GpuId);
        nearest.Destroy();
        linear.Destroy();
    }

    private void InitializeOrSkip()
    {
        Memory.Allocator.Free(Memory.Allocator.Allocate(Size));
        _liveCount = Memory.Allocator.LiveCount;
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }
}
