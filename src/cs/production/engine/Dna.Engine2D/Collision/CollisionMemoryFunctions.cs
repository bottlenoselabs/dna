// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal static class CollisionMemoryFunctions
{
    public static void Reserve<T>(ref MemoryBlock block, int count)
        where T : unmanaged
    {
        var capacity = block.AsSpan<T>().Length;
        if (capacity >= count)
        {
            return;
        }

        Memory.Allocator.Free(block);
        block = Memory.Allocator.Allocate<T>(Math.Max(count, 2 * capacity));
    }
}
