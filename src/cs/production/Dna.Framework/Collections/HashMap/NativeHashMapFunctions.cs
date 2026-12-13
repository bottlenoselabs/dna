// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework;

internal static unsafe class NativeHashMapFunctions
{
    public const int MinimumSlotCount = 8;

    public static int GetSlotCount(
        int capacity,
        int entrySize)
    {
        var needed = Math.Max(((long)capacity * 4 + 2) / 3, MinimumSlotCount);
        var slots = (long)BitOperations.RoundUpToPowerOf2((ulong)needed);
        return slots * entrySize > int.MaxValue ? 0 : (int)slots;
    }

    public static uint Hash(int hashCode)
    {
        var hash = (uint)hashCode;
        hash ^= hash >> 16;
        hash *= 0x7FEB352D;
        hash ^= hash >> 15;
        hash *= 0x846CA68B;
        hash ^= hash >> 16;
        return hash;
    }
}
