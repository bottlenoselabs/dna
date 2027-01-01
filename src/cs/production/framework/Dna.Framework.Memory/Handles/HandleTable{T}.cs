// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct HandleTable<T>
    where T : unmanaged
{
    private HandleSlot<T>* _slots;
    private uint _capacity;
    private uint _highestSlot;
    private uint _firstFreeSlot;
    private uint _firstGeneration;

    public readonly uint HighestSlot
    {
        get
        {
            unsafe
            {
                return Volatile.Read(ref Unsafe.AsRef(in _highestSlot));
            }
        }
    }

    public readonly uint Capacity => _capacity;

    public static nuint GetSize(uint capacity)
    {
        return ((nuint)capacity + 1) * (nuint)sizeof(HandleSlot<T>);
    }

    public void Initialize(byte* zeroedMemory, uint capacity)
    {
        _slots = (HandleSlot<T>*)zeroedMemory;
        _capacity = capacity;
    }

    public void StartGenerationsAfter(uint generation)
    {
        _firstGeneration = HandleSlot<T>.IsTaken(generation) ? generation + 1 : generation;
    }

    public readonly uint GetHighestGeneration()
    {
        var highest = _firstGeneration;
        for (var slot = 1u; slot <= HighestSlot; slot++)
        {
            highest = Math.Max(highest, Volatile.Read(ref GetSlot(slot).Generation));
        }

        return highest;
    }

    public TableHandle<T> Add(in T state)
    {
        var slotNumber = TakeSlot();
        if (slotNumber == 0)
        {
            return default;
        }

        ref var slot = ref GetSlot(slotNumber);
        var generation = (slot.Generation == 0 ? _firstGeneration : slot.Generation) + 1;
        slot.State = state;
        Volatile.Write(ref slot.Generation, generation);
        return new TableHandle<T>(slotNumber, generation);
    }

    public bool Remove(TableHandle<T> handle)
    {
        if (!IsAlive(handle))
        {
            return false;
        }

        ref var slot = ref GetSlot(handle.Slot);
        Volatile.Write(ref slot.Generation, handle.Generation + 1);
        slot.NextFreeSlot = _firstFreeSlot;
        _firstFreeSlot = handle.Slot;
        return true;
    }

    public readonly bool IsAlive(TableHandle<T> handle)
    {
        return !handle.IsNone && handle.Slot <= _capacity && Volatile.Read(ref GetSlot(handle.Slot).Generation) == handle.Generation;
    }

    public readonly ref T GetState(uint slot)
    {
        return ref GetSlot(slot).State;
    }

    public readonly bool TryGetHandle(uint slot, out TableHandle<T> handle)
    {
        var generation = Volatile.Read(ref GetSlot(slot).Generation);
        var isTaken = HandleSlot<T>.IsTaken(generation);
        handle = isTaken ? new TableHandle<T>(slot, generation) : default;
        return isTaken;
    }

    private uint TakeSlot()
    {
        var slot = _firstFreeSlot;
        if (slot != 0)
        {
            _firstFreeSlot = GetSlot(slot).NextFreeSlot;
            return slot;
        }

        if (_highestSlot == _capacity)
        {
            return 0;
        }

        slot = _highestSlot + 1;
        Volatile.Write(ref _highestSlot, slot);
        return slot;
    }

    private readonly ref HandleSlot<T> GetSlot(uint slot)
    {
        unsafe
        {
            return ref _slots[slot];
        }
    }
}
