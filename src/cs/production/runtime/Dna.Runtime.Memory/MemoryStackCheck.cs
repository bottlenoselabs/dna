// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal readonly struct MemoryStackCheck
{
    private readonly bool _isThreadKnown;
    private readonly uint _topGeneration;

    private MemoryStackCheck(uint topGeneration)
    {
        _isThreadKnown = true;
        _topGeneration = topGeneration;
    }

    public static MemoryStackCheck Begin()
    {
        return MemoryThreadFunctions.TryGetTopArray(out var topArray) ? new MemoryStackCheck(GetGeneration(topArray)) : default;
    }

    public void End(ReadOnlySpan<byte> system)
    {
        if (!_isThreadKnown || !MemoryThreadFunctions.TryGetTopArray(out var topArray))
        {
            return;
        }

        var topGeneration = GetGeneration(topArray);
        if (topGeneration > _topGeneration)
        {
            Checks.Fail("The system '{0}' left something on Memory.LocalStack, from {1}: destroy what's made there before the Run that made it ends."u8, system, MemoryStackFunctions.GetCallSite(topArray));
        }
        else if (topGeneration < _topGeneration)
        {
            Checks.Fail("The system '{0}' destroyed something on Memory.LocalStack that it didn't make."u8, system);
        }
    }

    private static uint GetGeneration(MemoryStackArray* array)
    {
        unsafe
        {
            return array == null ? 0 : array->Generation;
        }
    }
}
