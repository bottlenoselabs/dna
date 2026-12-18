// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(MemoryTests))]
public sealed unsafe class MemoryPluginRegistryTests
{
    [Fact]
    public void MemoryKeepsItsStateInThePluginRegistry()
    {
        var registry = (MemoryPluginRegistry*)Memory.PluginRegistryAddress;

        Assert.True(Memory.IsInitialized);
        Assert.True(registry->Records.State != null);
        Assert.True(registry->Generation > 0);
    }

    [Fact]
    public void MemoryIsWhatTheAttachedPluginRegistryHas()
    {
        var game = Memory.PluginRegistryAddress;
        var other = (nint)NativeMemory.AllocZeroed((nuint)sizeof(MemoryPluginRegistry));

        Memory.AttachPluginRegistry(other);
        var isInitializedInOther = Memory.IsInitialized;
        Memory.AttachPluginRegistry(game);
        NativeMemory.Free((void*)other);

        Assert.False(isInitializedInOther);
        Assert.True(Memory.IsInitialized);
        Assert.Equal(game, Memory.PluginRegistryAddress);
    }
}
