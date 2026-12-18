// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryThreadFunctions
{
    [ThreadStatic]
    private static int _generation;

    [ThreadStatic]
    private static nint _thread;

    public static ref MemoryThreadState Find()
    {
        if (!Memory.IsInitialized)
        {
            return ref Unsafe.NullRef<MemoryThreadState>();
        }

        var generation = MemoryRegistryFunctions.MemoryGeneration;
        if (_generation == generation && _thread != 0)
        {
            unsafe
            {
                return ref Unsafe.AsRef<MemoryThreadState>((void*)_thread);
            }
        }

        ref var thread = ref Memory.GetThread();
        if (Unsafe.IsNullRef(ref thread))
        {
            return ref thread;
        }

        _generation = generation;
        unsafe
        {
            _thread = (nint)Unsafe.AsPointer(ref thread);
        }
        return ref thread;
    }
}
