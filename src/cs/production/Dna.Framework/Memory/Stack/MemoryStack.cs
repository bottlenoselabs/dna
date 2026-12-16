// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryStack
{
    public const int DefaultAlignment = 16;

    private readonly Handle<MemoryAllocatorState> _handle;

    internal MemoryStack(Handle<MemoryAllocatorState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => MemoryRegistryFunctions.IsAlive(_handle);

    public StringName Name => IsAlive ? State.Name : default;

    public long Capacity => IsAlive ? (long)State.Capacity : 0;

    public long Used => IsAlive ? (long)(State.Lower + State.Upper) : 0;

    public MemoryStackMark Mark => new(_handle.Id, (long)State.Lower, isUpper: false);

    public MemoryStackMark UpperMark => new(_handle.Id, (long)State.Upper, isUpper: true);

    internal Handle<MemoryAllocatorState> Handle => _handle;

    private ref MemoryAllocatorState State => ref MemoryRegistryFunctions.GetAllocator(_handle);

    public MemoryBlock Allocate(
        int size,
        int alignment = DefaultAlignment,
        MemoryCallSite callSite = default)
    {
        return Allocate(size, alignment, isUpper: false, callSite);
    }

    public MemoryBlock AllocateUpper(
        int size,
        int alignment = DefaultAlignment,
        MemoryCallSite callSite = default)
    {
        return Allocate(size, alignment, isUpper: true, callSite);
    }

    public Span<T> Allocate<T>(
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return Allocate(MemoryAllocatorFunctions.GetSize<T>(count), DefaultAlignment, isUpper: false, callSite).AsSpan<T>();
    }

    public Span<T> AllocateUpper<T>(
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return Allocate(MemoryAllocatorFunctions.GetSize<T>(count), DefaultAlignment, isUpper: true, callSite).AsSpan<T>();
    }

    public void FreeToMark(MemoryStackMark mark)
    {
        if (!CheckAlive())
        {
            return;
        }

        if (Checks.IsEnabled && mark.AllocatorId != _handle.Id)
        {
            Checks.Fail("A mark of another allocator was given to the stack '{0}'."u8, State.Name);
            return;
        }

        MemoryStackFunctions.FreeTo(ref State, (nuint)mark.Offset, mark.IsUpper);
        MemoryAllocatorFunctions.Record(ref State, _handle.Id, MemoryEventKind.Reset, mark.Offset, 0);
    }

    public void Clear()
    {
        if (!CheckAlive())
        {
            return;
        }

        MemoryStackFunctions.Clear(ref State);
        MemoryAllocatorFunctions.Record(ref State, _handle.Id, MemoryEventKind.Reset, 0, 0);
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        MemoryAllocatorFunctions.Destroy(_handle);
    }

    internal static MemoryStack Create(
        MemoryAllocator source,
        StringName name,
        long capacity,
        uint parentId)
    {
        if (capacity is < 0 or > int.MaxValue)
        {
            Checks.Fail("The stack '{0}' was asked for a capacity of {1} bytes."u8, name, capacity);
            return default;
        }

        var handle = MemoryAllocatorFunctions.Create(source.Budget, source.Handle, name, parentId);
        if (handle.IsNone)
        {
            return default;
        }

        if (!MemoryStackFunctions.Initialize(ref MemoryRegistryFunctions.GetAllocator(handle), (nuint)capacity))
        {
            MemoryRegistryFunctions.RemoveAllocator(handle);
            Checks.Fail("The stack '{0}' couldn't get {1} bytes from the allocator '{2}'."u8, name, capacity, source.Name);
            return default;
        }

        return new MemoryStack(handle);
    }

    private MemoryBlock Allocate(
        int size,
        int alignment,
        bool isUpper,
        MemoryCallSite callSite)
    {
        unsafe
        {
            if (!CheckAlive() || !CheckSize(size, alignment))
            {
                return default;
            }

            ref var state = ref State;
            var address = MemoryStackFunctions.Allocate(ref state, (nuint)size, (nuint)alignment, isUpper);
            if (address == null)
            {
                Checks.Fail("The stack '{0}' has {1} bytes left of {2}, and {3} more were asked for at {4}."u8, state.Name, (long)(state.Capacity - state.Lower - state.Upper), (long)state.Capacity, size, callSite);
                return default;
            }

            NativeMemory.Clear(address, (nuint)size);
            MemoryAllocatorFunctions.Record(ref state, _handle.Id, MemoryEventKind.Allocate, size, callSite.Id);
            return new MemoryBlock(address, size, _handle.Id, 0);
        }
    }

    private bool CheckAlive()
    {
        if (IsAlive)
        {
            return true;
        }

        if (Checks.IsEnabled)
        {
            Checks.Fail("A memory stack was used after it was destroyed, or before it was made."u8);
        }

        return false;
    }

    private static bool CheckSize(int size, int alignment)
    {
        if (MemoryAllocatorFunctions.IsValidRequest(size, alignment))
        {
            return true;
        }

        if (Checks.IsEnabled)
        {
            Checks.Fail("A memory stack was asked for {0} bytes aligned to {1}: sizes can't be negative, and alignments are powers of two up to {2}."u8, size, alignment, MemoryAllocatorFunctions.MaximumAlignment);
        }

        return false;
    }
}
