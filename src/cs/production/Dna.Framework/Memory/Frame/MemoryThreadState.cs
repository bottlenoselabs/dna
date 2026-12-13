// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal unsafe struct MemoryThreadState
{
    public int Index;
    public int ManagedThreadId;
    public Handle<MemoryAllocatorState> SingleFrameStack;
    public Handle<MemoryAllocatorState> EvenFrameStack;
    public Handle<MemoryAllocatorState> OddFrameStack;
    public long EventCount;
    public nint Events;
}
