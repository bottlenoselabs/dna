// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class ArrayFunctions
{
    public static bool IsCapacityValid<T>(int capacity)
        where T : unmanaged
    {
        return capacity >= 0 && (long)capacity * sizeof(T) <= int.MaxValue - sizeof(ArrayHeader);
    }

    public static int GetSizeBytes<T>(int capacity)
        where T : unmanaged
    {
        return sizeof(ArrayHeader) + (capacity * sizeof(T));
    }

    public static bool Grow(MemoryStackArray* array, long itemCount)
    {
        if (MemoryStackFunctions.GrowArray(array, itemCount))
        {
            return true;
        }

        if (MemoryStackFunctions.IsTop(array))
        {
            Checks.Fail("An ArrayDynamic couldn't grow to {0} items: it can have {1}, its MemoryStack holds {2} bytes for all its arrays, as MemoryOptions.MaximumStackBytes says, and the computer needs to have memory left."u8, itemCount, int.MaxValue, MemoryStackFunctions.MaximumBytes);
        }
        else
        {
            Checks.Fail("An ArrayDynamic can't grow to {0} items while there's another array above it on its MemoryStack."u8, itemCount);
        }

        return false;
    }

    public static byte* GrowForAdder(MemoryStackArray* array, byte* next)
    {
        if (array == null)
        {
            Checks.Fail("An ArrayAdder was used before BeginAdding, or after its End."u8);
            return null;
        }

        unsafe
        {
            var itemCount = ((next - (byte*)(array + 1)) / array->ItemBytes) + 1;
            return Grow(array, itemCount) ? array->Limit : null;
        }
    }

    public static void EndAdding<T>(MemoryStackArray* array, T* next)
        where T : unmanaged
    {
        unsafe
        {
            if (array == null || (Checks.IsEnabled && (array->Generation & MemoryStackArray.AddingBit) == 0))
            {
                Checks.Fail("An ArrayAdder was ended before BeginAdding, or it or a copy of it was ended already."u8);
                return;
            }

            array->Count = (int)(next - (T*)(array + 1));
            array->Generation &= ~MemoryStackArray.AddingBit;
        }
    }

    public static void Destroy(MemoryStackArray* array, uint generation)
    {
        unsafe
        {
            if ((generation & MemoryStackArray.OwnsStackBit) != 0)
            {
                if (MemoryStackFunctions.EndGeneration(ref array->Generation, generation))
                {
                    MemoryStackFunctions.Destroy(array->Stack);
                }
            }
            else if (!MemoryStackFunctions.RemoveArray(array))
            {
                Checks.Fail("An ArrayDynamic was destroyed before the array above it on its MemoryStack."u8);
            }
        }
    }

    public static void FailUse(MemoryStackArray* array, uint generation)
    {
        if (IsAlive(array, generation))
        {
            Checks.Fail("An ArrayDynamic was used while an ArrayAdder added to it: call its End first."u8);
        }
        else
        {
            Checks.Fail("An ArrayDynamic was used before it was made, after making it failed, or after it was destroyed."u8);
        }
    }

    public static bool IsAlive(MemoryStackArray* array, uint generation)
    {
        unsafe
        {
            return array != null && (array->Generation & ~MemoryStackArray.AddingBit) == generation;
        }
    }

    public static ref T FailItem<T>(ArrayDynamic<T> items, int index)
        where T : unmanaged
    {
        var span = items.AsSpan();
        _ = CheckIndex(index, span.Length);
        return ref span[index];
    }

    public static bool CheckIndex(
        int index,
        int count)
    {
        if ((uint)index < (uint)count)
        {
            return true;
        }

        Checks.Fail("The index {0} is outside an array of {1} items."u8, index, count);
        return false;
    }
}
