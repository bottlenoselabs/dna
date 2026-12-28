// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal static class ArrayFrozenFunctions
{
    public static void Insert<T>(
        ref ArrayFrozen<T> items,
        int index,
        in T item)
        where T : unmanaged
    {
        var changed = ArrayFrozen.Create<T>(Memory.Allocator, items.Count + 1);
        var before = items.AsSpan();
        var after = changed.AsSpan();
        before[..index].CopyTo(after);
        after[index] = item;
        before[index..].CopyTo(after[(index + 1)..]);
        items.Destroy();
        items = changed;
    }

    public static void RemoveAt<T>(ref ArrayFrozen<T> items, int index)
        where T : unmanaged
    {
        var changed = ArrayFrozen.Create<T>(Memory.Allocator, items.Count - 1);
        var before = items.AsSpan();
        var after = changed.AsSpan();
        before[..index].CopyTo(after);
        before[(index + 1)..].CopyTo(after[index..]);
        items.Destroy();
        items = changed;
    }
}
