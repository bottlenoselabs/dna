// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed unsafe class MemoryCheckTests : IDisposable
{
    private const long Megabyte = MemoryOptions.Megabyte;

    public MemoryCheckTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Fact]
    public void ABlockGivenBackTwiceIsAProblem()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Bullets"u8, 32, 8);
        var block = pool.Allocate();
        pool.Free(block);

        pool.Free(block);

        Assert.Contains("that it isn't lending", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        pool.Destroy();
    }

    [Fact]
    public void AnItemOutsideABlockIsAProblem()
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        var block = heap.Allocate(sizeof(int) * 4);
        block.GetRef<int>(3) = 7;

        Assert.True(Unsafe.IsNullRef(ref block.GetRef<int>(4)));
        Assert.True(Unsafe.IsNullRef(ref block.GetRef<int>(-1)));

        Assert.Equal(7, block.AsSpan<int>()[3]);
        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("item", message, StringComparison.Ordinal));
        heap.Free(block);
        heap.Destroy();
    }

    [Fact]
    public void AFullPoolIsAProblem()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Bullets"u8, 32, 1);
        var block = pool.Allocate();

        var more = pool.Allocate();

        Assert.True(more.IsEmpty);
        Assert.Contains("'Bullets' is full", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        pool.Free(block);
        pool.Destroy();
    }

    [Fact]
    public void BlocksThatAreNeverGivenBackAreListedWithWhereTheyCameFrom()
    {
        using var memory = CreateMemory();
        var heap = Memory.CreateHeap(Memory.Allocator, "Game"u8);
        _ = heap.Allocate(10);
        _ = heap.Allocate(10);

        heap.Destroy();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("'Game' was destroyed with 2 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(MemoryCheckTests) + ".cs", message, StringComparison.Ordinal);
    }

    [Fact]
    public void BlocksThatAreNeverGivenBackAreListedWhenMemoryShutsDown()
    {
        using var memory = CreateMemory();
        _ = Memory.Allocator.Allocate(10);
        _ = Memory.Allocator.Allocate(10);

        Memory.Shutdown();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("'General' was destroyed with 2 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(MemoryCheckTests) + ".cs", message, StringComparison.Ordinal);
    }

    [Fact]
    public void MemoryGivesBackItsOwnBlocksWhenItShutsDown()
    {
        using var memory = CreateMemory();
        Memory.IsRecordingEvents = true;
        Assert.NotEqual(0, Memory.GetThread().Events);
        var block = Memory.Allocator.Allocate(10);
        Memory.Allocator.Free(block);

        Memory.Shutdown();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void OneAllocatorMoreThanTheOptionsAllowIsAProblem()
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

        Assert.Contains("has 16 memory allocators at most", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void FrameMemoryUsedAfterItsFrameIsAProblem()
    {
        using var memory = CreateMemory();
        var block = Memory.Frame.Allocate(16);
        Memory.BeginFrame();

        _ = block.Bytes;

        Assert.Contains("was only kept until frame 0", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void AStackThatIsFullGivesNothing()
    {
        using var memory = CreateMemory();
        var stack = Memory.CreateStack(Memory.Allocator, "Small"u8, Environment.SystemPageSize);
        _ = stack.Allocate(Environment.SystemPageSize / 2);
        _ = stack.AllocateUpper(Environment.SystemPageSize / 2);

        var block = stack.Allocate(1);

        Assert.True(block.IsEmpty);
        Assert.Contains("has 0 bytes left", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        stack.Destroy();
    }

    [Fact]
    public void GoingOverABudgetIsAProblemAndTheMemoryStruggles()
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
        Assert.Contains("'General' went over its 4 MB", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        heap.Free(block);
        Assert.False(Memory.IsStruggling);
        Assert.Equal(1, Memory.GeneralBudget.OverCount);
        heap.Destroy();
    }

    [Fact]
    public void AnAllocatorUsedAfterItsDestroyedIsAProblem()
    {
        using var memory = CreateMemory();
        var pool = Memory.CreatePool(Memory.Allocator, "Bullets"u8, 32, 8);
        pool.Destroy();

        var block = pool.Allocate();

        Assert.True(block.IsEmpty);
        Assert.Contains("after it was destroyed", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void AFullMemoryStringKeepsWholeCharacters()
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 4);

        var isWhole = text.Append("abcé"u8);

        Assert.False(isWhole);
        Assert.Equal("abc", Utf8Strings.ToString(text));
        Assert.Contains("is full", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        text.Destroy();
    }

    [Fact]
    public void InsertingIntoAFullMemoryStringLeavesItAsItWas()
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 4);
        _ = text.Append("abc"u8);

        var isInserted = text.Insert(1, "é"u8);

        Assert.False(isInserted);
        Assert.Equal("abc", Utf8Strings.ToString(text));
        Assert.Contains("is full", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        text.Destroy();
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(4, 0)]
    [InlineData(0, 4)]
    [InlineData(2, -1)]
    public void InsertingOrRemovingOutsideAMemoryStringIsAProblem(int index, int length)
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 8);
        _ = text.Append("abc"u8);

        if (length == 0)
        {
            Assert.False(text.Insert(index, "x"u8));
        }
        else
        {
            text.Remove(index, length);
        }

        Assert.Equal("abc", Utf8Strings.ToString(text));
        Assert.Single(LogMessages.Messages);
        text.Destroy();
    }

    [Fact]
    public void AStringThatWasNeverMadeIsAProblem()
    {
        _ = Assert.Throws<NullReferenceException>(static () => default(StringFixed).Append("a"u8));
        _ = Assert.Throws<NullReferenceException>(static () => default(StringDynamic).Append("a"u8));

        Assert.All(LogMessages.Messages, static message => Assert.Contains("was used before it was made", message, StringComparison.Ordinal));
        Assert.NotEmpty(LogMessages.Messages);
    }

    [Fact]
    public void AStringThatWasNeverMadeCanBeDestroyed()
    {
        Assert.False(default(StringFixed).IsAlive);
        Assert.False(default(StringDynamic).IsAlive);

        default(StringFixed).Destroy();
        default(StringDynamic).Destroy();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ATemplateThatAsksForAValueItWasNotGivenFailsACheck()
    {
        var name = default(StringName);

        _ = name.AppendFormat("{0} and {1}"u8, 7);

        Assert.Equal("7 and ", Utf8Strings.ToString(name));
        Assert.Contains("it was given 1 values", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void AnAllocatorThatReusesADestroyedOnesPlaceIsntTakenForIt()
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
        Assert.Contains("'Heap' couldn't get 16 bytes", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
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
