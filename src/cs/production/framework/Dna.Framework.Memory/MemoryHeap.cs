// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryHeap
{
    public const int DefaultAlignment = 16;
    public const int RegionSize = (int)MemoryHeapFunctions.RegionSize;
    public const int LargestRegionBlockSize = (int)MemoryHeapFunctions.LargestChunkSize;

    private readonly IdTableId<MemoryAllocatorState> _id;

    internal MemoryHeap(IdTableId<MemoryAllocatorState> id)
    {
        _id = id;
    }

    public bool IsAlive => MemoryRegistryFunctions.IsAlive(_id);

    public StringInline Name => IsAlive ? State.Name : default;

    private ref MemoryAllocatorState State => ref MemoryRegistryFunctions.GetAllocator(_id);

    public MemoryBlock Allocate(
        int size,
        int alignment = DefaultAlignment,
        MemoryCallSite callSite = default)
    {
        if (!CheckAlive())
        {
            return default;
        }

        if (!MemoryAllocatorFunctions.IsValidRequest(size, alignment))
        {
            if (Checks.IsEnabled)
            {
                Checks.Fail("The heap '{0}' was asked for {1} bytes aligned to {2} at {3}: sizes can't be negative, and alignments are powers of two up to {4}."u8, State.Name, size, alignment, callSite, MemoryAllocatorFunctions.MaximumAlignment);
            }

            return default;
        }

        return MemoryHeapFunctions.IsInRegion((nuint)size, (nuint)alignment)
            ? AllocateFromRegion(size, alignment, callSite)
            : AllocateFromSource(size, alignment, callSite);
    }

    public MemoryBlock Allocate<T>(
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return Allocate(MemoryAllocatorFunctions.GetSize<T>(count), DefaultAlignment, callSite);
    }

    public void Free(
        in MemoryBlock block,
        MemoryCallSite callSite = default)
    {
        if (block.IsEmpty || !CheckAlive())
        {
            return;
        }

        ref var state = ref State;
        if (block.AllocatorId == _id.Slot)
        {
            FreeFromRegion(block, callSite);
        }
        else if (block.AllocatorId == state.Source.Slot)
        {
            FreeFromSource(block, callSite);
        }
        else if (Checks.IsEnabled)
        {
            Checks.Fail("A block of another allocator was given back to the heap '{0}' at {1}."u8, state.Name, callSite);
        }
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        MemoryAllocatorFunctions.ReportLeaks(_id);
        MemoryAllocatorFunctions.Destroy(_id);
    }

    internal static MemoryHeap Create(
        MemoryAllocator source,
        StringInline name)
    {
        return new MemoryHeap(MemoryAllocatorFunctions.Create(source.Budget, source.Id, name));
    }

    private MemoryBlock AllocateFromRegion(
        int size,
        int alignment,
        MemoryCallSite callSite)
    {
        ref var state = ref State;
        var address = MemoryHeapFunctions.Allocate(ref state, (nuint)size, (nuint)alignment);
        if (address == null)
        {
            Checks.Fail("The heap '{0}' couldn't get {1} bytes at {2}."u8, state.Name, size, callSite);
            return default;
        }

        MemoryAllocatorFunctions.AddAllocated(ref state, size);
        MemoryThreadFunctions.AddAllocation(size);
        if (Checks.IsEnabled)
        {
            MemoryAllocatorFunctions.Track(_id.Slot, address, (nuint)size, callSite.Id);
        }

        MemoryAllocatorFunctions.Record(ref state, _id.Slot, MemoryEventKind.Allocate, size, callSite.Id);
        return new MemoryBlock(address, size, _id.Slot);
    }

    private MemoryBlock AllocateFromSource(
        int size,
        int alignment,
        MemoryCallSite callSite)
    {
        ref var state = ref State;
        var address = MemoryAllocatorFunctions.AllocateFrom(state.Source, (nuint)size, (nuint)alignment, callSite.Id);
        if (address == null)
        {
            Checks.Fail("The heap '{0}' couldn't get {1} bytes at {2}."u8, state.Name, size, callSite);
            return default;
        }

        MemoryAllocatorFunctions.AddAllocated(ref state, size);
        MemoryThreadFunctions.AddAllocation(size);
        return new MemoryBlock(address, size, state.Source.Slot);
    }

    private void FreeFromRegion(
        in MemoryBlock block,
        MemoryCallSite callSite)
    {
        ref var state = ref State;
        if (Checks.IsEnabled && !MemoryAllocatorFunctions.Untrack(_id.Slot, block.Address, (nuint)block.Length))
        {
            Checks.Fail("A block was given back to the heap '{0}' at {1} that it isn't lending: it was given back already, or it's from another allocator."u8, state.Name, callSite);
            return;
        }

        MemoryHeapFunctions.Free(ref state, block.Address);
        MemoryAllocatorFunctions.AddFreed(ref state, block.Length);
        MemoryAllocatorFunctions.Record(ref state, _id.Slot, MemoryEventKind.Free, block.Length, callSite.Id);
    }

    private void FreeFromSource(
        in MemoryBlock block,
        MemoryCallSite callSite)
    {
        ref var state = ref State;
        if (!MemoryAllocatorFunctions.FreeFrom(state.Source, block.Address, (nuint)block.Length, callSite.Id))
        {
            Checks.Fail("A block was given back to the heap '{0}' at {1} that it isn't lending: it was given back already, or it's from another allocator."u8, state.Name, callSite);
            return;
        }

        MemoryAllocatorFunctions.AddFreed(ref state, block.Length);
    }

    private bool CheckAlive()
    {
        if (IsAlive)
        {
            return true;
        }

        if (Checks.IsEnabled)
        {
            Checks.Fail("A memory heap was used after it was destroyed, or before it was made."u8);
        }

        return false;
    }
}
