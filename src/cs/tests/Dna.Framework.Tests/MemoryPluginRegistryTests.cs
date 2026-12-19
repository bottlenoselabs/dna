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

    [Fact]
    public void AStateIsFoundAgainByItsName()
    {
        var first = Memory.GetPluginState<long>("MemoryPluginRegistryTests"u8, out _);
        *first = 42;
        var second = Memory.GetPluginState<long>("MemoryPluginRegistryTests"u8, out var isNew);

        Assert.False(isNew);
        Assert.True(first == second);
        Assert.Equal(42, *second);
    }

    [Fact]
    public void AnotherPluginRegistryHasItsOwnStates()
    {
        var game = Memory.PluginRegistryAddress;
        var inGame = Memory.GetPluginState<long>("MemoryPluginRegistryTests"u8, out _);
        var other = (MemoryPluginRegistry*)NativeMemory.AllocZeroed((nuint)sizeof(MemoryPluginRegistry));

        Memory.AttachPluginRegistry((nint)other);
        var inOther = Memory.GetPluginState<long>("MemoryPluginRegistryTests"u8, out var isNew);
        Memory.AttachPluginRegistry(game);
        NativeMemory.Free(other);

        Assert.True(isNew);
        Assert.True(inGame != inOther);
    }

    [Fact]
    public void EachStateHasItsOwnMemoryInsideItsPluginRegistry()
    {
        var game = Memory.PluginRegistryAddress;
        var other = (MemoryPluginRegistry*)NativeMemory.AllocZeroed((nuint)sizeof(MemoryPluginRegistry));
        var end = (byte*)other + sizeof(MemoryPluginRegistry);

        Memory.AttachPluginRegistry((nint)other);
        var first = Memory.GetPluginState<long>("First"u8, out _);
        var second = Memory.GetPluginState<long>("Second"u8, out _);
        *first = 1;
        *second = 2;
        var firstValue = *first;
        Memory.AttachPluginRegistry(game);
        NativeMemory.Free(other);

        Assert.Equal(1, firstValue);
        Assert.True(first > (long*)other && first + 1 <= second && (byte*)(second + 1) <= end);
    }

    [Fact]
    public void TheUiKeepsItsStateInThePluginRegistry()
    {
        _ = Ui.IsInitialized;

        Assert.Equal(sizeof(UiState), FindStateSizeBytes("Ui"u8));
    }

    [Fact]
    public void TheWorldsAndTheComponentsKeepTheirStateInThePluginRegistry()
    {
        _ = WorldList.Count;
        _ = EntityComponents.Count;

        Assert.Equal(sizeof(WorldListState), FindStateSizeBytes("WorldList"u8));
        Assert.Equal(sizeof(EntityComponentsState), FindStateSizeBytes("EntityComponents"u8));
    }

    [Fact]
    public void TheProfilerKeepsItsStateInThePluginRegistry()
    {
        _ = Profiler.IsRecording;

        Assert.Equal(sizeof(ProfilerState), FindStateSizeBytes("Profiler"u8));
    }

    private static int FindStateSizeBytes(ReadOnlySpan<byte> name)
    {
        var registry = (MemoryPluginRegistry*)Memory.PluginRegistryAddress;
        for (var i = 0; i < registry->StateCount; i++)
        {
            if (registry->States[i].Name.AsUtf8().SequenceEqual(name))
            {
                return registry->States[i].SizeBytes;
            }
        }

        return 0;
    }
}
