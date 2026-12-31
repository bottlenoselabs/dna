// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
public sealed unsafe class MemorySharedRegistryTests
{
    [Fact]
    public void WhenTheUiIsUsed_ThenItsStateIsInTheSharedRegistry()
    {
        _ = Ui.IsInitialized;

        Assert.Equal(sizeof(UiState), FindStateSizeBytes("Ui"u8));
    }

    [Fact]
    public void WhenTheWorldsAreUsed_ThenTheirStateIsInTheSharedRegistry()
    {
        _ = WorldList.Count;

        Assert.Equal(sizeof(WorldListState), FindStateSizeBytes("WorldList"u8));
    }

    [Fact]
    public void WhenTheComponentsAreUsed_ThenTheirStateIsInTheSharedRegistry()
    {
        _ = EntityComponents.Count;

        Assert.Equal(sizeof(EntityComponentsState), FindStateSizeBytes("EntityComponents"u8));
    }

    [Fact]
    public void WhenTheProfilerIsUsed_ThenItsStateIsInTheSharedRegistry()
    {
        _ = Profiler.IsRecording;

        Assert.Equal(sizeof(ProfilerState), FindStateSizeBytes("Profiler"u8));
    }

    [Fact]
    public void WhenMultiplayerIsUsed_ThenItsStateIsInTheSharedRegistry()
    {
        _ = Multiplayer.IsClient;

        Assert.Equal(sizeof(MultiplayerSharedState), FindStateSizeBytes("Multiplayer"u8));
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
