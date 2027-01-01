// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityKindTests : IDisposable
{
    private readonly World _world;

    public EntityKindTests()
    {
        LogMessages.Capture();
        _world = World.Create("Kinds"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAKind_WhenAnEntityOfItIsMade_ThenItHasEachOfTheKindsComponentsAtZero()
    {
        var kind = default(EntityKind)
            .With<TestPosition>()
            .With<TestSpeed>();

        var entity = _world.CreateEntity(kind);

        Assert.True(entity.Has<TestPosition>());
        Assert.True(entity.Has<TestSpeed>());
        Assert.False(entity.Has<TestWind>());
        Assert.Equal(default, entity.Get<TestPosition>());
        Assert.Equal(0, entity.Get<TestSpeed>().Value);
        Assert.Equal(1, _world.Count);
    }

    [Fact]
    public void GivenAnEntityOfAKind_WhenAnotherIsGivenTheSameComponentsOneByOne_ThenTheyShareATable()
    {
        var kind = default(EntityKind)
            .With<TestSpeed>()
            .With<TestPosition>();

        var ofKind = _world.CreateEntity(kind).Set(new TestSpeed { Value = 1 });

        var oneByOne = _world.CreateEntity().Set(new TestPosition { X = 2 }).Set(new TestSpeed { Value = 2 });

        var tables = 0;
        foreach (var table in _world.Query<TestSpeed>())
        {
            tables++;
            Assert.Equal(2, table.Count);
        }

        Assert.Equal(1, tables);
        Assert.Equal(1, ofKind.Get<TestSpeed>().Value);
        Assert.Equal(2, oneByOne.Get<TestPosition>().X);
    }

    [Fact]
    public void GivenADestroyedEntityOfAKind_WhenAnotherTakesItsRow_ThenItTakesNoValueFromIt()
    {
        var kind = default(EntityKind)
            .With<TestPosition>()
            .With<TestSpeed>();
        var old = _world.CreateEntity(kind).Set(new TestPosition { X = 5 }).Set(new TestSpeed { Value = 6 });
        old.Destroy();

        var added = _world.CreateEntity(kind);

        Assert.Equal(0, added.Get<TestPosition>().X);
        Assert.Equal(0, added.Get<TestSpeed>().Value);
    }

    [Fact]
    public void WhenAnEntityOfTheEmptyKindIsMade_ThenItHasNoComponents()
    {
        var entity = _world.CreateEntity(default(EntityKind));

        Assert.True(entity.IsAlive);
        Assert.False(entity.Has<TestPosition>());
    }

    [Fact]
    public void WhenAnEntityOfAKindWithATagIsMade_ThenItIsAProblemAndItHasNoTag()
    {
        _ = _world.CreateEntity().Add<TestMarker>();

        var kind = default(EntityKind).With<TestMarker>();
        var entity = _world.CreateEntity(kind);

        Assert.False(entity.Has<TestMarker>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("add it instead", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenASystemThatMakesEntitiesOfAKind_WhenItRuns_ThenTheyGetTheirComponentsAfterIt()
    {
        _world.Set(default(TestRecord));
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 });
        _world.AddSystem(default(KindMakingSystem));

        _world.Progress();

        var speeds = new List<int>();
        var positionTables = 0;
        foreach (var table in _world.Query<TestSpeed>())
        {
            foreach (var speed in table.GetSpan<TestSpeed>())
            {
                speeds.Add(speed.Value);
            }
        }

        foreach (var table in _world.Query<TestPosition>())
        {
            positionTables++;
            Assert.Equal(2, table.Count);
            Assert.All(table.GetSpan<TestPosition>().ToArray(), static position => Assert.Equal(default, position));
        }

        Assert.Equal(2, _world.Get<TestRecord>().CountDuringRun);
        speeds.Sort();
        Assert.Equal([1, 2, 11, 12], speeds);
        Assert.Equal(1, positionTables);
        Assert.Equal(4, _world.Count);
    }

    [Fact]
    public void GivenAKindThatWasUsed_WhenEntitiesOfItAreMade_ThenNoGarbageIsMade()
    {
        var kind = default(EntityKind)
            .With<TestPosition>()
            .With<TestSpeed>();
        _ = _world.CreateEntity(kind);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            _ = _world.CreateEntity(kind).Set(new TestSpeed { Value = i });
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
