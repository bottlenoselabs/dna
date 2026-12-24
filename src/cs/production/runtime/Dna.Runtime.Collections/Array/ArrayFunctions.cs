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

    public static long GetRangeSizeBytes<T>(int capacity)
        where T : unmanaged
    {
        return MemoryRange.SizeBytes + ((long)capacity * sizeof(T));
    }

    public static void SetRangeCapacity<T>(MemoryRange* range)
        where T : unmanaged
    {
        unsafe
        {
            range->Capacity = (int)((range->CommittedBytes - MemoryRange.SizeBytes) / sizeof(T));
        }
    }

    public static bool GrowRange<T>(MemoryRange* range, int capacity)
        where T : unmanaged
    {
        unsafe
        {
            if (!MemoryRangeFunctions.Grow(ref *range, GetRangeSizeBytes<T>(capacity)))
            {
                Checks.Fail(
                    "An ArrayDynamic of {0} items couldn't grow to {1}: it gets at most {2} MB, and only while the computer has memory left."u8,
                    range->Count,
                    capacity,
                    MemoryRangeFunctions.ReservedBytes / MemoryOptions.Megabyte);
                return false;
            }
        }

        SetRangeCapacity<T>(range);
        return true;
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
