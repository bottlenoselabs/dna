// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public ref struct ArrayAdder<T>
    where T : unmanaged
{
    private readonly MemoryStackArray* _array;
    private T* _next;
    private byte* _limit;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ArrayAdder(MemoryStackArray* array)
    {
        _array = array;
        unsafe
        {
            _next = (T*)(array + 1) + array->Count;
            _limit = array->Limit;
            if (Checks.IsEnabled)
            {
                array->Generation |= MemoryStackArray.AddingBit;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Add(in T item)
    {
        unsafe
        {
            if (_next >= _limit)
            {
                _limit = ArrayFunctions.GrowForAdder(_array, (byte*)_next);
                if (_next >= _limit)
                {
                    return false;
                }
            }

            *_next = item;
            _next++;
        }

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void End()
    {
        ArrayFunctions.EndAdding(_array, _next);
        this = default;
    }
}
