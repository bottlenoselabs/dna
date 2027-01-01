// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class EntityComponentIndex<T>
    where T : unmanaged
{
    private static int _number;

    public static int Value
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            var number = Volatile.Read(ref _number);
            return number != 0 ? number - 1 : Add();
        }
    }

    public static int Register(ulong nameHash)
    {
        var index = EntityComponents.FindOrAdd(nameHash, Volatile.Read(ref _number) - 1);
        Set(index);
        return index;
    }

    public static void Set(int index)
    {
        Volatile.Write(ref _number, index + 1);
    }

    private static int Add()
    {
        var index = EntityComponents.Add();
        if (index < 0)
        {
            return -1;
        }

        var found = Interlocked.CompareExchange(ref _number, index + 1, 0);
        return found == 0 ? index : found - 1;
    }
}
