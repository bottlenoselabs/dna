// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryPool
{
    private readonly IdTableId<MemoryAllocatorState> _id;

    internal MemoryPool(IdTableId<MemoryAllocatorState> id)
    {
        _id = id;
    }

    public bool IsAlive => MemoryRegistryFunctions.IsAlive(_id);

    public StringInline Name => IsAlive ? State.Name : default;

    public int BlockSize => IsAlive ? State.BlockSize : 0;

    public int BlockCount => IsAlive ? (int)(State.Capacity / (nuint)State.BlockSize) : 0;

    public long LiveCount => IsAlive ? Volatile.Read(ref State.LiveCount) : 0;

    public bool IsFull => LiveCount >= BlockCount;

    private ref MemoryAllocatorState State => ref MemoryRegistryFunctions.GetAllocator(_id);

    public MemoryBlock Allocate(
        MemoryCallSite callSite = default)
    {
        if (!CheckAlive())
        {
            return default;
        }

        var address = AllocateUninitialized(callSite);
        if (address == null)
        {
            return default;
        }

        var size = State.BlockSize;
        unsafe
        {
            NativeMemory.Clear(address, (nuint)size);
        }
        return new MemoryBlock(address, size, _id.Slot);
    }

    public void Free(
        in MemoryBlock block,
        MemoryCallSite callSite = default)
    {
        if (block.IsEmpty || !CheckAlive())
        {
            return;
        }

        if (Checks.IsEnabled && block.AllocatorId != _id.Slot)
        {
            Checks.Fail("A block of another allocator was given back to the pool '{0}' at {1}."u8, State.Name, callSite);
            return;
        }

        Free(block.Address, callSite);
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

    internal static MemoryPool Create(
        MemoryAllocator source,
        StringInline name,
        int blockSize,
        int blockCount,
        int alignment)
    {
        var stride = (long)MemoryAllocatorFunctions.AlignUp((nuint)Math.Max(blockSize, sizeof(nint)), (nuint)Math.Max(alignment, 1));
        if (blockSize <= 0 || blockCount <= 0 || stride * blockCount > int.MaxValue || !MemoryAllocatorFunctions.IsValidRequest(blockSize, alignment))
        {
            Checks.Fail("The pool '{0}' was asked for {1} blocks of {2} bytes aligned to {3}: counts and sizes are positive, a pool holds 2 GB at most, and alignments are powers of two up to {4}."u8, name, blockCount, blockSize, alignment, MemoryAllocatorFunctions.MaximumAlignment);
            return default;
        }

        var id = MemoryAllocatorFunctions.Create(source.Budget, source.Id, name);
        if (id.IsNone)
        {
            return default;
        }

        if (!MemoryPoolFunctions.Initialize(ref MemoryRegistryFunctions.GetAllocator(id), blockSize, blockCount, alignment))
        {
            MemoryRegistryFunctions.RemoveAllocator(id);
            Checks.Fail("The pool '{0}' couldn't get memory for {1} blocks of {2} bytes."u8, name, blockCount, blockSize);
            return default;
        }

        return new MemoryPool(id);
    }

    internal byte* AllocateUninitialized(
        MemoryCallSite callSite)
    {
        ref var state = ref State;
        var address = MemoryPoolFunctions.Allocate(ref state);
        if (address == null)
        {
            Checks.Fail("The pool '{0}' is full: all {1} of its blocks are lent, and one more was asked for at {2}."u8, state.Name, state.Capacity / (nuint)state.BlockSize, callSite);
            return null;
        }

        MemoryThreadFunctions.AddAllocation(state.BlockSize);
        if (Checks.IsEnabled)
        {
            MemoryAllocatorFunctions.Track(_id.Slot, address, (nuint)state.BlockSize, callSite.Id);
        }

        MemoryAllocatorFunctions.Record(ref state, _id.Slot, MemoryEventKind.Allocate, state.BlockSize, callSite.Id);
        return address;
    }

    internal bool Contains(byte* address)
    {
        return IsAlive && MemoryPoolFunctions.Contains(ref State, address);
    }

    internal void Free(
        byte* address,
        MemoryCallSite callSite)
    {
        ref var state = ref State;
        if (Checks.IsEnabled && !MemoryAllocatorFunctions.Untrack(_id.Slot, address, (nuint)state.BlockSize))
        {
            Checks.Fail("A block was given back to the pool '{0}' at {1} that it isn't lending: it was given back already, or it's from another allocator."u8, state.Name, callSite);
            return;
        }

        MemoryPoolFunctions.Free(ref state, address);
        MemoryAllocatorFunctions.Record(ref state, _id.Slot, MemoryEventKind.Free, state.BlockSize, callSite.Id);
    }

    private bool CheckAlive()
    {
        if (IsAlive)
        {
            return true;
        }

        if (Checks.IsEnabled)
        {
            Checks.Fail("A memory pool was used after it was destroyed, or before it was made."u8);
        }

        return false;
    }
}
