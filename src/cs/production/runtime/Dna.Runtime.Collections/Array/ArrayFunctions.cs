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

    public static bool Grow(DataStackArray* array, long itemCount)
    {
        if (DataStackFunctions.GrowArray(array, itemCount))
        {
            return true;
        }

        if (DataStackFunctions.IsTop(array))
        {
            Checks.Fail("An ArrayDynamic couldn't grow to {0} items: it gets at most {1} MB, and only while the computer has memory left."u8, itemCount, DataStackFunctions.ReservedBytes / MemoryOptions.Megabyte);
        }
        else
        {
            Checks.Fail("An ArrayDynamic can't grow to {0} items while there's another array above it on its DataStack."u8, itemCount);
        }

        return false;
    }

    public static byte* GrowForAdder(DataStackArray* array, byte* next)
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

    public static void EndAdding<T>(DataStackArray* array, T* next)
        where T : unmanaged
    {
        unsafe
        {
            if (array == null || (Checks.IsEnabled && (array->Generation & DataStackArray.AddingBit) == 0))
            {
                Checks.Fail("An ArrayAdder was ended before BeginAdding, or it or a copy of it was ended already."u8);
                return;
            }

            array->Count = (int)(next - (T*)(array + 1));
            array->Generation &= ~DataStackArray.AddingBit;
        }
    }

    public static void Destroy(DataStackArray* array)
    {
        unsafe
        {
            if (array->OwnsStack)
            {
                DataStackFunctions.Destroy(array->Stack);
            }
            else if (!DataStackFunctions.RemoveArray(array))
            {
                Checks.Fail("An ArrayDynamic was destroyed before the array above it on its DataStack."u8);
            }
        }
    }

    public static void FailUse(DataStackArray* array, uint generation)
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

    public static bool IsAlive(DataStackArray* array, uint generation)
    {
        unsafe
        {
            return array != null && (array->Generation & ~DataStackArray.AddingBit) == generation;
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
