// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct DataStack
{
    private readonly DataStackState* _state;
    private readonly uint _generation;

    private DataStack(DataStackState* state)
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

    public static DataStack Create(MemoryAllocator allocator, MemoryCallSite callSite = default)
    {
        var state = allocator.AllocateStack(callSite);
        return state == null ? default : new DataStack(state);
    }

    public void Destroy()
    {
        if (_state != null && (Checks.IsEnabled || IsAlive) && CheckUsable())
        {
            DataStackFunctions.Destroy(_state);
        }
    }

    internal DataStackArray* AddArray(int itemBytes)
    {
        if (!CheckUsable())
        {
            return null;
        }

        var array = DataStackFunctions.AddArray(_state, itemBytes);
        if (array == null)
        {
            Checks.Fail("An array didn't fit on its DataStack: that gets at most {0} MB, and only while the computer has memory left."u8, DataStackFunctions.ReservedBytes / MemoryOptions.Megabyte);
        }

        return array;
    }

    private bool CheckUsable()
    {
        if (!IsAlive)
        {
            Checks.Fail("A DataStack was used before it was made, after making it failed, or after it was destroyed."u8);
            return false;
        }

        if (Checks.IsEnabled && DataStackFunctions.IsAddingToTop(_state))
        {
            Checks.Fail("A DataStack was used while an ArrayAdder added to the array on top of it: call its End first."u8);
            return false;
        }

        return true;
    }
}
