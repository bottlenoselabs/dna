// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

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

    internal MemoryStackArray* AddArray(int itemBytes, int callSite = 0)
    {
        if (!CheckUsable())
        {
            return null;
        }

        var array = MemoryStackFunctions.AddArray(_state, itemBytes, callSite);
        if (array == null)
        {
            Checks.Fail("An array didn't fit on its MemoryStack: that holds {0} bytes for all its arrays, as MemoryOptions.MaximumStackBytes says, and only while the computer has memory left."u8, MemoryStackFunctions.MaximumBytes);
        }

        return array;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool CheckUsable()
    {
        if (!IsAlive)
        {
            Checks.Fail("A MemoryStack was used before it was made, after making it failed, or after it was destroyed."u8);
            return false;
        }

        if (Checks.IsEnabled && MemoryStackFunctions.IsAddingToTop(_state))
        {
            Checks.Fail("A MemoryStack was used while an ArrayAdder added to the array on top of it: call its End first."u8);
            return false;
        }

        return true;
    }
}
