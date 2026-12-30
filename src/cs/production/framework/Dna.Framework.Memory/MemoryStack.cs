// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryStack
{
    private readonly MemoryStackState* _state;
    private readonly uint _generation;

    private MemoryStack(MemoryStackState* state)
    {
        _state = state;
        unsafe
        {
            _generation = state->Generation;
        }
    }

    public bool IsAlive
    {
        get
        {
            unsafe
            {
                return _state != null && _state->Generation == _generation;
            }
        }
    }

    internal MemoryStackArray* TopArray
    {
        get
        {
            unsafe
            {
                return IsAlive ? _state->Top : null;
            }
        }
    }

    public static MemoryStack Create(MemoryAllocator allocator, MemoryCallSite callSite = default)
    {
        var state = allocator.AllocateStack(callSite);
        return state == null ? default : new MemoryStack(state);
    }

    [EndsRef]
    public void Clear()
    {
        if (CheckUsable())
        {
            MemoryStackFunctions.Clear(_state);
        }
    }

    [EndsRef]
    public void Destroy()
    {
        if (_state == null || (!Checks.IsEnabled && !IsAlive) || !CheckUsable())
        {
            return;
        }

        unsafe
        {
            if (MemoryStackFunctions.EndGeneration(ref _state->Generation, _generation))
            {
                MemoryStackFunctions.Destroy(_state);
            }
        }
    }

    internal MemoryStackArray* AddArray(
        int itemBytes,
        int capacity,
        MemoryCallSite callSite)
    {
        if (!CheckUsable())
        {
            return null;
        }

        var array = MemoryStackFunctions.AddArray(_state, itemBytes, capacity, callSite.Id);
        if (array == null)
        {
            Checks.Fail("An array, a string or a map didn't fit on its MemoryStack: that holds {0} bytes in all, as MemoryOptions.MaximumStackBytes says, and only while the computer has memory left."u8, MemoryStackFunctions.MaximumBytes);
        }

        return array;
    }

    private bool CheckUsable()
    {
        if (IsAlive)
        {
            return true;
        }

        Checks.Fail("A MemoryStack was used before it was made, after making it failed, or after it was destroyed."u8);
        return false;
    }
}
