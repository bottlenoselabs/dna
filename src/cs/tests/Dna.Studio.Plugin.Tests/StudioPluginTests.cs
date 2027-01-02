// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Plugin.Tests;

[Collection(nameof(World))]
[CollectionDefinition(nameof(World), DisableParallelization = true)]
public sealed class StudioPluginTests : IDisposable
{
    private readonly World _world;

    public StudioPluginTests()
    {
        TestMemory.InitializeShared();
        _world = World.Create("Test"u8);
    }

    public void Dispose()
    {
        App.SharedState.IsRecordingOrReplaying = false;
        Multiplayer.IsClient = false;
        _world.Destroy();
    }

    [Fact]
    public void WhenAnEntityIsAskedToBeDestroyed_ThenOnlyThatOneIsGone()
    {
        var entity = _world.CreateEntity().Set(default(TestPlace));
        var other = _world.CreateEntity().Set(default(TestPlace));

        Assert.True(AskToDestroy(entity));

        Assert.False(entity.IsAlive);
        Assert.True(other.IsAlive);
    }

    [Fact]
    public void GivenAGameThatRecordsOrReplays_WhenAnEntityIsAskedToBeDestroyed_ThenItStays()
    {
        var entity = _world.CreateEntity().Set(default(TestPlace));
        App.SharedState.IsRecordingOrReplaying = true;

        Assert.True(AskToDestroy(entity));

        Assert.True(entity.IsAlive);
    }

    [Fact]
    public void GivenAMultiplayerClient_WhenAnEntityIsAskedToBeDestroyed_ThenItStays()
    {
        var entity = _world.CreateEntity().Set(default(TestPlace));
        Multiplayer.IsClient = true;

        Assert.True(AskToDestroy(entity));

        Assert.True(entity.IsAlive);
    }

    [Fact]
    public void GivenEntitiesThatTheGameKeeps_WhenOneIsAskedToBeDestroyed_ThenItStays()
    {
        _world.KeepEntities<TestPlace>();
        var entity = _world.CreateEntity().Set(default(TestPlace));

        Assert.True(AskToDestroy(entity));

        Assert.True(entity.IsAlive);
    }

    [Fact]
    public void WhenAnEntityIsAskedToBeSelected_ThenTheGameHasItSelected()
    {
        _ = _world.CreateEntity().Set(default(TestPlace));
        var entity = _world.CreateEntity().Set(default(TestPlace));

        Assert.True(AskToSelect(entity));

        Assert.Equal(entity, StudioSelection.Entity);
    }

    [Fact]
    public void GivenASelectedEntity_WhenNoneIsAskedToBeSelected_ThenNoneIs()
    {
        Assert.True(AskToSelect(_world.CreateEntity().Set(default(TestPlace))));

        Assert.True(StudioPlugin.Command("select"u8, default, out _));

        Assert.True(StudioSelection.Entity.IsNone);
    }

    [Fact]
    public void GivenASelectedEntity_WhenOneThatIsGoneIsAskedToBeSelected_ThenNoneIs()
    {
        var gone = _world.CreateEntity().Set(default(TestPlace));
        Assert.True(AskToSelect(_world.CreateEntity().Set(default(TestPlace))));
        gone.Destroy();

        Assert.True(AskToSelect(gone));

        Assert.True(StudioSelection.Entity.IsNone);
    }

    [Fact]
    public void GivenASelectedEntity_WhenOneInAWorldThatIsGoneIsAskedToBeSelected_ThenNoneIs()
    {
        Assert.True(AskToSelect(_world.CreateEntity().Set(default(TestPlace))));

        Assert.True(StudioPlugin.Command("select\t15\t1\t0"u8, default, out _));

        Assert.True(StudioSelection.Entity.IsNone);
    }

    [Fact]
    public void WhenARequestIsNotForThePlugin_ThenItIsNotHandled()
    {
        Assert.False(StudioPlugin.Command("unknown"u8, default, out _));
    }

    private static bool AskToDestroy(Entity entity)
    {
        var request = Encoding.UTF8.GetBytes($"destroy\t0\t{entity.Slot}\t{entity.Generation}");
        return StudioPlugin.Command(request, default, out _);
    }

    private static bool AskToSelect(Entity entity)
    {
        var request = Encoding.UTF8.GetBytes($"select\t0\t{entity.Slot}\t{entity.Generation}");
        return StudioPlugin.Command(request, default, out _);
    }
}
