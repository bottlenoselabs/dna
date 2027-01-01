// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryLiveBlockTests : IDisposable
{
    private readonly MemoryAllocator _allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Numbers"u8);

    public void Dispose()
    {
        _allocator.Destroy();
    }

    [Fact]
    public void WhenBlocksAreLent_ThenEachHasANumberAfterTheOneBefore()
    {
        var first = _allocator.Allocate(100);
        var second = _allocator.Allocate(100);

        var firstNumber = FindNumber(first);
        var secondNumber = FindNumber(second);
        _allocator.Free(first);
        _allocator.Free(second);

        Assert.True(firstNumber > 0);
        Assert.True(secondNumber > firstNumber);
    }

    [Fact]
    public void GivenABlockThatWasGivenBack_WhenItsAddressIsLentAgain_ThenItHasAnotherNumber()
    {
        var pool = Memory.CreatePool(
            _allocator,
            "Pool"u8,
            64,
            1);
        var before = pool.Allocate();
        var numberBefore = FindNumber(before);
        pool.Free(before);

        var after = pool.Allocate();

        var numberAfter = FindNumber(after);
        bool isSameAddress;
        unsafe
        {
            isSameAddress = before.Address == after.Address;
        }

        pool.Free(after);
        pool.Destroy();
        Assert.True(isSameAddress);
        Assert.True(numberAfter > numberBefore);
    }

    [Fact]
    public void WhenABlockGrows_ThenItKeepsItsNumber()
    {
        var block = _allocator.Allocate(100);
        var number = FindNumber(block);
        var next = _allocator.Allocate(100);

        var grown = _allocator.Reallocate(block, 1 << 20);

        var grownNumber = FindNumber(grown);
        var nextNumber = FindNumber(next);
        _allocator.Free(grown);
        _allocator.Free(next);
        Assert.Equal(number, grownNumber);
        Assert.NotEqual(number, nextNumber);
    }

    [Fact]
    public void GivenABlockOfAHeap_WhenManyMoreAreLent_ThenItKeepsItsNumberAndNoOtherHasIt()
    {
        const int Count = 20_000;
        var heap = Memory.CreateHeap(_allocator, "Heap"u8);
        var first = heap.Allocate(16);
        var number = FindNumber(first);
        var blocks = new MemoryBlock[Count];

        for (var i = 0; i < Count; i++)
        {
            blocks[i] = heap.Allocate(16);
        }

        var numberAfter = FindNumber(first);
        var numbers = ReadNumbers();
        foreach (var block in blocks)
        {
            heap.Free(block);
        }

        heap.Free(first);
        heap.Destroy();
        Assert.Equal(number, numberAfter);
        Assert.True(numbers.Count > Count);
        Assert.Equal(numbers.Count, new HashSet<long>(numbers).Count);
    }

    private static long FindNumber(in MemoryBlock block)
    {
        var number = 0L;
        for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
        {
            ref var shard = ref MemoryRegistryFunctions.GetLiveBlocks(i);
            shard.Lock.Enter();
            for (var n = 0; n < shard.Capacity; n++)
            {
                ref readonly var entry = ref shard.GetEntry(n);
                unsafe
                {
                    if (entry.Address == (nint)block.Address && entry.AllocatorId == block.AllocatorId)
                    {
                        number = entry.Number;
                    }
                }
            }

            shard.Lock.Exit();
        }

        return number;
    }

    private static List<long> ReadNumbers()
    {
        var numbers = new List<long>();
        for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
        {
            ref var shard = ref MemoryRegistryFunctions.GetLiveBlocks(i);
            shard.Lock.Enter();
            for (var n = 0; n < shard.Capacity; n++)
            {
                ref readonly var entry = ref shard.GetEntry(n);
                if (entry.IsLent)
                {
                    numbers.Add(entry.Number);
                }
            }

            shard.Lock.Exit();
        }

        return numbers;
    }
}
