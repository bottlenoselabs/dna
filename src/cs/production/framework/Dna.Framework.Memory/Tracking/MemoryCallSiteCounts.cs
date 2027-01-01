// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct MemoryCallSiteCounts
{
    private readonly int* _counts;
    private readonly int _capacity;

    private MemoryCallSiteCounts(int* counts, int capacity)
    {
        _counts = counts;
        _capacity = capacity;
    }

    private Span<int> Counts
    {
        get
        {
            unsafe
            {
                return new Span<int>(_counts, _capacity);
            }
        }
    }

    public static MemoryCallSiteCounts Create()
    {
        var capacity = Math.Max(MemoryRegistryFunctions.CallSiteCapacity, 1);
        unsafe
        {
            return new MemoryCallSiteCounts((int*)NativeMemory.AllocZeroed((nuint)capacity, sizeof(int)), capacity);
        }
    }

    public void Add(int callSite)
    {
        if ((uint)callSite < (uint)_capacity)
        {
            Counts[callSite]++;
        }
    }

    public int TakeLargest(out int callSite)
    {
        callSite = 0;
        var largest = 0;
        for (var i = 0; i < _capacity; i++)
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
