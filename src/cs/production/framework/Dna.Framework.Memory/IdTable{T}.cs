// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct IdTable<T>
    where T : unmanaged
{
    private IdSlot<T>* _slots;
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
        return ((nuint)capacity + 1) * (nuint)sizeof(IdSlot<T>);
    }

    public void Initialize(byte* zeroedMemory, uint capacity)
    {
        _slots = (IdSlot<T>*)zeroedMemory;
        _capacity = capacity;
    }

    public void StartGenerationsAfter(uint generation)
    {
        _firstGeneration = IdSlot<T>.IsTaken(generation) ? generation + 1 : generation;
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

    public IdTableId<T> Add(in T state)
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
        return new IdTableId<T>(slotNumber, generation);
    }

    public bool Remove(IdTableId<T> id)
    {
        if (!IsAlive(id))
        {
            return false;
        }

        ref var slot = ref GetSlot(id.Slot);
        Volatile.Write(ref slot.Generation, id.Generation + 1);
        slot.NextFreeSlot = _firstFreeSlot;
        _firstFreeSlot = id.Slot;
        return true;
    }

    public readonly bool IsAlive(IdTableId<T> id)
    {
        return !id.IsNone && id.Slot <= _capacity && Volatile.Read(ref GetSlot(id.Slot).Generation) == id.Generation;
    }

    public readonly ref T GetState(uint slot)
    {
        return ref GetSlot(slot).State;
    }

    public readonly bool TryGetId(uint slot, out IdTableId<T> id)
    {
        var generation = Volatile.Read(ref GetSlot(slot).Generation);
        var isTaken = IdSlot<T>.IsTaken(generation);
        id = isTaken ? new IdTableId<T>(slot, generation) : default;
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

    private readonly ref IdSlot<T> GetSlot(uint slot)
    {
        unsafe
        {
            return ref _slots[slot];
        }
    }
}
