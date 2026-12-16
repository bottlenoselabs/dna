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
            unsafe
            {
                _counts[callSite]++;
            }
        }
    }

    public int TakeLargest(out int callSite)
    {
        callSite = 0;
        var largest = 0;
        for (var i = 0; i < MemoryCallSites.MaximumCount; i++)
        {
            unsafe
            {
                if (_counts[i] > largest)
                {
                    largest = _counts[i];
                    callSite = i;
                }
            }
        }

        unsafe
        {
            _counts[callSite] = 0;
        }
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
