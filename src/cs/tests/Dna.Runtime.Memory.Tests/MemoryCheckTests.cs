// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed unsafe class MemoryCheckTests : IDisposable
{
    private const long Megabyte = MemoryOptions.Megabyte;

    public MemoryCheckTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void GivenABlockThatWasGivenBack_WhenItIsGivenBackAgain_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Bullets"u8, 32, 8);
        var block = pool.Allocate();
        pool.Free(block);

        pool.Free(block);

        Assert.Contains("that it isn't lending", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        pool.Destroy();
    }

    [Theory]
    [InlineData(99)]
    [InlineData(101)]
    public void WhenABlockIsGivenBackOrGrownWithAnotherLength_ThenItIsAProblemAndItStaysLent(int length)
    {
        using var memory = CreateMemory();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Blocks"u8);
        var block = allocator.Allocate(100);
        var old = new MemoryBlock(block.Address, length, block.AllocatorId, 0);

        allocator.Free(old);
        var grown = allocator.Reallocate(old, 2000);

        Assert.True(grown.IsEmpty);
        Assert.Contains("given back to the allocator 'Blocks'", FailedChecks.Messages[0], StringComparison.Ordinal);
        Assert.Contains("given to the allocator 'Blocks' to grow", FailedChecks.Messages[1], StringComparison.Ordinal);
        Assert.Equal(new byte[100], block.Bytes.ToArray());
        allocator.Free(block);
        Assert.Equal(0, allocator.LiveCount);
        allocator.Destroy();
    }

    [Fact]
    public void WhenABlockIsGivenBackToAHeapWithAnotherLength_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        var block = heap.Allocate(100);
        var old = new MemoryBlock(block.Address, 99, block.AllocatorId, 0);

        heap.Free(old);

        Assert.Contains("that it isn't lending", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        heap.Free(block);
        heap.Destroy();
        _ = Assert.Single(FailedChecks.Messages);
    }

    [Fact]
    public void WhenABlockIsGivenBackToAnAllocatorThatDoesNotLendIt_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var owner = Memory.CreateAllocator(Memory.GeneralBudget, "Owner"u8);
        var other = Memory.CreateAllocator(Memory.GeneralBudget, "Other"u8);
        var block = owner.Allocate(100);
        var old = new MemoryBlock(block.Address, 100, other.Id.Slot, 0);

        other.Free(old);
        owner.Free(block);

        Assert.Contains("given back to the allocator 'Other'", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        owner.Destroy();
        other.Destroy();
    }

    [Fact]
    public void GivenManyBlocksLentAtOnce_WhenTheyAreGivenBack_ThenItIsNotAProblem()
    {
        using var memory = CreateMemory();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Blocks"u8);
        var blocks = new MemoryBlock[20_000];
        for (var i = 0; i < blocks.Length; i++)
        {
            blocks[i] = allocator.Allocate(1 + (i % 100));
        }

        for (var i = 0; i < blocks.Length; i++)
        {
            allocator.Free(blocks[i]);
        }

        Assert.Equal(0, allocator.LiveCount);
        allocator.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenAnItemOutsideABlockIsRead_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        var block = heap.Allocate(sizeof(int) * 4);
        block.GetRef<int>(3) = 7;

        Assert.True(Unsafe.IsNullRef(ref block.GetRef<int>(4)));
        Assert.True(Unsafe.IsNullRef(ref block.GetRef<int>(-1)));

        Assert.Equal(7, block.AsSpan<int>()[3]);
        Assert.Equal(2, FailedChecks.Messages.Count);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("item", message, StringComparison.Ordinal));
        heap.Free(block);
        heap.Destroy();
    }

    [Fact]
    public void GivenAFullPool_WhenABlockIsAllocated_ThenItIsAProblemAndTheBlockIsEmpty()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Bullets"u8, 32, 1);
        var block = pool.Allocate();

        var more = pool.Allocate();

        Assert.True(more.IsEmpty);
        Assert.Contains("'Bullets' is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        pool.Free(block);
        pool.Destroy();
    }

    [Fact]
    public void GivenBlocksThatWereNotGivenBack_WhenTheirHeapIsDestroyed_ThenTheyAreListedWithWhereTheyCameFrom()
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        _ = heap.Allocate(10);
        _ = heap.Allocate(10);

        heap.Destroy();

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains("'Game' was destroyed with 2 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(MemoryCheckTests) + ".cs", message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenBlocksThatWereNotGivenBack_WhenMemoryShutsDown_ThenTheyAreListedWithWhereTheyCameFrom()
    {
        using var memory = CreateMemory();
        _ = Memory.Allocator.Allocate(10);
        _ = Memory.Allocator.Allocate(10);

        Memory.Shutdown();

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains("'General' was destroyed with 2 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(MemoryCheckTests) + ".cs", message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAMemoryThatRecordsEvents_WhenItShutsDown_ThenItGivesItsOwnBlocksBack()
    {
        using var memory = CreateMemory();
        Memory.IsRecordingEvents = true;
        Assert.NotEqual(0, Memory.GetThread().Events);
        var block = Memory.Allocator.Allocate(10);
        Memory.Allocator.Free(block);

        Memory.Shutdown();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenMoreAllocatorsAreMadeThanTheOptionsAllow_ThenItIsAProblem()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 64 * Megabyte,
            EntitiesBudget = 16 * Megabyte,
            JobsBudget = 16 * Megabyte,
            FramesBudget = 16 * Megabyte,
            MaximumAllocatorCount = 16
        };
        using var memory = CreateFrom(options);

        for (var i = 0; i < 16; i++)
        {
            if (!Memory.CreateAllocator(Memory.GeneralBudget, "Game"u8).IsAlive)
            {
                break;
            }
        }

        Assert.Contains("has 16 memory allocators at most", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenFrameMemoryWhoseFrameEnded_WhenItIsUsed_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var block = Memory.Frame.Allocate(16);
        Memory.BeginFrame();

        _ = block.Bytes;

        Assert.Contains("was only kept until frame 0", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFullStack_WhenABlockIsAllocated_ThenItIsAProblemAndTheBlockIsEmpty()
    {
        using var memory = CreateMemory();
        var stack = Memory.CreateStack(Memory.Allocator, "Small"u8, Environment.SystemPageSize);
        _ = stack.Allocate(Environment.SystemPageSize / 2);
        _ = stack.AllocateUpper(Environment.SystemPageSize / 2);

        var block = stack.Allocate(1);

        Assert.True(block.IsEmpty);
        Assert.Contains("has 0 bytes left", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        stack.Destroy();
    }

    [Fact]
    public void WhenABudgetGoesOver_ThenItIsAProblemAndTheMemoryStrugglesUntilItIsGivenBack()
    {
        var options = new MemoryOptions
        {
            Size = null,
            MinimumSize = 0,
            GeneralBudget = 4 * Megabyte,
            EntitiesBudget = Megabyte,
            JobsBudget = Megabyte,
            FramesBudget = Megabyte
        };
        using var memory = CreateFrom(options);
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);

        var block = heap.Allocate((int)(5 * Megabyte));

        Assert.False(block.IsEmpty);
        Assert.True(Memory.IsStruggling);
        Assert.True(Memory.GeneralBudget.IsOver);
        Assert.Contains("'General' went over its 4 MB", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        heap.Free(block);
        Assert.False(Memory.IsStruggling);
        Assert.Equal(1, Memory.GeneralBudget.OverCount);
        heap.Destroy();
    }

    [Fact]
    public void GivenADestroyedPool_WhenABlockIsAllocated_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Bullets"u8, 32, 8);
        pool.Destroy();

        var block = pool.Allocate();

        Assert.True(block.IsEmpty);
        Assert.Contains("after it was destroyed", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnAllocatorInADestroyedOnesPlace_WhenTheDestroyedOneIsUsed_ThenItIsNotTakenForIt()
    {
        using var memory = CreateMemory();
        var destroyed = Memory.CreateAllocator(Memory.GeneralBudget, "Destroyed"u8);
        var heap = Memory.CreateHeap(destroyed, "Heap"u8);
        destroyed.Destroy();
        var other = Memory.CreateAllocator(Memory.GeneralBudget, "Other"u8);

        var block = heap.Allocate(16);

        Assert.True(block.IsEmpty);
        Assert.False(destroyed.IsAlive);
        Assert.True(other.IsAlive);
        Assert.Equal(destroyed.Id.Slot, other.Id.Slot);
        Assert.Equal(0, other.LiveCount);
        Assert.Contains("'Heap' couldn't get 16 bytes", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        heap.Destroy();
        other.Destroy();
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
            EntitiesBudget = 16 * Megabyte,
            JobsBudget = 16 * Megabyte,
            FramesBudget = 16 * Megabyte
        };
        return CreateFrom(options);
    }
}
