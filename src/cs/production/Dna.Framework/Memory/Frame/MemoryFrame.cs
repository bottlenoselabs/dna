// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryFrame
{
    public const int DefaultAlignment = 16;

    private readonly Handle<MemoryAllocatorState> _handle;

    internal MemoryFrame(Handle<MemoryAllocatorState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => MemoryRegistryFunctions.IsAlive(_handle);

    public StringName Name => IsAlive ? State.Name : default;

    public long FrameNumber => IsAlive ? Volatile.Read(ref MemoryRegistryFunctions.GetState().Frame) : 0;

    internal Handle<MemoryAllocatorState> Handle => _handle;

    private ref MemoryAllocatorState State => ref MemoryRegistryFunctions.GetAllocator(_handle);

    public MemoryBlock Allocate(
        int size,
        int alignment = DefaultAlignment,
        MemoryCallSite callSite = default)
    {
        return Allocate(size, alignment, isForNextFrame: false, callSite);
    }

    public MemoryBlock AllocateForNextFrame(
        int size,
        int alignment = DefaultAlignment,
        MemoryCallSite callSite = default)
    {
        return Allocate(size, alignment, isForNextFrame: true, callSite);
    }

    public Span<T> Allocate<T>(
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return Allocate(MemoryAllocatorFunctions.GetSize<T>(count), DefaultAlignment, isForNextFrame: false, callSite).AsSpan<T>();
    }

    public Span<T> AllocateForNextFrame<T>(
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return Allocate(MemoryAllocatorFunctions.GetSize<T>(count), DefaultAlignment, isForNextFrame: true, callSite).AsSpan<T>();
    }

    internal static MemoryFrame Create(
        MemoryAllocator source,
        StringName name)
    {
        return new MemoryFrame(MemoryAllocatorFunctions.Create(source.Budget, source.Handle, name, 0));
    }

    internal static void Clear(Handle<MemoryAllocatorState> stack)
    {
        if (!stack.IsNone)
        {
            MemoryStackFunctions.Clear(ref MemoryRegistryFunctions.GetAllocator(stack));
        }
    }

    private MemoryBlock Allocate(
        int size,
        int alignment,
        bool isForNextFrame,
        MemoryCallSite callSite)
    {
        unsafe
        {
            if (!IsAlive)
            {
                if (Checks.IsEnabled)
                {
                    Checks.Fail("Frame memory was used after its memory was destroyed, or before it was made."u8);
                }

                return default;
            }

            if (!MemoryAllocatorFunctions.IsValidRequest(size, alignment))
            {
                if (Checks.IsEnabled)
                {
                    Checks.Fail("Frame memory was asked for {0} bytes aligned to {1} at {2}: sizes can't be negative, and alignments are powers of two up to {3}."u8, size, alignment, callSite, MemoryAllocatorFunctions.MaximumAlignment);
                }

                return default;
            }

            ref var state = ref State;
            ref var memory = ref MemoryRegistryFunctions.GetState();
            ref var thread = ref MemoryThreadFunctions.Find();
            if (Unsafe.IsNullRef(ref thread))
            {
                Checks.Fail("Frame memory is for {0} threads at most."u8, MemoryState.MaximumThreadCount);
                return default;
            }

            var frame = Volatile.Read(ref memory.Frame);
            var stack = isForNextFrame ? ((frame & 1) == 0 ? thread.EvenFrameStack : thread.OddFrameStack) : thread.SingleFrameStack;
            if (stack.IsNone)
            {
                Memory.AddFrameStacks(ref thread);
                stack = isForNextFrame ? ((frame & 1) == 0 ? thread.EvenFrameStack : thread.OddFrameStack) : thread.SingleFrameStack;
            }

            var address = stack.IsNone ? null : MemoryStackFunctions.Allocate(ref MemoryRegistryFunctions.GetAllocator(stack), (nuint)size, (nuint)alignment, isUpper: false);
            if (address == null)
            {
                Checks.Fail("Frame memory on this thread ran out: {0} more bytes were asked for at {1}."u8, size, callSite);
                return default;
            }

            NativeMemory.Clear(address, (nuint)size);
            MemoryAllocatorFunctions.Record(ref state, _handle.Id, MemoryEventKind.Allocate, size, callSite.Id);
            return new MemoryBlock(address, size, stack.Id, frame + (isForNextFrame ? 2 : 1));
        }
    }
}
