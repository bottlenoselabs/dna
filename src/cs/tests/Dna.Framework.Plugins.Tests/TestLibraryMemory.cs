// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct TestLibraryMemory
{
    private readonly nint _registry;
    private readonly int _gamesSystemCount;

    private TestLibraryMemory(nint registry, int gamesSystemCount)
    {
        _registry = registry;
        _gamesSystemCount = gamesSystemCount;
    }

    public static TestLibraryMemory Use()
    {
        var gamesSystemCount = CountSystems();
        nint registry;
        unsafe
        {
            registry = (nint)NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
        }

        Memory.AttachSharedRegistry(registry);
        EntityComponents.Forget();
        EntityRegistry.Forget();
        return new TestLibraryMemory(registry, gamesSystemCount);
    }

    public void Free()
    {
        EntityRegistry.Forget();
        unsafe
        {
            NativeMemory.Free((void*)_registry);
        }

        Assert.Equal(_gamesSystemCount, CountSystems());
    }

    private static int CountSystems()
    {
        unsafe
        {
            return EntityRegistry.Current->SystemCount;
        }
    }
}
