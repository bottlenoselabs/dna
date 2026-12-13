// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal unsafe struct HandleTable<T>
    where T : unmanaged
{
    private HandleSlot<T>* _slots;
    private uint _capacity;
    private uint _highestId;
    private uint _firstFreeId;
    private MemoryLock _lock;

    public readonly uint HighestId => Volatile.Read(in _highestId);

    public static nuint GetSize(uint capacity)
    {
        return ((nuint)capacity + 1) * (nuint)sizeof(HandleSlot<T>);
    }

    public void Initialize(byte* zeroedMemory, uint capacity)
    {
        _slots = (HandleSlot<T>*)zeroedMemory;
        _capacity = capacity;
    }

    public Handle<T> Add()
    {
        _lock.Enter();
        var id = TakeId();
        if (id == 0)
        {
            _lock.Exit();
            return default;
        }

        var slot = _slots + id;
        var generation = slot->Generation + 1;
        slot->State = default;
        Volatile.Write(ref slot->Generation, generation);
        _lock.Exit();
        return new Handle<T>(id, generation);
    }

    public bool Remove(Handle<T> handle)
    {
        _lock.Enter();
        var isAlive = IsAlive(handle);
        if (isAlive)
        {
            var slot = _slots + handle.Id;
            Volatile.Write(ref slot->Generation, handle.Generation + 1);
            slot->NextFreeId = _firstFreeId;
            _firstFreeId = handle.Id;
        }

        _lock.Exit();
        return isAlive;
    }

    public readonly bool IsAlive(Handle<T> handle)
    {
        return !handle.IsNone && Volatile.Read(ref _slots[handle.Id].Generation) == handle.Generation;
    }

    public readonly ref T GetState(uint id)
    {
        return ref _slots[id].State;
    }

    public readonly bool TryGetHandle(uint id, out Handle<T> handle)
    {
        var generation = Volatile.Read(ref _slots[id].Generation);
        var isTaken = HandleSlot<T>.IsTaken(generation);
        handle = isTaken ? new Handle<T>(id, generation) : default;
        return isTaken;
    }

    private uint TakeId()
    {
        var id = _firstFreeId;
        if (id != 0)
        {
            _firstFreeId = _slots[id].NextFreeId;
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
}
