// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
public sealed unsafe class MemorySharedRegistryTests
{
    [Fact]
    public void TheUiKeepsItsStateInTheSharedRegistry()
    {
        _ = Ui.IsInitialized;

        Assert.Equal(sizeof(UiState), FindStateSizeBytes("Ui"u8));
    }

    [Fact]
    public void TheWorldsAndTheComponentsKeepTheirStateInTheSharedRegistry()
    {
        _ = WorldList.Count;
        _ = EntityComponents.Count;

        Assert.Equal(sizeof(WorldListState), FindStateSizeBytes("WorldList"u8));
        Assert.Equal(sizeof(EntityComponentsState), FindStateSizeBytes("EntityComponents"u8));
    }

    [Fact]
    public void TheProfilerKeepsItsStateInTheSharedRegistry()
    {
        _ = Profiler.IsRecording;

        Assert.Equal(sizeof(ProfilerState), FindStateSizeBytes("Profiler"u8));
    }

    private static int FindStateSizeBytes(ReadOnlySpan<byte> name)
    {
        var registry = (MemorySharedRegistry*)Memory.SharedRegistryAddress;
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
