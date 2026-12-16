// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct MemoryCallSiteCounts
{
    private readonly int* _counts;

    private MemoryCallSiteCounts(int* counts)
    {
        _counts = counts;
    }

    private Span<int> Counts
    {
        get
        {
            unsafe
            {
                return new Span<int>(_counts, MemoryCallSites.MaximumCount);
            }
        }
    }

    public static MemoryCallSiteCounts Create()
    {
        unsafe
        {
            return new MemoryCallSiteCounts((int*)NativeMemory.AllocZeroed(MemoryCallSites.MaximumCount, sizeof(int)));
        }
    }

    public void Add(int callSite)
    {
        if ((uint)callSite < MemoryCallSites.MaximumCount)
        {
            Counts[callSite]++;
        }
    }

    public int TakeLargest(out int callSite)
    {
        callSite = 0;
        var largest = 0;
        for (var i = 0; i < MemoryCallSites.MaximumCount; i++)
        {
            if (Counts[i] > largest)
            {
                largest = Counts[i];
                callSite = i;
            }
        }

        Counts[callSite] = 0;
        return largest;
    }

    public void Destroy()
    {
        unsafe
        {
            NativeMemory.Free(_counts);
        }
    }
}
