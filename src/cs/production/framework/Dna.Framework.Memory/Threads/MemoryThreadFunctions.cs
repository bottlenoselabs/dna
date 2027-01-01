// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryThreadFunctions
{
    [ThreadStatic]
    private static int _generation;

    [ThreadStatic]
    private static nint _thread;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ref MemoryThreadState Find()
    {
        if (!Memory.IsInitialized)
        {
            return ref Unsafe.NullRef<MemoryThreadState>();
        }

        var generation = MemoryRegistryFunctions.MemoryGeneration;
        if (_generation == generation && _thread != 0)
        {
            unsafe
            {
                return ref Unsafe.AsRef<MemoryThreadState>((void*)_thread);
            }
        }

        ref var thread = ref Memory.GetThread();
        if (Unsafe.IsNullRef(ref thread))
        {
            return ref thread;
        }

        _generation = generation;
        unsafe
        {
            _thread = (nint)Unsafe.AsPointer(ref thread);
        }
        return ref thread;
    }

    public static MemoryStack GetStack()
    {
        ref var thread = ref Find();
        return !Unsafe.IsNullRef(ref thread) && thread.Stack.IsAlive ? thread.Stack : CreateStack(ref thread);
    }

    public static MemoryStack ExchangeStack(MemoryStack stack)
    {
        ref var thread = ref Find();
        var before = thread.Stack;
        thread.Stack = stack;
        return before;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool TryGetTopArray(out MemoryStackArray* topArray)
    {
        topArray = null;
        if (!Checks.IsEnabled || !Memory.IsInitialized || _generation != MemoryRegistryFunctions.MemoryGeneration)
        {
            return false;
        }

        topArray = Find().Stack.TopArray;
        return true;
    }

    public static ref MemoryThreadAllocations FindAllocations()
    {
        ref var thread = ref Find();
        if (Unsafe.IsNullRef(ref thread))
        {
            return ref Unsafe.NullRef<MemoryThreadAllocations>();
        }

        return ref MemoryRegistryFunctions.GetThreadAllocations(thread.Index);
    }

    public static void AddAllocation(long size)
    {
        ref var allocations = ref FindAllocations();
        if (Unsafe.IsNullRef(ref allocations))
        {
            return;
        }

        allocations.Count++;
        allocations.Bytes += size;
    }

    private static MemoryStack CreateStack(ref MemoryThreadState thread)
    {
        if (Unsafe.IsNullRef(ref thread))
        {
            if (Memory.IsInitialized)
            {
                Checks.Fail("A new thread asked for its Memory.LocalStack, and the memory knows {0} threads at most."u8, MemoryState.MaximumThreadCount);
            }

            return default;
        }

        thread.Stack = MemoryStack.Create(Memory.Allocator);
        return thread.Stack;
    }
}
