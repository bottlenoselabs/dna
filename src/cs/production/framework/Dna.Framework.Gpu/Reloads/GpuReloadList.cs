// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GpuReloadList
{
    private MemoryBlock _first;
    private MemoryLock _lock;

    public void Add(MemoryBlock added, ref MemoryBlock next)
    {
        _lock.Enter();
        next = _first;
        _first = added;
        _lock.Exit();
    }

    public MemoryBlock TakeAll()
    {
        _lock.Enter();
        var first = _first;
        _first = default;
        _lock.Exit();
        return first;
    }
}
