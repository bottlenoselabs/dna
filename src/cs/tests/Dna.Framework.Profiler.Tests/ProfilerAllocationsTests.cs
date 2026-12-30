// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerAllocationsTests : IDisposable
{
    private const long Megabyte = MemoryOptions.Megabyte;

    public ProfilerAllocationsTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        Profiler.Stop();
        ProfiledFrames.MarkNext();
        LogMessages.Release();
    }

    [Fact]
    public void WhenABlockAllocates_ThenItIsListedWithItsAllocationsAndBytes()
    {
        var heap = Memory.Heap;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            var small = heap.Allocate(64);
            var large = heap.Allocate(128);
            Profiler.End();
            Profiler.Begin("Draw"u8);
            Profiler.End();
            heap.Free(small);
            heap.Free(large);
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame 2 192", "  Step 2 192", "  Draw 0 0"], ListBlocks());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenABlockAllocatesInEveryOtherFrame_ThenItsAllocationsAreAveraged()
    {
        var heap = Memory.Heap;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            if (frame % 2 == 0)
            {
                var block = heap.Allocate(64);
                heap.Free(block);
            }

            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame 0.5 32", "  Step 0.5 32"], ListBlocks());
    }

    [Fact]
    public void WhenABlocksChildAndTheFrameAllocate_ThenEachCountsWhatIsInsideOfIt()
    {
        var heap = Memory.Heap;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            var step = heap.Allocate(64);
            Profiler.Begin("Air"u8);
            var air = heap.Allocate(128);
            Profiler.End();
            Profiler.End();
            var outside = heap.Allocate(256);
            heap.Free(step);
            heap.Free(air);
            heap.Free(outside);
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame 3 448", "  Step 2 192", "    Air 1 128"], ListBlocks());
    }

    [Fact]
    public void WhenAnAllocatorAHeapAndAPoolAllocate_ThenAllAreCounted()
    {
        var allocator = Memory.Allocator;
        var heap = Memory.Heap;
        var pool = Memory.CreatePool(allocator, "Counted pool"u8, 64, 4);
        var largeSize = MemoryHeap.LargestRegionBlockSize + 1;
        var poolBlockSize = 0;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Allocator"u8);
            var fromAllocator = allocator.Allocate(4096);
            Profiler.End();
            Profiler.Begin("Heap"u8);
            var fromHeap = heap.Allocate(largeSize);
            Profiler.End();
            Profiler.Begin("Pool"u8);
            var fromPool = pool.Allocate();
            Profiler.End();
            poolBlockSize = fromPool.Length;
            allocator.Free(fromAllocator);
            heap.Free(fromHeap);
            pool.Free(fromPool);
            ProfiledFrames.MarkNext();
        }

        var lines = ListBlocks();
        pool.Destroy();

        var total = 4096 + largeSize + poolBlockSize;
        string[] expected =
        [
            "Frame 3 " + Utf8Strings.ToString(total),
            "  Allocator 1 4096",
            "  Heap 1 " + Utf8Strings.ToString(largeSize),
            "  Pool 1 " + Utf8Strings.ToString(poolBlockSize)
        ];
        Assert.Equal(expected, lines);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenMemoryIsGrown_ThenItIsCountedAgainWithItsNewSize()
    {
        var allocator = Memory.Allocator;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            var block = allocator.Allocate(64);
            block = allocator.Reallocate(block, 256);
            Profiler.End();
            allocator.Free(block);
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame 2 320", "  Step 2 320"], ListBlocks());
    }

    [Fact]
    public void WhenAnotherThreadAllocates_ThenItIsNotCounted()
    {
        var heap = Memory.Heap;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            Profiler.Begin("Step"u8);
            var threads = TestThreads.Start(1, _ =>
            {
                var block = heap.Allocate(64);
                heap.Free(block);
            });
            TestThreads.Join(threads);
            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame 0 0", "  Step 0 0"], ListBlocks());
    }

    [Fact]
    public void GivenABlockThatAllocated_WhenItAllocatesNothingForAnAverage_ThenItsAllocationsAreZero()
    {
        var heap = Memory.Heap;
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount * 2; frame++)
        {
            Profiler.Begin("Step"u8);
            if (frame < Profiler.AverageFrameCount)
            {
                var block = heap.Allocate(64);
                heap.Free(block);
            }

            Profiler.End();
            ProfiledFrames.MarkNext();
        }

        Assert.Equal(["Frame 0 0", "  Step 0 0"], ListBlocks());
    }

    [Fact]
    public void GivenMemoryThatWasStartedAgain_WhenABlockAllocates_ThenItsAllocationsAreCounted()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 64 * Megabyte,
            EntitiesBudget = 64 * Megabyte,
            JobsBudget = 64 * Megabyte
        };
        string[] lines;
        Start();

        using (TestMemory.Use(options))
        {
            var heap = Memory.Heap;
            Profiler.Begin("Step"u8);
            var first = heap.Allocate(64);
            Profiler.End();
            heap.Free(first);
            for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
            {
                ProfiledFrames.MarkNext();
            }

            for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
            {
                Profiler.Begin("Step"u8);
                var block = heap.Allocate(64);
                Profiler.End();
                heap.Free(block);
                ProfiledFrames.MarkNext();
            }

            lines = ListBlocks();
        }

        Assert.Equal(["Frame 1 64", "  Step 1 64"], lines);
    }

    private static void Start()
    {
        Profiler.Start();
        ProfiledFrames.MarkNext();
    }

    private static string[] ListBlocks()
    {
        var blocks = Profiler.Blocks;
        var lines = new string[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            var indent = new string(' ', blocks[i].Depth * 2);
            var name = Utf8Strings.ToString(blocks[i].Name);
            var allocations = " " + Utf8Strings.ToString(blocks[i].AllocationCountPerFrame) + " " + Utf8Strings.ToString(blocks[i].AllocatedBytesPerFrame);
            lines[i] = indent + name + allocations;
        }

        return lines;
    }
}
