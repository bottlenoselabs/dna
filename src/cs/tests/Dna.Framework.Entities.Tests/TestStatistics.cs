// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class TestStatistics
{
    public static MemoryAllocatorStatistics Get(ReadOnlySpan<byte> name)
    {
        Span<MemoryAllocatorStatistics> statistics = stackalloc MemoryAllocatorStatistics[Memory.AllocatorCount];
        var count = Memory.GetStatistics(statistics);
        var found = default(MemoryAllocatorStatistics);
        var foundCount = 0;
        for (var i = 0; i < count; i++)
        {
            if (statistics[i].Name == new StringInline(name))
            {
                found = statistics[i];
                foundCount++;
            }
        }

        Assert.Equal(1, foundCount);
        return found;
    }
}
