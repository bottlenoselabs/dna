// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct VulkanSlots
{
    private ArrayBounded<uint> _free;
    private uint _next;
    private uint _count;
    private MemoryLock _lock;

    public bool Initialize(MemoryAllocator allocator, int count)
    {
        _free = ArrayBounded.Create<uint>(allocator, count);
        _next = 1;
        _count = (uint)count;
        return _free.IsAlive;
    }

    public uint Take()
    {
        _lock.Enter();
        uint slot = 0;
        if (!_free.IsEmpty)
        {
            slot = _free[_free.Count - 1];
            _free.RemoveAt(_free.Count - 1);
        }
        else if (_next < _count)
        {
            slot = _next++;
        }

        _lock.Exit();
        return slot;
    }

    public void Give(uint slot)
    {
        if (slot == 0)
        {
            return;
        }

        _lock.Enter();
        _ = _free.Add(slot);
        _lock.Exit();
    }

    public void Destroy()
    {
        _free.Destroy();
        this = default;
    }
}
