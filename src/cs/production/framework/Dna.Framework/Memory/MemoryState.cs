// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MemoryState
{
    public const int MaximumThreadCount = 256;

    public int IsAlive;
    public long Frame;
    public int IsRecordingEvents;
    public int EventCapacity;
    public int ThreadCount;
    public int OverBudgetCount;
    public MemoryThreadState* Threads;
    public MemoryBlock ThreadsBlock;
    public MemoryLock ThreadsLock;
    public long Size;
    public long AskedSize;
    public long GivenBudgetBytes;
    public long MinimumSize;
    public int BudgetCount;
    public MemoryStateBudgets Budgets;
    public long FrameSizePerThread;
    public MemoryAllocator Allocator;
    public MemoryAllocator FramesAllocator;
    public MemoryHeap Heap;
    public MemoryFrame FrameAllocator;

    public readonly ref MemoryThreadState GetThread(int index)
    {
        unsafe
        {
            return ref Threads[index];
        }
    }
}
