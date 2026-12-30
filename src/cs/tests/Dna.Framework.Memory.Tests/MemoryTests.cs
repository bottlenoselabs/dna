// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;
using System.Text.Json;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
public sealed class MemoryTests
{
    private const long Megabyte = MemoryOptions.Megabyte;
    private const int RepeatCount = 1000;

    [Fact]
    public void GivenAnAllocatorFromAnEarlierMemory_WhenMemoryStartsAgain_ThenItIsNotAlive()
    {
        MemoryAllocator earlier;
        using (CreateMemory())
        {
            earlier = Memory.CreateAllocator(Memory.GeneralBudget, "Earlier"u8);
        }

        using var memory = CreateMemory();
        var later = Memory.CreateAllocator(Memory.GeneralBudget, "Later"u8);

        Assert.Equal(earlier.Id.Slot, later.Id.Slot);
        Assert.False(earlier.IsAlive);
        Assert.True(later.IsAlive);
    }

    [Fact]
    public void GivenACallSiteFromAnEarlierMemory_WhenMemoryStartsAgain_ThenItNamesTheSamePlace()
    {
        long first = 0;
        long other = 0;
        using (CreateMemory())
        {
            _ = MemoryCallSite.Get(ref first, "First.cs"u8, 1);
        }

        using var memory = CreateMemory();
        _ = MemoryCallSite.Get(ref other, "Other.cs"u8, 2);
        var callSite = MemoryCallSite.Get(ref first, "First.cs"u8, 1);

        Assert.True(callSite.File == "First.cs"u8);
        Assert.Equal(1, callSite.Line);
    }

    [Fact]
    public void WhenACallSitesFileHasALongPath_ThenOnlyItsStartIsKept()
    {
        using var memory = CreateMemory();
        var path = new byte[1025];
        path.AsSpan().Fill((byte)'a');
        long site = 0;

        var callSite = MemoryCallSite.Get(ref site, path, 1);

        Assert.True(callSite.File == path.AsSpan(0, 1024));
    }

    [Fact]
    public void WhenABlockIsAllocatedGrownAndGivenBack_ThenItKeepsItsBytesAndNewOnesAreZero()
    {
        using var memory = CreateMemory();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Game"u8);

        var block = allocator.Allocate(100, alignment: 64);
        Assert.Equal(0, (nint)block.Address % 64);
        Assert.All(block.Bytes.ToArray(), static value => Assert.Equal(0, value));
        block.Bytes.Fill(7);
        var grown = allocator.Reallocate(block, 1000, alignment: 64);

        Assert.Equal(1000, grown.Length);
        Assert.All(grown.Bytes[..100].ToArray(), static value => Assert.Equal(7, value));
        Assert.All(grown.Bytes[100..].ToArray(), static value => Assert.Equal(0, value));
        Assert.Equal(1000, allocator.AllocatedBytes);
        allocator.Free(grown);
        Assert.Equal(0, allocator.AllocatedBytes);
        Assert.Equal(0, allocator.LiveCount);
        allocator.Destroy();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(16)]
    [InlineData(128)]
    [InlineData(4096)]
    public void WhenBlocksAreAllocatedAndGrown_ThenTheyAreAlignedAndKeepTheirBytes(int alignment)
    {
        using var memory = CreateMemory();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Game"u8);
        var blocks = new MemoryBlock[8];
        for (var i = 0; i < blocks.Length; i++)
        {
            blocks[i] = allocator.Allocate((i + 1) * 3, alignment);
            blocks[i].Bytes.Fill((byte)blocks[i].Length);
        }

        var grown = new MemoryBlock[blocks.Length];
        for (var i = 0; i < grown.Length; i++)
        {
            grown[i] = allocator.Reallocate(blocks[i], 100_000, alignment);
        }

        for (var i = 0; i < grown.Length; i++)
        {
            var length = blocks[i].Length;
            Assert.Equal(0, (nint)blocks[i].Address % alignment);
            Assert.Equal(0, (nint)grown[i].Address % alignment);
            Assert.All(grown[i].Bytes[..length].ToArray(), value => Assert.Equal(length, value));
            allocator.Free(grown[i]);
        }

        Assert.Equal(0, allocator.AllocatedBytes);
        allocator.Destroy();
    }

    [Fact]
    public void WhenABlockIsAllocatedAndGrownWithThePageSizeAsAlignment_ThenItIsAligned()
    {
        using var memory = CreateMemory();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Game"u8);
        var pageSize = CpuMemoryInfo.Current.PageSize;

        var block = allocator.Allocate(100, pageSize);
        var grown = allocator.Reallocate(block, 3 * pageSize, pageSize);

        Assert.Equal(0, (nint)block.Address % pageSize);
        Assert.Equal(0, (nint)grown.Address % pageSize);
        allocator.Free(grown);
        allocator.Destroy();
    }

    [Fact]
    public void GivenBlocksThatWereGivenBackToAHeap_WhenABiggerOneIsAllocated_ThenItTakesTheirPlace()
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        var first = heap.Allocate(10_000);
        var second = heap.Allocate(10_000);
        var third = heap.Allocate(10_000);

        heap.Free(first);
        heap.Free(second);
        var merged = heap.Allocate(20_000);

        Assert.True(merged.Address == first.Address || merged.Address == second.Address);
        heap.Free(merged);
        heap.Free(third);
        heap.Destroy();
    }

    [Fact]
    public void WhenMemoryStartsForAGameThatNeedsMoreThanTheComputerHas_ThenItIsOutOfMemory()
    {
        var options = new MemoryOptions { MinimumSize = CpuMemoryInfo.Current.TotalRam + Megabyte };

        Memory.Shutdown();
        var result = Memory.Initialize(options);
        TestMemory.InitializeShared();

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfMemory, result.Error.Code);
    }

    [Fact]
    public void GivenSmallOptions_WhenMemoryStarts_ThenItHasOnlyWhatTheyAskForAndLendsBlocks()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 64 * Megabyte,
            EntitiesBudget = 16 * Megabyte,
            JobsBudget = 16 * Megabyte,
            MaximumAllocatorCount = 16,
            MaximumCallSiteCount = 0,
            EventsPerThread = 0
        };
        using var memory = CreateFrom(options);
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Game"u8);

        var block = allocator.Allocate(100);

        Assert.False(block.IsEmpty);
        Assert.Equal(0, Memory.GetThread().Events);
        Assert.Equal(16, MemoryRegistryFunctions.AllocatorCapacity);
        Assert.Equal(0, MemoryRegistryFunctions.CallSiteCapacity);
        allocator.Free(block);
        allocator.Destroy();
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(65536, 0, 0)]
    [InlineData(16, -1, 0)]
    [InlineData(16, 65537, 0)]
    [InlineData(16, 0, -1)]
    public void WhenMemoryStartsWithOptionsOutsideItsLimits_ThenItIsOutOfRange(
        int allocatorCount,
        int callSiteCount,
        int eventsPerThread)
    {
        var options = new MemoryOptions
        {
            MaximumAllocatorCount = allocatorCount,
            MaximumCallSiteCount = callSiteCount,
            EventsPerThread = eventsPerThread
        };

        Memory.Shutdown();
        var result = Memory.Initialize(options);
        TestMemory.InitializeShared();

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(0)]
    [InlineData(65_535)]
    [InlineData((1L << 40) + 1)]
    [InlineData(long.MaxValue)]
    public void WhenMemoryStartsWithAStacksMaximumOutsideItsLimits_ThenItIsOutOfRange(long maximumBytes)
    {
        var options = new MemoryOptions { MaximumStackBytes = maximumBytes };

        Memory.Shutdown();
        var result = Memory.Initialize(options);
        TestMemory.InitializeShared();

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenEachBlockOfAPoolIsAllocated_ThenTheyAreAlignedAndNextToEachOther()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Matrices"u8, sizeof(Matrix4x4), 16);

        var lent = new MemoryBlock[pool.BlockCount];
        var addresses = new long[lent.Length];
        for (var i = 0; i < lent.Length; i++)
        {
            lent[i] = pool.Allocate();
            addresses[i] = (nint)lent[i].Address;
        }

        addresses.AsSpan().Sort(Comparer<long>.Default);
        Assert.Equal(16, pool.BlockCount);
        Assert.True(pool.IsFull);
        Assert.All(addresses, static address => Assert.Equal(0, address % Memory.Cpu.CacheLineSize));
        for (var i = 1; i < addresses.Length; i++)
        {
            Assert.Equal(pool.BlockSize, addresses[i] - addresses[i - 1]);
        }

        foreach (var block in lent)
        {
            pool.Free(block);
        }

        pool.Destroy();
    }

    [Fact]
    public void GivenABlockThatWasGivenBackToAPool_WhenOneIsAllocated_ThenItIsTheSameBlock()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Matrices"u8, sizeof(Matrix4x4), 16);

        var first = pool.Allocate();
        pool.Free(first);
        var second = pool.Allocate();

        Assert.Equal(first, second);
        Assert.Equal(0, (nint)second.Address % Memory.Cpu.CacheLineSize);
        Assert.Equal(1, pool.LiveCount);
        pool.Free(second);
        pool.Destroy();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(16)]
    [InlineData(100)]
    [InlineData(65536)]
    [InlineData(1_000_000)]
    public void WhenBlocksOfAnySizeAreAllocatedFromAHeap_ThenTheyAreAlignedAndDoNotOverlap(int size)
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);

        var block = heap.Allocate(size);
        block.Bytes.Fill(7);
        var other = heap.Allocate(size);

        Assert.Equal(size, block.Length);
        Assert.Equal(0, (nint)block.Address % MemoryHeap.DefaultAlignment);
        Assert.True(block.Address + size <= other.Address || other.Address + size <= block.Address);
        heap.Free(block);
        heap.Free(other);
        heap.Destroy();
    }

    [Fact]
    public void GivenAllocatorsThatWereUsed_WhenTheyAllocateAndFreeAgain_ThenNoGarbageIsMade()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Pool"u8, 64, 16);
        var heap = Memory.CreateHeap(Memory.Allocator, "Heap"u8);
        AllocateAndFree(pool, heap);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < RepeatCount; i++)
        {
            AllocateAndFree(pool, heap);
        }

        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        heap.Destroy();
        pool.Destroy();

        Assert.Equal(0, allocatedBytes);
    }

    [Fact]
    public void GivenAMemoryThatRecordsEvents_WhenAHeapAllocatesAndFrees_ThenBothAreCountedAndTheAllocationHasItsCallSite()
    {
        using var memory = CreateMemory();
        Memory.IsRecordingEvents = true;
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        var kept = heap.Allocate(50);
        heap.Free(heap.Allocate(100));

        var game = GetStatistics("Game"u8);
        var events = new MemoryEvent[64];
        var eventCount = Memory.ReadEvents(events);
        var allocated = default(MemoryEvent);
        for (var i = 0; i < eventCount; i++)
        {
            if (events[i].Kind == MemoryEventKind.Allocate && events[i].Size == 100)
            {
                allocated = events[i];
            }
        }

        Assert.Equal(100, allocated.Size);
        Assert.Equal(2, game.AllocationCount);
        Assert.Equal(1, game.FreeCount);
        Assert.Equal(1, game.LiveCount);
        Assert.True(game.Budget == new StringInline("General"u8));
        var callSite = Memory.FindCallSite(allocated.CallSite);
        Assert.Equal(nameof(MemoryTests) + ".cs", System.Text.Encoding.UTF8.GetString(callSite.File.AsUtf8()));
        Assert.True(callSite.Line > 0);
        Assert.Equal(MemoryEventKind.Free, events[eventCount - 1].Kind);
        heap.Free(kept);
        heap.Destroy();
    }

    [Fact]
    public void WhenAFrameBegins_ThenMemoryCountsIt()
    {
        using var memory = CreateMemory();
        var before = Memory.FrameNumber;

        Memory.BeginFrame();

        Assert.Equal(before + 1, Memory.FrameNumber);
    }

    [Fact]
    public void GivenAHeapWithABlock_WhenTheMemoryIsWrittenAsJson_ThenItHasItsSizesAndTheHeap()
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        var block = heap.Allocate(100);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            Memory.WriteJson(writer);
        }

        using var json = JsonDocument.Parse(stream.ToArray());
        var root = json.RootElement;
        var game = Assert.Single(FindAll(root.GetProperty("allocators"), "name", "Game"));

        Assert.Equal(Memory.Size, root.GetProperty("size").GetInt64());
        Assert.Equal(Memory.GivenBudgetBytes, root.GetProperty("givenBudgetBytes").GetInt64());
        Assert.Equal(Memory.Cpu.CacheLineSize, root.GetProperty("cpu").GetProperty("cacheLineSize").GetInt32());
        Assert.Equal(Memory.Budgets.Length, root.GetProperty("budgets").GetArrayLength());
        Assert.Equal(1, game.GetProperty("live").GetInt64());
        Assert.EndsWith(nameof(MemoryTests) + ".cs", game.GetProperty("liveBlocksFrom")[0].GetProperty("file").GetString()!, StringComparison.Ordinal);
        heap.Free(block);
        heap.Destroy();
    }

    [Fact]
    public void GivenAMemoryThatRecordsEvents_WhenItsTraceIsWritten_ThenItHasEachEventWithWhereItCameFrom()
    {
        using var memory = CreateMemory();
        Memory.IsRecordingEvents = true;
        var pool = Memory.CreatePool(Memory.Allocator, "Bullets"u8, 32, 8);
        pool.Free(pool.Allocate());
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            Memory.WriteTrace(writer);
        }

        using var json = JsonDocument.Parse(stream.ToArray());
        var bullets = FindAll(json.RootElement.GetProperty("events"), "allocatorName", "Bullets");

        Assert.Equal(2, bullets.Count);
        Assert.Equal("Allocate", bullets[0].GetProperty("kind").GetString());
        Assert.Equal("Free", bullets[1].GetProperty("kind").GetString());
        Assert.All(bullets, static e => Assert.EndsWith(nameof(MemoryTests) + ".cs", e.GetProperty("file").GetString()!, StringComparison.Ordinal));
        pool.Destroy();
    }

    [Fact]
    public void GivenAPoolWhoseBlocksWereGivenBack_WhenItIsDestroyed_ThenItsMemoryIsGivenBack()
    {
        using var memory = CreateMemory();
        var source = Memory.CreateAllocator(Memory.GeneralBudget, "Source"u8);
        var pool = Memory.CreatePool(source, "Pool"u8, 64, 16);
        var first = pool.Allocate();
        var second = pool.Allocate();
        pool.Free(first);
        pool.Free(second);

        pool.Destroy();

        Assert.Equal(0, source.LiveCount);
        Assert.Equal(0, source.AllocatedBytes);
    }

    [Fact]
    public void GivenADestroyedPool_WhenAnotherIsMade_ThenOnlyTheNewOneIsAlive()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Pool"u8, 64, 16);

        pool.Destroy();
        var reused = Memory.CreatePool(Memory.Allocator, "Reused"u8, 64, 16);

        Assert.False(pool.IsAlive);
        Assert.True(reused.IsAlive);
        Assert.NotEqual(pool, reused);
    }

    private static TestMemory CreateFrom(in MemoryOptions options)
    {
        return TestMemory.Use(options);
    }

    private static TestMemory CreateMemory()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 64 * Megabyte,
            EntitiesBudget = 64 * Megabyte,
            JobsBudget = 16 * Megabyte
        };
        return CreateFrom(options);
    }

    private static MemoryAllocatorStatistics GetStatistics(ReadOnlySpan<byte> name)
    {
        Span<MemoryAllocatorStatistics> statistics = stackalloc MemoryAllocatorStatistics[Memory.AllocatorCount];
        var count = Memory.GetStatistics(statistics);
        var found = default(MemoryAllocatorStatistics);
        var foundCount = 0;
        for (var i = 0; i < count; i++)
        {
            if (statistics[i].Name == new StringInline(name))
            {
                found = statistics[i];
                foundCount++;
            }
        }

        Assert.Equal(1, foundCount);
        return found;
    }

    private static List<JsonElement> FindAll(
        JsonElement items,
        string property,
        string value)
    {
        var found = new List<JsonElement>();
        foreach (var item in items.EnumerateArray())
        {
            if (item.GetProperty(property).GetString() == value)
            {
                found.Add(item);
            }
        }

        return found;
    }

    private static void AllocateAndFree(MemoryPool pool, MemoryHeap heap)
    {
        pool.Free(pool.Allocate());
        heap.Free(heap.Allocate(200));
        heap.Free(heap.Allocate(100_000));
        Memory.BeginFrame();
    }
}
