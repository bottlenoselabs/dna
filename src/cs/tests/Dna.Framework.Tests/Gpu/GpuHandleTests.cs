// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GpuHandleTests : IDisposable
{
    private const int Size = 16;
    private const int ThreadCount = 8;
    private const int RepeatCount = 500;

    private long _liveCount;

    public void Dispose()
    {
        LogMessages.Release();
        GpuDevice.Shutdown();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void TheGpuNeedsMemoryFirst()
    {
        Memory.Shutdown();

        var initialized = GpuDevice.Initialize(default);

        Assert.True(initialized.IsError);
        Assert.Equal(ErrorCode.NotInitialized, initialized.Error.Code);
        Assert.False(GpuDevice.IsInitialized);
    }

    [Fact]
    public void ObjectsThatWereNeverMadeCanBeDestroyed()
    {
        default(GpuHeap).Destroy();
        default(GpuTexture).Destroy();
        default(GpuRenderPipeline).Destroy();
        default(GpuTimeline).Destroy();
        default(GpuCommandPool).Destroy();

        Assert.False(default(GpuHeap).IsAlive);
        Assert.False(default(GpuTexture).IsAlive);
        Assert.False(default(GpuRenderPipeline).IsAlive);
        Assert.False(default(GpuTimeline).IsAlive);
        Assert.False(default(GpuCommandPool).IsAlive);
        Assert.False(default(GpuSwapchainFrame).IsAcquired);
    }

    [Fact]
    public void ADestroyedObjectsCopiesArentAlive()
    {
        InitializeOrSkip();
        var heap = GpuDevice.CreateHeap(Size).Value;
        var texture = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var timeline = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;
        Assert.True(heap.IsAlive);
        Assert.True(texture.IsAlive);
        Assert.True(timeline.IsAlive);
        Assert.True(commandPool.IsAlive);
        var copy = heap;

        heap.Destroy();
        texture.Destroy();
        timeline.Destroy();
        commandPool.Destroy();
        copy.Destroy();

        Assert.False(copy.IsAlive);
        Assert.False(texture.IsAlive);
        Assert.False(timeline.IsAlive);
        Assert.False(commandPool.IsAlive);
        LogMessages.Capture();
        _ = Assert.Throws<NullReferenceException>(() => copy.Size);
        Assert.Contains("used after it was destroyed", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void AnOldHeapIsntTheOneThatTookItsPlace()
    {
        InitializeOrSkip();
        var old = GpuDevice.CreateHeap(Size).Value;
        old.Destroy();

        var heap = GpuDevice.CreateHeap(Size * 2).Value;
        old.Destroy();

        Assert.False(old.IsAlive);
        Assert.True(heap.IsAlive);
        Assert.Equal(Size * 2, heap.Size);
    }

    [Fact]
    public void ShuttingDownDestroysWhatIsLeft()
    {
        InitializeOrSkip();
        var heap = GpuDevice.CreateHeap(Size).Value;
        var texture = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var timeline = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;

        GpuDevice.Shutdown();

        Assert.False(heap.IsAlive);
        Assert.False(texture.IsAlive);
        Assert.False(timeline.IsAlive);
        Assert.False(commandPool.IsAlive);
        heap.Destroy();
        Assert.Equal(_liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void ObjectsCanBeMadeAndDestroyedOnManyThreads()
    {
        InitializeOrSkip();
        var wrongCount = 0;

        _ = Parallel.For(0, ThreadCount, new ParallelOptions { MaxDegreeOfParallelism = ThreadCount }, thread =>
        {
            for (var i = 0; i < RepeatCount; i++)
            {
                var size = Size * ((thread * RepeatCount) + i + 1);
                var heap = GpuDevice.CreateHeap(size).Value;
                var timeline = GpuDevice.CreateTimeline().Value;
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
        Assert.Equal(0, GpuDevice.Heaps.Count);
        Assert.Equal(0, GpuDevice.Timelines.Count);
    }

    private void InitializeOrSkip()
    {
        Memory.Allocator.Free(Memory.Allocator.Allocate(Size));
        _liveCount = Memory.Allocator.LiveCount;
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }
}
