// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct JobsState
{
    public MemoryAllocator Allocator;
    public MemoryBlock SlotsBlock;
    public MemoryBlock DataBlock;
    public MemoryBlock LinksBlock;
    public MemoryBlock FibersBlock;
    public MemoryBlock ThreadsBlock;
    public byte* FiberStacks;
    public ArrayBounded<Thread> Workers;
    public MemoryLock Lock;
    public int FirstFree;
    public int FirstFreeLink;
    public int FirstFreeFiber;
    public int FirstReadyFiber;
    public int LastReadyFiber;
    public int MaximumFiberCount;
    public int FiberCount;
    public int SuspendedFiberCount;
    public int Signal;
    public int SleepingCount;
    public int SleepingOwnStackCount;
    public int WaitingJobCount;
    public int ReadyJobCount;
    public int IsStopping;
    public int StartedWorkerCount;
    public QueueBoundedInline<int, JobIndices> Ready;
}
