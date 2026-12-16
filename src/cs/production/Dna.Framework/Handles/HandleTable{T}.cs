// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct HandleTable<T>
    where T : unmanaged
{
    private HandleSlot<T>* _slots;
    private uint _capacity;
    private uint _highestId;
    private uint _firstFreeId;

    public readonly uint HighestId
    {
        get
        {
            unsafe
            {
                return Volatile.Read(ref Unsafe.AsRef(in _highestId));
            }
        }
    }

    public static nuint GetSize(uint capacity)
    {
        return ((nuint)capacity + 1) * (nuint)sizeof(HandleSlot<T>);
    }

    public void Initialize(byte* zeroedMemory, uint capacity)
    {
        _slots = (HandleSlot<T>*)zeroedMemory;
        _capacity = capacity;
    }

    public Handle<T> Add(in T state)
    {
        var id = TakeId();
        if (id == 0)
        {
            return default;
        }

        ref var slot = ref GetSlot(id);
        var generation = slot.Generation + 1;
        slot.State = state;
        Volatile.Write(ref slot.Generation, generation);
        return new Handle<T>(id, generation);
    }

    public bool Remove(Handle<T> handle)
    {
        if (!IsAlive(handle))
        {
            return false;
        }

        ref var slot = ref GetSlot(handle.Id);
        Volatile.Write(ref slot.Generation, handle.Generation + 1);
        slot.NextFreeId = _firstFreeId;
        _firstFreeId = handle.Id;
        return true;
    }

    public readonly bool IsAlive(Handle<T> handle)
    {
        return !handle.IsNone && handle.Id <= _capacity && Volatile.Read(ref GetSlot(handle.Id).Generation) == handle.Generation;
    }

    public readonly ref T GetState(uint id)
    {
        return ref GetSlot(id).State;
    }

    public readonly bool TryGetHandle(uint id, out Handle<T> handle)
    {
        var generation = Volatile.Read(ref GetSlot(id).Generation);
        var isTaken = HandleSlot<T>.IsTaken(generation);
        handle = isTaken ? new Handle<T>(id, generation) : default;
        return isTaken;
    }

    private uint TakeId()
    {
        var id = _firstFreeId;
        if (id != 0)
        {
            _firstFreeId = GetSlot(id).NextFreeId;
            return id;
        }

        if (_highestId == _capacity)
        {
            return 0;
        }

        id = _highestId + 1;
        Volatile.Write(ref _highestId, id);
        return id;
    }

    private readonly ref HandleSlot<T> GetSlot(uint id)
    {
        unsafe
        {
            return ref _slots[id];
        }
    }
}
