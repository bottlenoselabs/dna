// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MemoryThreadState
{
    public int Index;
    public int ManagedThreadId;
    public Handle<MemoryAllocatorState> SingleFrameStack;
    public Handle<MemoryAllocatorState> EvenFrameStack;
    public Handle<MemoryAllocatorState> OddFrameStack;
    public long EventCount;
    public nint Events;

    public readonly ref MemoryEvent GetEvent(long index)
    {
        unsafe
        {
            return ref ((MemoryEvent*)Events)[index];
        }
    }

    public readonly ReadOnlySpan<MemoryEvent> GetEvents(int capacity)
    {
        unsafe
        {
            return new ReadOnlySpan<MemoryEvent>((void*)Events, capacity);
        }
    }
}
