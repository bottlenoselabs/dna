// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
public sealed class GpuReloadListTests
{
    private const int ThreadCount = 4;
    private const int BlockCountPerThread = 20_000;

    private readonly MemoryBlock[] _blocks = new MemoryBlock[ThreadCount * BlockCountPerThread];
    private GpuReloadList _list;

    [Fact]
    public void WhenThreadsAddToAReloadList_ThenNoBlockIsLost()
    {
        for (var i = 0; i < _blocks.Length; i++)
        {
            _blocks[i] = Memory.Allocator.Allocate<MemoryBlock>(1);
        }

        var threads = new System.Threading.Thread[ThreadCount];
        for (var i = 0; i < threads.Length; i++)
        {
            var first = i * BlockCountPerThread;
            threads[i] = new System.Threading.Thread(() => AddBlocks(first));
        }

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        var count = CountAll();
        foreach (var block in _blocks)
        {
            Memory.Allocator.Free(block);
        }

        Assert.Equal(_blocks.Length, count);
    }

    [Fact]
    public void GivenAReloadListThatWasTaken_WhenItIsTakenAgain_ThenItIsEmpty()
    {
        var block = Memory.Allocator.Allocate<MemoryBlock>(1);
        _list.Add(block, ref block.GetRef<MemoryBlock>(0));
        Assert.Equal(1, CountAll());

        var taken = _list.TakeAll();

        Memory.Allocator.Free(block);
        Assert.True(taken.IsEmpty);
    }

    private void AddBlocks(int first)
    {
        foreach (var block in _blocks.AsSpan(first, BlockCountPerThread))
        {
            _list.Add(block, ref block.GetRef<MemoryBlock>(0));
        }
    }

    private int CountAll()
    {
        var count = 0;
        var block = _list.TakeAll();
        while (!block.IsEmpty)
        {
            count++;
            block = block.GetRef<MemoryBlock>(0);
        }

        return count;
    }
}
