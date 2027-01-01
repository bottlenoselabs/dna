// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryAllocator
{
    public const int DefaultAlignment = 16;

    private readonly TableHandle<MemoryAllocatorState> _handle;

    internal MemoryAllocator(TableHandle<MemoryAllocatorState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => MemoryRegistryFunctions.IsAlive(_handle);

    public StringInline Name => IsAlive ? State.Name : default;

    public MemoryBudget Budget => IsAlive ? new MemoryBudget(State.Budget) : default;

    public long AllocatedBytes => IsAlive ? Volatile.Read(ref State.AllocatedBytes) : 0;

    public long LiveCount => IsAlive ? Volatile.Read(ref State.LiveCount) : 0;

    internal TableHandle<MemoryAllocatorState> Handle => _handle;

    private ref MemoryAllocatorState State => ref MemoryRegistryFunctions.GetAllocator(_handle);

    public MemoryBlock Allocate(
        int size,
        int alignment = DefaultAlignment,
        MemoryCallSite callSite = default)
    {
        if (!CheckAlive() || !CheckRequest(size, alignment, callSite))
        {
            return default;
        }

        var address = MemoryAllocatorFunctions.AllocateFrom(_handle, (nuint)size, (nuint)alignment, callSite.Id);
        if (address == null)
        {
            Checks.Fail("The allocator '{0}' couldn't get {1} bytes at {2}."u8, State.Name, size, callSite);
            return default;
        }

        MemoryThreadFunctions.AddAllocation(size);
        return new MemoryBlock(address, size, _handle.Slot);
    }

    public MemoryBlock Allocate<T>(
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return Allocate(MemoryAllocatorFunctions.GetSize<T>(count), DefaultAlignment, callSite);
    }

    public MemoryBlock Reallocate(
        in MemoryBlock block,
        int size,
        int alignment = DefaultAlignment,
        MemoryCallSite callSite = default)
    {
        if (block.IsEmpty)
        {
            return Allocate(size, alignment, callSite);
        }

        if (!CheckAlive() || !CheckRequest(size, alignment, callSite) || !CheckOwn(block, callSite))
        {
            return default;
        }

        var address = MemoryAllocatorFunctions.ReallocateFrom(_handle, block.Address, (nuint)block.Length, (nuint)size, (nuint)alignment, callSite.Id);
        if (address == null)
        {
            Checks.Fail("The allocator '{0}' couldn't grow a block from {1} to {2} bytes at {3}."u8, State.Name, block.Length, size, callSite);
            return default;
        }

        MemoryThreadFunctions.AddAllocation(size);
        return new MemoryBlock(address, size, _handle.Slot);
    }

    public void Free(
        in MemoryBlock block,
        MemoryCallSite callSite = default)
    {
        if (block.IsEmpty || !CheckAlive() || !CheckOwn(block, callSite))
        {
            return;
        }

        if (!MemoryAllocatorFunctions.FreeFrom(_handle, block.Address, (nuint)block.Length))
        {
            Checks.Fail("A block was given back to the allocator '{0}' at {1} that it isn't lending: it was given back or grown already, or it's from another allocator."u8, State.Name, callSite);
        }
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        MemoryAllocatorFunctions.ReportLeaks(_handle);
        MemoryRegistryFunctions.RemoveAllocator(_handle);
    }

    internal MemoryStackState* AllocateStack(MemoryCallSite callSite)
    {
        if (!CheckAlive())
        {
            return null;
        }

        var stack = MemoryStackFunctions.Create(_handle, callSite.Id);
        if (stack == null)
        {
            Checks.Fail("The allocator '{0}' couldn't make an ArrayDynamic or a MemoryStack that holds {1} bytes at {2}: the computer has no memory or addresses left. Destroy some first, or make MemoryOptions.MaximumStackBytes smaller."u8, State.Name, MemoryStackFunctions.MaximumBytes, callSite);
        }

        return stack;
    }

    internal static MemoryAllocator Create(MemoryBudget budget, StringInline name)
    {
        return new MemoryAllocator(MemoryAllocatorFunctions.Create(budget, default, name));
    }

    private bool CheckAlive()
    {
        if (IsAlive)
        {
            return true;
        }

        if (Checks.IsEnabled)
        {
            Checks.Fail("A memory allocator was used after it was destroyed, or before it was made."u8);
        }

        return false;
    }

    private bool CheckRequest(
        int size,
        int alignment,
        MemoryCallSite callSite)
    {
        if (MemoryAllocatorFunctions.IsValidRequest(size, alignment))
        {
            return true;
        }

        if (Checks.IsEnabled)
        {
            Checks.Fail("The allocator '{0}' was asked for {1} bytes aligned to {2} at {3}: sizes can't be negative, and alignments are powers of two up to {4}."u8, State.Name, size, alignment, callSite, MemoryAllocatorFunctions.MaximumAlignment);
        }

        return false;
    }

    private bool CheckOwn(in MemoryBlock block, MemoryCallSite callSite)
    {
        if (!Checks.IsEnabled || block.AllocatorId == _handle.Slot)
        {
            return true;
        }

        Checks.Fail("A block of another allocator was given to the allocator '{0}' at {1}."u8, State.Name, callSite);
        return false;
    }
}
