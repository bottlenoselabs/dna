// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class WorldTests : IDisposable
{
    private const int WorkerCount = 3;

    private readonly World _world;

    public WorldTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(WorkerCount).IsError);
        _world = World.Create("Test"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAnEntityInATable_WhenTheTableIsAskedForComponents_ThenItHasThoseOfTheEntity()
    {
        _ = _world.CreateEntity().Set(default(TestPosition)).Add<TestSleeping>();

        var tableCount = 0;
        foreach (var table in _world.Query<TestPosition>())
        {
            tableCount++;
            Assert.True(table.Has<TestPosition>());
            Assert.True(table.Has<TestSleeping>());
            Assert.False(table.Has<TestSpeed>());
        }

        Assert.Equal(1, tableCount);
    }

    [Fact]
    public void GivenEntitiesThatTheGameKeeps_WhenOneIsDestroyed_ThenTheCheckFailsAndItStays()
    {
        _world.KeepEntities<TestPosition>();
        var kept = _world.CreateEntity().Set(default(TestPosition)).Add<TestSleeping>();

        kept.Destroy();

        Assert.True(kept.IsAlive);
        Assert.Contains("the game needs", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenEntitiesThatTheGameKeeps_WhenAnotherIsDestroyed_ThenItIsGone()
    {
        _world.KeepEntities<TestPosition>();
        var other = _world.CreateEntity().Set(default(TestSpeed));
        _ = _world.TryGetRow(other, out var table, out _);
        var isKept = table.IsKept;

        other.Destroy();

        Assert.False(isKept);
        Assert.False(other.IsAlive);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAnEntityIsGivenAComponent_ThenItHasOnlyThatOne()
    {
        var position = new TestPosition
        {
            X = 1,
            Y = 2
        };

        var entity = _world.CreateEntity().Set(position);

        Assert.True(entity.IsAlive);
        Assert.True(entity.Has<TestPosition>());
        Assert.False(entity.Has<TestSpeed>());
        Assert.Equal(2, entity.Get<TestPosition>().Y);
        Assert.Equal(1, _world.Count);
    }

    [Fact]
    public void GivenAnEntity_WhenItIsDestroyedAndReplaced_ThenItIsGoneAndTheNewOneIsNot()
    {
        var old = _world.CreateEntity().Set(new TestSpeed { Value = 1 });

        old.Destroy();
        var added = _world.CreateEntity().Set(new TestSpeed { Value = 2 });
        old.Destroy();

        Assert.False(old.IsAlive);
        Assert.False(old.Has<TestSpeed>());
        Assert.True(added.IsAlive);
        Assert.NotEqual(old, added);
        Assert.Equal(2, added.Get<TestSpeed>().Value);
        Assert.Equal(1, _world.Count);
    }

    [Fact]
    public void WhenEntitiesAreMade_ThenTheyHaveSlotsOfTheirOwnFromOne()
    {
        var first = _world.CreateEntity();
        var second = _world.CreateEntity();

        Assert.Equal(0, default(Entity).Slot);
        Assert.Equal(1, first.Slot);
        Assert.Equal(2, second.Slot);
    }

    [Fact]
    public void GivenADestroyedEntity_WhenANewOneIsMade_ThenItGetsTheOldSlot()
    {
        var old = _world.CreateEntity();
        var kept = _world.CreateEntity();
        old.Destroy();

        var added = _world.CreateEntity();

        Assert.Equal(old.Slot, added.Slot);
        Assert.NotEqual(kept.Slot, added.Slot);
        Assert.NotEqual(old, added);
    }

    [Fact]
    public void GivenEntities_WhenOneIsDestroyed_ThenTheOthersKeepTheirComponents()
    {
        var entities = new Entity[5];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = _world.CreateEntity().Set(new TestSpeed { Value = i });
        }

        entities[1].Destroy();

        for (var i = 0; i < entities.Length; i++)
        {
            if (i != 1)
            {
                Assert.Equal(i, entities[i].Get<TestSpeed>().Value);
            }
        }
    }

    [Fact]
    public void GivenEntitiesWithAComponent_WhenOneIsGivenAnother_ThenItHasBothAndTheOtherKeepsIts()
    {
        var entity = _world.CreateEntity().Set(new TestPosition { X = 3 });
        var other = _world.CreateEntity().Set(new TestPosition { X = 4 });

        _ = entity.Set(new TestSpeed { Value = 5 }).Set(new TestSpeed { Value = 6 });

        Assert.Equal(3, entity.Get<TestPosition>().X);
        Assert.Equal(6, entity.Get<TestSpeed>().Value);
        Assert.Equal(4, other.Get<TestPosition>().X);
    }

    [Fact]
    public void GivenAnEntityWithTwoComponents_WhenOneIsRemoved_ThenTheOtherIsKept()
    {
        var entity = _world.CreateEntity().Set(new TestPosition { X = 3 });
        var other = _world.CreateEntity().Set(new TestPosition { X = 4 });
        _ = entity.Set(new TestSpeed { Value = 5 }).Set(new TestSpeed { Value = 6 });

        _ = entity.Remove<TestPosition>().Remove<TestPosition>();

        Assert.False(entity.Has<TestPosition>());
        Assert.Equal(6, entity.Get<TestSpeed>().Value);
        Assert.Equal(4, other.Get<TestPosition>().X);
    }

    [Fact]
    public void GivenEntitiesWithDifferentComponents_WhenAQueryIsRead_ThenItFindsEachWithItsComponents()
    {
        _ = _world.CreateEntity().Set(default(TestPosition));
        _ = _world.CreateEntity().Set(default(TestSpeed));
        _ = _world.CreateEntity().Set(new TestPosition { X = 1 }).Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Set(new TestPosition { X = 2 });
        var query = _world.Query<TestPosition, TestSpeed>();

        var found = new List<int>();
        foreach (var table in query)
        {
            Assert.Equal(table.Count, table.GetEntities().Length);
            foreach (var position in table.GetSpan<TestPosition>())
            {
                found.Add(position.X);
            }
        }

        Assert.Equal([1, 2], found);
        Assert.Equal(2, query.Count);
        Assert.Equal(3, _world.Query<TestSpeed>().Count);
        Assert.Equal(4, _world.Query().Count);
    }

    [Fact]
    public void GivenAQueryWithoutAComponent_WhenItIsRead_ThenItLeavesOutEntitiesWithIt()
    {
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Set(default(TestPosition));
        var query = _world.Query<TestSpeed>().Without<TestPosition>();

        Assert.Equal([1], GetSpeeds(query));
        Assert.Equal(1, query.Count);
    }

    [Fact]
    public void GivenAQuery_WhenTheSameOneIsMadeAgain_ThenItIsTheFirstOne()
    {
        var query = _world.Query<TestSpeed>().Without<TestPosition>();
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });

        var again = _world.Query<TestSpeed>().Without<TestPosition>();
        var wider = query.With<TestSleeping>();

        Assert.Equal(query.Index, again.Index);
        Assert.NotEqual(query.Index, wider.Index);
        Assert.Equal(1, query.Count);
        Assert.Equal(0, wider.Count);
        Assert.True(entity.IsAlive);
    }

    [Fact]
    public void GivenAnEntityWithAComponent_WhenATagIsAdded_ThenItHasBoth()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 7 });

        _ = entity.Add<TestSleeping>().Add<TestSleeping>();

        Assert.True(entity.Has<TestSleeping>());
        Assert.Equal(7, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenAnEntityWithATag_WhenTheTagIsRemoved_ThenItKeepsItsComponents()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 7 });
        _ = entity.Add<TestSleeping>().Add<TestSleeping>();

        _ = entity.Remove<TestSleeping>();

        Assert.False(entity.Has<TestSleeping>());
        Assert.Equal(7, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenEntitiesWithATag_WhenTheirTablesAreRead_ThenTheTagHasNoColumn()
    {
        _ = _world.CreateEntity().Set(default(TestSpeed)).Add<TestSleeping>();
        _ = _world.CreateEntity().Add<TestSleeping>();

        var columnCounts = new List<int>();
        foreach (var table in _world.Query<TestSleeping>())
        {
            columnCounts.Add(table.ColumnCount);
        }

        columnCounts.Sort();
        Assert.Equal([0, 1], columnCounts);
    }

    [Fact]
    public void GivenAnEntityWithATag_WhenTheTagIsGivenAValue_ThenItIsAProblem()
    {
        var entity = _world.CreateEntity().Add<TestMarker>();

        SetAsComponent<TestMarker>(entity);

        Assert.True(entity.Has<TestMarker>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("add it instead", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenEntitiesWithAndWithoutATag_WhenAQueryLeavesOutTheTag_ThenItFindsTheOthers()
    {
        var awake = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Add<TestSleeping>();

        Assert.Equal([1], GetSpeeds(_world.Query<TestSpeed>().Without<TestSleeping>()));
        Assert.True(awake.IsAlive);
    }

    [Fact]
    public void GivenEntitiesWithAndWithoutATag_WhenAQueryAsksForTheTag_ThenItFindsOnlyThoseWithIt()
    {
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Add<TestSleeping>();

        Assert.Equal([2], GetSpeeds(_world.Query<TestSpeed, TestSleeping>()));
        Assert.Equal(1, _world.Query<TestSleeping>().Count);
    }

    [Fact]
    public void GivenAQueryOfEntities_WhenAJobIsScheduledOnIt_ThenItRunsOnEachEntity()
    {
        const int count = 10_000;
        var entities = new Entity[count];
        for (var i = 0; i < count; i++)
        {
            entities[i] = i % 3 == 0
                ? _world.CreateEntity().Set(new TestPosition { X = i }).Set(new TestSpeed { Value = 2 })
                : _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Set(new TestPosition { X = i });
            if (i % 5 == 0)
            {
                _ = entities[i].Set(new TestSpeed { Value = 3 });
            }
        }

        _world.Schedule(default(MovingJob), _world.Query<TestPosition, TestSpeed>(), 64).Wait();

        for (var i = 0; i < count; i++)
        {
            Assert.Equal(i + (i % 5 == 0 ? 3 : 2), entities[i].Get<TestPosition>().X);
        }
    }

    [Fact]
    public void GivenAQueryWithNoEntities_WhenAJobIsScheduledOnIt_ThenItIsDone()
    {
        var job = _world.Schedule(default(MovingJob), _world.Query<TestPosition, TestSpeed>(), 64);

        Assert.True(job.IsDone);
    }

    [Fact]
    public void GivenAJobThatRunsOnEntities_WhenEntitiesAreMadeOrChanged_ThenItIsAProblemAndNothingChanges()
    {
        var entity = _world.CreateEntity().Set(default(TestPosition)).Set(default(TestSpeed));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.Query<TestPosition>(), 1);

        var created = _world.CreateEntity();
        _ = entity.Set(default(TestWind));
        blockingJob.Release();
        job.Wait();

        Assert.True(created.IsNone);
        Assert.False(entity.Has<TestWind>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("while a job ran on their world", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAJobThatRunsOnEntities_WhenANewQueryIsMade_ThenItIsAProblemAndThereIsNone()
    {
        _ = _world.CreateEntity().Set(default(TestPosition));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.Query<TestPosition>(), 1);

        var speeds = _world.Query<TestSpeed>();
        blockingJob.Release();
        job.Wait();

        Assert.True(speeds.IsNone);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("A query was made while a job ran", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAJobThatRunsOnEntities_WhenItsQueryIsMadeAgain_ThenItFindsThem()
    {
        _ = _world.CreateEntity().Set(default(TestPosition));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.Query<TestPosition>(), 1);

        var positions = _world.Query<TestPosition>();
        blockingJob.Release();
        job.Wait();

        Assert.Equal(1, positions.Count);
    }

    [Fact]
    public void GivenTwoWorlds_WhenEntitiesAreMadeInEach_ThenEachKeepsItsOwn()
    {
        var other = World.Create("Other"u8);
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        var otherEntity = other.CreateEntity().Set(new TestSpeed { Value = 2 });
        _ = other.CreateEntity().Set(new TestSpeed { Value = 3 });

        Assert.True(_world.Name == "Test"u8);
        Assert.True(other.Name == "Other"u8);
        Assert.Equal(1, _world.Count);
        Assert.Equal(2, other.Count);
        Assert.Equal(1, _world.Query<TestSpeed>().Count);
        Assert.Equal(2, other.Query<TestSpeed>().Count);
        Assert.Equal(2, otherEntity.Get<TestSpeed>().Value);
        Assert.NotEqual(entity, otherEntity);
        other.Destroy();
    }

    [Fact]
    public void GivenTwoWorldsWithEntities_WhenOneIsDestroyed_ThenTheOtherKeepsItsEntities()
    {
        var other = World.Create("Other"u8);
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = other.CreateEntity().Set(new TestSpeed { Value = 2 });

        other.Destroy();

        Assert.False(other.IsAlive);
        Assert.Equal(1, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenEntitiesOfTwoWorldsInTheSameSlot_WhenTheyAreCompared_ThenTheyAreNotEqual()
    {
        var other = World.Create("Other"u8);
        var entity = _world.CreateEntity();
        var otherEntity = other.CreateEntity();

        Assert.Equal(entity.Slot, otherEntity.Slot);
        Assert.Equal(entity.Generation, otherEntity.Generation);
        Assert.NotEqual(entity, otherEntity);
        other.Destroy();
    }

    [Fact]
    public void GivenAnEntityInATable_WhenItsRowIsRead_ThenItIsWhereTheTableHasIt()
    {
        _ = _world.CreateEntity().Set(new TestPosition { X = 1 });
        var entity = _world.CreateEntity().Set(new TestPosition { X = 2 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 3 });

        Assert.True(_world.TryGetRow(entity, out var table, out var row));

        Assert.Equal(entity, table.GetEntities()[row]);
        Assert.Equal(2, table.GetSpan<TestPosition>()[row].X);
    }

    [Fact]
    public void GivenADestroyedEntityNoneAndAnotherWorldsEntity_WhenTheirRowsAreRead_ThenTheyHaveNone()
    {
        var other = World.Create("Other"u8);
        var destroyed = _world.CreateEntity();
        destroyed.Destroy();
        var otherEntity = other.CreateEntity();

        Assert.False(_world.TryGetRow(destroyed, out _, out _));
        Assert.False(_world.TryGetRow(default, out _, out _));
        Assert.False(_world.TryGetRow(otherEntity, out _, out _));
        other.Destroy();
    }

    [Fact]
    public void GivenTwoWorldsEntitiesAsKeys_WhenTheirMapsAreRead_ThenTheyAreInTheSameOrder()
    {
        var other = World.Create("Other"u8);
        var map = HashMapBounded.Create<Entity, int>(Memory.Allocator, 100);
        var otherMap = HashMapBounded.Create<Entity, int>(Memory.Allocator, 100);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(map.Add(_world.CreateEntity(), i));
            Assert.True(otherMap.Add(other.CreateEntity(), i));
        }

        var order = new List<int>();
        foreach (var entry in map)
        {
            order.Add(entry.Value);
        }

        var otherOrder = new List<int>();
        foreach (var entry in otherMap)
        {
            otherOrder.Add(entry.Value);
        }

        Assert.Equal(order, otherOrder);
        map.Destroy();
        otherMap.Destroy();
        other.Destroy();
    }

    [Fact]
    public void GivenEntitiesOfTwoWorlds_WhenTheyAreKeysOfOneMap_ThenTheyAreDifferentKeys()
    {
        var other = World.Create("Other"u8);
        var map = HashMapBounded.Create<Entity, int>(Memory.Allocator, 2);
        var entity = _world.CreateEntity();
        var otherEntity = other.CreateEntity();

        Assert.True(map.Add(entity, 1));
        Assert.True(map.Add(otherEntity, 2));

        Assert.Equal(2, map.Count);
        Assert.True(map.TryGetValue(entity, out var value));
        Assert.True(map.TryGetValue(otherEntity, out var otherValue));
        Assert.Equal(1, value);
        Assert.Equal(2, otherValue);
        map.Destroy();
        other.Destroy();
    }

    [Fact]
    public void GivenAWorldWithEntities_WhenItIsDestroyed_ThenItsMemoryIsGivenBack()
    {
        var world = World.Create("Speeds"u8);
        for (var i = 0; i < 1000; i++)
        {
            _ = world.CreateEntity().Set(new TestSpeed { Value = i });
        }

        var allocated = Memory.EntitiesBudget.Allocated;

        world.Destroy();

        Assert.True(Memory.EntitiesBudget.Allocated < allocated);
        Assert.False(world.IsAlive);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenADestroyedWorld_WhenAQueryOfItIsRead_ThenItIsAProblemAndFindsNothing()
    {
        var world = World.Create("Destroyed"u8);
        world.Destroy();

        var tableCount = 0;
        foreach (var table in world.Query<TestSpeed>())
        {
            tableCount += table.Count;
        }

        Assert.Equal(0, tableCount);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("after it was destroyed", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAQuery_WhenTablesAreMadeAfterIt_ThenItKeepsThem()
    {
        var query = _world.Query<TestSpeed>();
        var before = query.Count;

        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 }).Set(new TestPosition { X = 2 }).Add<TestSleeping>();
        _ = _world.CreateEntity().Set(new TestPosition { X = 3 }).Set(new TestSpeed { Value = 4 });

        Assert.Equal(0, before);
        Assert.Equal(2, query.Count);
        var speeds = GetSpeeds(query);
        speeds.Sort();
        Assert.Equal([1, 4], speeds);
    }

    [Fact]
    public void GivenQueriesAndTablesMadeInTurns_WhenTheyAreRead_ThenEachHasItsOwnTablesInOrder()
    {
        var speeds = _world.Query<TestSpeed>();
        var none = _world.Query<TestSpeed>().With<TestWind>();
        var awake = _world.Query<TestSpeed>().Without<TestSleeping>();
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Add<TestSleeping>();
        var asleep = _world.Query<TestSpeed, TestSleeping>();
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 3 }).Set(default(TestPosition));
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 4 }).Set(default(TestPosition)).Add<TestSleeping>();

        Assert.Equal([1, 2, 3, 4], GetSpeeds(speeds));
        Assert.Empty(GetSpeeds(none));
        Assert.Equal([1, 3], GetSpeeds(awake));
        Assert.Equal([2, 4], GetSpeeds(asleep));
        Assert.Equal((4, 0, 2, 2), (speeds.Count, none.Count, awake.Count, asleep.Count));
    }

    [Fact]
    public void GivenAQuery_WhenOthersAreMadeWhileItIsRead_ThenItIsReadToItsEnd()
    {
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Add<TestSleeping>();
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 3 }).Set(default(TestPosition));
        var speeds = _world.Query<TestSpeed>();

        var found = new List<int>();
        foreach (var table in speeds)
        {
            found.Add(table.GetSpan<TestSpeed>()[0].Value);
            var everything = _world.Query().Without<TestWind>().Without<TestMarker>().Without<TestRecord>();
            Assert.Equal(3, everything.Count);
        }

        Assert.Equal([1, 2, 3], found);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAJobIsScheduledWithAQueryOfAnotherWorld_ThenItIsAProblem()
    {
        var other = World.Create("Other"u8);

        var job = _world.Schedule(default(MovingJob), other.Query<TestPosition>(), 64);

        Assert.True(job.IsDone);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("another world", StringComparison.Ordinal));
        other.Destroy();
    }

    [Fact]
    public void GivenAWorldWithoutASingleton_WhenItIsSetAndChanged_ThenTheWorldHasOne()
    {
        var hadWind = _world.Has<TestWind>();

        _world.Set(new TestWind { Value = 3 });
        _world.Get<TestWind>().Value += 4;

        Assert.False(hadWind);
        Assert.True(_world.Has<TestWind>());
        Assert.Equal(7, _world.Get<TestWind>().Value);
        Assert.Equal(0, _world.Count);
        Assert.Equal(0, _world.Query<TestWind>().Count);
    }

    [Fact]
    public void GivenASingleton_WhenItIsRemoved_ThenTheWorldDoesNotHaveItAndCannotRemoveItAgain()
    {
        _world.Set(new TestWind { Value = 3 });

        Assert.True(_world.Remove<TestWind>());

        Assert.False(_world.Remove<TestWind>());
        Assert.False(_world.Has<TestWind>());
    }

    [Fact]
    public void GivenASingletonAndAnEntityWithItsComponent_WhenTheEntityChanges_ThenTheSingletonDoesNot()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _world.Set(new TestSpeed { Value = 2 });

        entity.Get<TestSpeed>().Value = 3;

        Assert.Equal(2, _world.Get<TestSpeed>().Value);
        Assert.Equal(1, _world.Query<TestSpeed>().Count);
    }

    [Fact]
    public void GivenASingleton_WhenAJobReadsIt_ThenTheJobHasItsValue()
    {
        _world.Set(new TestWind { Value = 5 });
        var entities = new Entity[300];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = _world.CreateEntity().Set(new TestPosition { X = i });
        }

        _world.Schedule(default(WindJob), _world.Query<TestPosition>(), 64).Wait();

        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(i + 5, entities[i].Get<TestPosition>().X);
        }
    }

    [Fact]
    public void GivenAJobThatRunsOnAWorld_WhenASingletonIsSetAndRemoved_ThenItDoesNotChange()
    {
        _world.Set(new TestWind { Value = 1 });
        _ = _world.CreateEntity().Set(default(TestPosition));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.Query<TestPosition>(), 1);

        _world.Set(new TestWind { Value = 2 });
        var isRemoved = _world.Remove<TestWind>();
        blockingJob.Release();
        job.Wait();

        Assert.False(isRemoved);
        Assert.Equal(1, _world.Get<TestWind>().Value);
    }

    [Fact]
    public void WhenASingletonThatWasNotSetIsRead_ThenItIsAProblem()
    {
        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref _world.Get<TestWind>()));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("set it first", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAnEntity_WhenAComponentItDoesNotHaveIsRead_ThenItIsAProblem()
    {
        var entity = _world.CreateEntity().Set(default(TestSpeed));

        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref entity.Get<TestPosition>()));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("doesn't have", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAnEntityWithATagAndARelationship_WhenTheyAreReadAsComponents_ThenEachIsAProblem()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity().Add<TestSleeping>().Add<TestLikes>(target);

        Assert.True(entity.Has<TestSleeping>());
        Assert.True(entity.Has<TestLikes>());
        Assert.False(IsReadAsComponent<TestSleeping>(entity));
        Assert.False(IsReadAsComponent<TestLikes>(entity));
        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("doesn't have", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenADestroyedEntity_WhenItsComponentIsRead_ThenItIsAProblem()
    {
        var entity = _world.CreateEntity().Set(default(TestSpeed));
        var other = _world.CreateEntity().Set(default(TestSpeed));
        entity.Destroy();

        Assert.False(entity.Has<TestSpeed>());
        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref entity.Get<TestSpeed>()));
        Assert.False(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref other.Get<TestSpeed>()));
        Assert.Contains("the entity was destroyed", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADestroyedEntityWhoseSlotIsTaken_WhenItsComponentIsSet_ThenItIsAProblemAndNothingChanges()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        entity.Destroy();
        var other = _world.CreateEntity().Set(new TestSpeed { Value = 2 });

        _ = entity.Set(new TestSpeed { Value = 3 });

        Assert.Equal(entity.Slot, other.Slot);
        Assert.Equal(2, other.Get<TestSpeed>().Value);
        Assert.Contains("An entity that was destroyed", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTwoWorldsWithAComponent_WhenItsNumberIsRead_ThenItIsNotAnotherComponents()
    {
        var other = World.Create("Other"u8);
        _ = other.CreateEntity().Set(default(TestSpeed));
        _ = _world.CreateEntity().Set(default(TestSpeed));

        Assert.True(EntityComponentIndex<TestSpeed>.Value >= 0);
        Assert.NotEqual(EntityComponentIndex<TestSpeed>.Value, EntityComponentIndex<TestPosition>.Value);
        Assert.True(EntityComponents.Count <= World.MaximumComponentCount);
        other.Destroy();
    }

    [Fact]
    public void GivenALoopOverATable_WhenAnEntityIsMadeInIt_ThenItIsAProblem()
    {
        _ = _world.CreateEntity();

        foreach (var table in _world.Query())
        {
            _ = _world.CreateEntity();
        }

        AssertLoopFailed();
    }

    [Fact]
    public void GivenASystemThatLoopsOverEveryEntity_WhenItMakesOne_ThenItIsAProblem()
    {
        _ = _world.CreateEntity();

        _world.Run(default(EntityMakingSystem));

        AssertLoopFailed();
    }

    [Fact]
    public void GivenALoopOverATable_WhenAnEntityOfItIsDestroyed_ThenItIsAProblem()
    {
        var entity = _world.CreateEntity().Set(default(TestSpeed));

        foreach (var table in _world.Query<TestSpeed>())
        {
            entity.Destroy();
        }

        AssertLoopFailed();
    }

    [Fact]
    public void GivenALoopOverATable_WhenAnEntityOfItIsGivenAComponent_ThenItIsAProblem()
    {
        var entity = _world.CreateEntity().Set(default(TestSpeed));
        var speeds = _world.Query<TestSpeed>().Without<TestPosition>();

        foreach (var table in speeds)
        {
            _ = entity.Set(default(TestPosition));
        }

        AssertLoopFailed();
    }

    [Fact]
    public void GivenALoopOverATable_WhenOnlyAnotherTableChanges_ThenItIsNotAProblem()
    {
        var other = _world.CreateEntity().Set(default(TestPosition));
        _ = _world.CreateEntity().Set(default(TestSpeed));

        foreach (var table in _world.Query<TestSpeed>())
        {
            other.Destroy();
            _ = _world.CreateEntity().Set(default(TestPosition));
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALoopOverATable_WhenItEndsAtTheChange_ThenItIsNotAProblem()
    {
        _ = _world.CreateEntity().Set(default(TestSpeed));

        foreach (var table in _world.Query<TestSpeed>())
        {
            table.GetEntities()[0].Destroy();
            break;
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenSystemsInPhases_WhenTheWorldProgresses_ThenTheyRunInPhaseOrderThenAsTheyWereAdded()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(new RecordingSystem { Number = 3 }, SystemPhase.OnStore);
        _world.AddSystem(new RecordingSystem { Number = 1 });
        _world.AddSystem(new RecordingSystem { Number = 2 }, SystemPhase.OnUpdate);
        _world.AddSystem(new RecordingSystem { Number = 4 }, SystemPhase.PreUpdate);

        _world.Progress();

        Assert.Equal(4123, _world.Get<TestRecord>().Order);
    }

    [Fact]
    public void GivenASystem_WhenItRunsAgain_ThenItKeepsItsData()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(default(RecordingSystem));

        _world.Progress();
        _world.Progress();
        _world.Progress();

        Assert.Equal(3, _world.Get<TestRecord>().Runs);
    }

    [Fact]
    public void GivenASystemForEveryThirdProgress_WhenTheWorldProgresses_ThenItRunsOnceInThree()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(default(ThirdProgressSystem));
        var runs = new int[7];

        for (var progress = 0; progress < runs.Length; progress++)
        {
            _world.Progress();
            runs[progress] = _world.Get<TestRecord>().Runs;
        }

        Assert.Equal([0, 0, 1, 1, 1, 2, 2], runs);
    }

    [Fact]
    public void WhenASystemThatRunsInFewerThanOneProgressIsAdded_ThenItIsAProblem()
    {
        _world.AddSystem(default(UnrunnableSystem));

        Assert.Equal(0, _world.SystemCount);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("fewer than one progress", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAsManySystemsAsAWorldCanHave_WhenAnotherIsAdded_ThenItIsAProblemAndItNeverRuns()
    {
        _world.Set(default(TestRecord));
        while (_world.SystemCount < World.MaximumSystemCount - 1)
        {
            _world.AddSystem(default(RecordingSystem));
        }

        _world.AddSystem(new RecordingSystem { Number = 1 });
        Assert.Empty(LogMessages.Messages);

        _world.AddSystem(new RecordingSystem { Number = 2 });

        _world.Progress();
        Assert.Equal(World.MaximumSystemCount, _world.SystemCount);
        Assert.Equal(1, _world.Get<TestRecord>().Order);
        _world.Destroy();
        Assert.Contains("at most 64 systems", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAsManyQueriesAsAWorldCanHave_WhenAnotherIsMade_ThenItIsAProblemAndTheOthersStillWork()
    {
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        MakeAsManyQueriesAsAWorldCanHave();
        Assert.Empty(LogMessages.Messages);

        var another = _world.Query<TestRecord>();

        Assert.True(another.IsNone);
        Assert.Contains("at most 256 different queries", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Set(default(TestRecord));
        Assert.Equal([1, 2], GetSpeeds(_world.Query<TestSpeed>()));
        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenASystemThatChangesEntities_WhenItRuns_ThenTheChangesAreMadeAfterIt()
    {
        _world.Set(default(TestRecord));
        var dying = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        var sleepy = _world.CreateEntity().Set(new TestSpeed { Value = 2 });
        var moving = _world.CreateEntity().Set(new TestSpeed { Value = 3 });
        _world.AddSystem(default(ChangingSystem));

        _world.Progress();

        Assert.Equal(3, _world.Get<TestRecord>().CountDuringRun);
        Assert.False(dying.IsAlive);
        Assert.True(sleepy.Has<TestSleeping>());
        Assert.False(moving.Has<TestSpeed>());
        Assert.Equal(3, moving.Get<TestPosition>().X);
        var speeds = GetSpeeds(_world.Query<TestSpeed>());
        speeds.Sort();
        Assert.Equal([2, 9], speeds);
        Assert.Equal(3, _world.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASystemThatIsNotAdded_WhenTheWorldRunsIt_ThenItsChangesAreMadeAfterIt()
    {
        _world.Set(default(TestRecord));
        var dying = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        var sleepy = _world.CreateEntity().Set(new TestSpeed { Value = 2 });
        var moving = _world.CreateEntity().Set(new TestSpeed { Value = 3 });

        _world.Run(default(ChangingSystem));

        Assert.Equal(0, _world.SystemCount);
        Assert.Equal(3, _world.Get<TestRecord>().CountDuringRun);
        Assert.False(dying.IsAlive);
        Assert.True(sleepy.Has<TestSleeping>());
        Assert.False(moving.Has<TestSpeed>());
        Assert.Equal(3, moving.Get<TestPosition>().X);
    }

    [Fact]
    public void GivenASystemThatRanOnItsOwn_WhenAnEntityIsChanged_ThenItChangesAtOnce()
    {
        _world.Run(default(SpeedingSystem));

        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });

        Assert.True(entity.Has<TestSpeed>());
    }

    [Fact]
    public void GivenASystemThatSetsAComponentThatAnEntityHas_WhenItRuns_ThenItChangesAtOnce()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });

        _world.Run(new SettingSystem { Entity = entity });

        Assert.Equal(6, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenASystemThatRunsAnother_WhenItRuns_ThenTheChangesOfBothAreMadeAfterIt()
    {
        _world.Set(default(TestRecord));
        var sleepy = _world.CreateEntity().Set(new TestSpeed { Value = 2 });
        _world.AddSystem(new RunningSystem { Entity = sleepy });

        _world.Progress();

        Assert.True(_world.Get<TestRecord>().IsChangedLater);
        Assert.True(sleepy.Has<TestSleeping>());
        Assert.True(sleepy.Has<TestPosition>());
    }

    [Fact]
    public void GivenASystemThatProgressesItsWorld_WhenTheWorldRunsIt_ThenItIsAProblemAndItsChangesStillWait()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(default(RecordingSystem));
        var entity = _world.CreateEntity();

        _world.Run(new ProgressingSystem { Entity = entity });

        Assert.Contains("while they ran", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.True(_world.Get<TestRecord>().IsChangedLater);
        Assert.Equal(0, _world.Get<TestRecord>().Runs);
        Assert.True(entity.Has<TestPosition>());
    }

    [Fact]
    public void GivenSystemsThatRan_WhenTheyRunAgain_ThenNoGarbageIsMade()
    {
        JobWorkers.WaitUntilStarted(WorkerCount);
        _world.Set(default(TestRecord));
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 });
        _world.AddSystem(default(ChangingSystem));
        _world.AddSystem(default(RecordingSystem));
        _world.Progress();

        var before = GC.GetAllocatedBytesForCurrentThread();
        _world.Progress();
        _world.Progress();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void GivenASystemWhoseJobsChangeEntities_WhenItRuns_ThenTheyChangeAfterItInTheOrderOfTheirRows()
    {
        _world.Set(default(TestRecord));
        var target = _world.CreateEntity();
        var entities = new Entity[8];
        for (var index = 0; index < 8; index++)
        {
            entities[index] = _world.CreateEntity().Set(new TestSpeed { Value = index + 1 });
        }

        _world.AddSystem(new JobChangingSystem { Target = target });

        _world.Progress();

        Assert.Equal(9, _world.Get<TestRecord>().CountDuringRun);
        Assert.Equal(8, target.Get<TestPosition>().X);
        Assert.False(entities[0].IsAlive);
        Assert.True(entities[1].Has<TestSleeping>());
        Assert.False(entities[2].Has<TestSpeed>());
        Assert.Equal(8, _world.Count);
    }

    [Fact]
    public void GivenABatchThatWaits_WhenAnotherBatchRunsMeanwhile_ThenTheirChangesAreMadeInTheOrderOfTheRows()
    {
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(0).IsError);
        for (var index = 0; index < 3; index++)
        {
            _ = _world.CreateEntity().Set(new TestSpeed { Value = index });
        }

        _world.AddSystem(new WaitingBatchSystem { WaitingRow = 1 });

        _world.Progress();

        var speeds = new List<float>();
        var sleeping = _world.Query<TestSpeed>().With<TestSleeping>();
        foreach (var table in sleeping)
        {
            foreach (ref readonly var speed in table.GetSpan<TestSpeed>())
            {
                speeds.Add(speed.Value);
            }
        }

        Assert.Equal([0, 1, 2], speeds);
    }

    [Fact]
    public void GivenAJobThatNoSystemScheduled_WhenItChangesEntities_ThenItIsAProblem()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        var changingJob = new ChangingJob { Target = target };

        _world.Schedule(changingJob, _world.Query<TestSpeed>(), 1).Wait();

        Assert.True(entity.IsAlive);
        Assert.False(target.Has<TestPosition>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("no system scheduled", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenASystemThatSchedulesTwoJobs_WhenItRuns_ThenItIsAProblem()
    {
        var target = _world.CreateEntity();
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 4 });
        _world.AddSystem(new TwiceSchedulingSystem { Target = target });

        _world.Progress();

        Assert.Contains(LogMessages.Messages, static message => message.Contains("scheduled a second job on entities", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAWorldWithASingletonAndASystemWhoseJobsRan_WhenItIsDestroyed_ThenItGivesAllItsMemoryBack()
    {
        _world.Set(default(TestRecord));
        var target = _world.CreateEntity();
        for (var index = 0; index < 64; index++)
        {
            _ = _world.CreateEntity().Set(new TestSpeed { Value = 4 + index });
        }

        _world.AddSystem(new JobChangingSystem { Target = target });
        _world.Progress();

        _world.Destroy();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASystemWhoseJobsChangedEntities_WhenItRunsAgain_ThenNoGarbageIsMade()
    {
        JobWorkers.WaitUntilStarted(WorkerCount);
        _world.Set(default(TestRecord));
        var target = _world.CreateEntity();
        for (var index = 0; index < 64; index++)
        {
            _ = _world.CreateEntity().Set(new TestSpeed { Value = 4 + index });
        }

        _world.AddSystem(new JobChangingSystem { Target = target });
        _world.Progress();

        var before = GC.GetAllocatedBytesForCurrentThread();
        _world.Progress();
        _world.Progress();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void GivenAWorldWithSystems_WhenItIsDestroyed_ThenItsSystemsAreDestroyed()
    {
        var world = World.Create("Systems"u8);
        var destroyCount = stackalloc int[1];
        world.AddSystem(new RecordingSystem { DestroyCount = (nint)destroyCount });
        world.AddSystem(new RecordingSystem { DestroyCount = (nint)destroyCount }, SystemPhase.OnStore);

        world.Destroy();

        unsafe
        {
            Assert.Equal(2, *destroyCount);
        }
    }

    [Fact]
    public void GivenASystemThatAddsASystem_WhenItRuns_ThenItIsAProblem()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(default(AddingSystem));

        _world.Progress();
        _world.Progress();

        Assert.Equal(0, _world.Get<TestRecord>().Runs);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("while its systems ran", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenWorldsAreMadeAndDestroyed_ThenTheListHasEachLiveOneInTheOrderTheyWereMade()
    {
        var first = World.Create("Listed first"u8);
        var second = World.Create("Listed second"u8);

        var listed = GetListedNames();
        var firstIndex = listed.IndexOf("Listed first");
        Assert.True(firstIndex >= 0);
        Assert.True(listed.IndexOf("Listed second") > firstIndex);

        first.Destroy();
        listed = GetListedNames();
        Assert.DoesNotContain("Listed first", listed);
        Assert.Contains("Listed second", listed);

        second.Destroy();
        Assert.DoesNotContain("Listed second", GetListedNames());
    }

    [Fact]
    public void GivenTwoWorlds_WhenAnEntitysWorldIsLookedForInTheList_ThenItsIndexIsItsPlace()
    {
        var other = World.Create("Listed after"u8);
        var entity = other.CreateEntity();
        var index = GetListedNames().IndexOf("Listed after");

        var isFound = WorldList.TryGetIndex(entity, out var foundIndex);
        var isNoneFound = WorldList.TryGetIndex(default, out _);

        other.Destroy();
        Assert.Equal((true, index), (isFound, foundIndex));
        Assert.False(isNoneFound);
        Assert.False(WorldList.TryGetIndex(entity, out _));
    }

    private static void AssertLoopFailed()
    {
        Assert.Contains("gained or lost entities while the loop went through it", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static List<string> GetListedNames()
    {
        var worlds = new World[1024];
        var count = WorldList.Read(worlds);
        var names = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var name = worlds[i].Name;
            names.Add(System.Text.Encoding.UTF8.GetString(name.AsUtf8()));
        }

        return names;
    }

    private void MakeAsManyQueriesAsAWorldCanHave()
    {
        Func<EntityQuery, EntityQuery>[] additions =
        [
            static query => query.With<TestGust>(),
            static query => query.With<TestLikes>(),
            static query => query.With<TestLooksAt>(),
            static query => query.With<TestMarker>(),
            static query => query.With<TestPosition>(),
            static query => query.With<TestSleeping>(),
            static query => query.With<TestSpeed>(),
            static query => query.With<TestWind>()
        ];
        Assert.Equal(World.MaximumQueryCount, 1 << additions.Length);
        for (var combination = 0; combination < World.MaximumQueryCount; combination++)
        {
            var query = _world.Query();
            for (var i = 0; i < additions.Length; i++)
            {
                query = (combination & (1 << i)) != 0 ? additions[i](query) : query;
            }

            Assert.False(query.IsNone);
        }
    }

    private static List<int> GetSpeeds(EntityQuery query)
    {
        var speeds = new List<int>();
        foreach (var table in query)
        {
            foreach (var speed in table.GetSpan<TestSpeed>())
            {
                speeds.Add(speed.Value);
            }
        }

        return speeds;
    }

    private static void SetAsComponent<T>(Entity entity)
        where T : unmanaged
    {
        _ = entity.Set(default(T));
    }

    private static bool IsReadAsComponent<T>(Entity entity)
        where T : unmanaged
    {
        return !System.Runtime.CompilerServices.Unsafe.IsNullRef(ref entity.Get<T>());
    }
}
