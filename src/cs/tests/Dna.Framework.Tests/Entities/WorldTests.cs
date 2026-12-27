// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class WorldTests : IDisposable
{
    private readonly World _world;

    public WorldTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(3).IsError);
        _world = World.Create("Test"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void ATableSaysWhatItsEntitiesHave()
    {
        _ = _world.CreateEntity().Set(default(TestPosition)).Add<TestSleeping>();

        foreach (var table in _world.Query<TestPosition>())
        {
            Assert.True(table.Has<TestPosition>());
            Assert.True(table.Has<TestSleeping>());
            Assert.False(table.Has<TestSpeed>());
        }
    }

    [Fact]
    public void AnEntityHasTheComponentsItWasGiven()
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
    public void ADestroyedEntityIsGoneAndItsPlaceGoesToANewOne()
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
    public void EntitiesThatAreAliveHaveSlotsOfTheirOwnFromOne()
    {
        var first = _world.CreateEntity();
        var second = _world.CreateEntity();

        Assert.Equal(0, default(Entity).Slot);
        Assert.Equal(1, first.Slot);
        Assert.Equal(2, second.Slot);
    }

    [Fact]
    public void ANewEntityGetsTheSlotOfADestroyedOne()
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
    public void DestroyingAnEntityKeepsTheOthersComponents()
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
    public void ComponentsCanBeAddedAndRemoved()
    {
        var entity = _world.CreateEntity().Set(new TestPosition { X = 3 });
        var other = _world.CreateEntity().Set(new TestPosition { X = 4 });

        _ = entity.Set(new TestSpeed { Value = 5 }).Set(new TestSpeed { Value = 6 });

        Assert.Equal(3, entity.Get<TestPosition>().X);
        Assert.Equal(6, entity.Get<TestSpeed>().Value);
        Assert.Equal(4, other.Get<TestPosition>().X);
        _ = entity.Remove<TestPosition>().Remove<TestPosition>();
        Assert.False(entity.Has<TestPosition>());
        Assert.Equal(6, entity.Get<TestSpeed>().Value);
        Assert.Equal(4, other.Get<TestPosition>().X);
    }

    [Fact]
    public void AQueryFindsEachEntityWithItsComponents()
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
    public void AQueryCanLeaveOutEntitiesWithAComponent()
    {
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Set(default(TestPosition));
        var query = _world.Query<TestSpeed>().Without<TestPosition>();

        Assert.Equal([1], GetSpeeds(query));
        Assert.Equal(1, query.Count);
    }

    [Fact]
    public void TheSameQueryIsMadeOnce()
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
    public void ATagCanBeAddedAndRemovedAndKeepsTheComponents()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 7 });

        _ = entity.Add<TestSleeping>().Add<TestSleeping>();

        Assert.True(entity.Has<TestSleeping>());
        Assert.Equal(7, entity.Get<TestSpeed>().Value);
        _ = entity.Remove<TestSleeping>();
        Assert.False(entity.Has<TestSleeping>());
        Assert.Equal(7, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void ATagHasNoColumn()
    {
        _ = _world.CreateEntity().Set(default(TestSpeed)).Add<TestSleeping>();
        _ = _world.CreateEntity().Add<TestSleeping>();

        var columnCounts = new List<int>();
        foreach (var table in _world.Query<TestSleeping>())
        {
            columnCounts.Add(table.ColumnCount);
        }

        Assert.Equal([0, 1], columnCounts.Order());
    }

    [Fact]
    public void ATagGivenAValueIsAProblem()
    {
        var entity = _world.CreateEntity().Add<TestMarker>();

        SetAsComponent<TestMarker>(entity);

        Assert.True(entity.Has<TestMarker>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("add it instead", StringComparison.Ordinal));
    }

    [Fact]
    public void AQueryFindsOrLeavesOutEntitiesWithATag()
    {
        var awake = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Add<TestSleeping>();

        Assert.Equal([1], GetSpeeds(_world.Query<TestSpeed>().Without<TestSleeping>()));
        Assert.Equal([2], GetSpeeds(_world.Query<TestSpeed, TestSleeping>()));
        Assert.Equal(1, _world.Query<TestSleeping>().Count);
        Assert.True(awake.IsAlive);
    }

    [Fact]
    public void AJobRunsOnEachEntityOfAQuery()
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
    public void AJobWithNothingToDoWaitsForWhatItCameAfter()
    {
        var job = _world.Schedule(default(MovingJob), _world.Query<TestPosition, TestSpeed>(), 64);

        Assert.True(job.IsDone);
    }

    [Fact]
    public void EntitiesDontChangeWhileAJobRunsOnThem()
    {
        var entity = _world.CreateEntity().Set(default(TestPosition)).Set(default(TestSpeed));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.Query<TestPosition>(), 1);

        var created = _world.CreateEntity();
        _ = entity.Set(default(TestWind));
        Volatile.Write(ref *isReleased, 1);
        job.Wait();

        Assert.True(created.IsNone);
        Assert.False(entity.Has<TestWind>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("while a job ran on their world", StringComparison.Ordinal));
    }

    [Fact]
    public void WorldsKeepTheirOwnEntities()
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

        Assert.False(other.IsAlive);
        Assert.Equal(1, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void AnEntityOfAnotherWorldIsNotInThisOne()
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
    public void AnEntitysRowIsWhereItsTableHasIt()
    {
        _ = _world.CreateEntity().Set(new TestPosition { X = 1 });
        var entity = _world.CreateEntity().Set(new TestPosition { X = 2 });
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 3 });

        Assert.True(_world.TryGetRow(entity, out var table, out var row));

        Assert.Equal(entity, table.GetEntities()[row]);
        Assert.Equal(2, table.GetSpan<TestPosition>()[row].X);
    }

    [Fact]
    public void ADestroyedEntityNoneAndAnotherWorldsEntityHaveNoRow()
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
    public void EntitiesAsKeysAreInTheSameOrderInEveryWorld()
    {
        var other = World.Create("Other"u8);
        var map = HashMapDynamic.Create<Entity, int>(Memory.Allocator);
        var otherMap = HashMapDynamic.Create<Entity, int>(Memory.Allocator);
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
    public void EntitiesOfTwoWorldsAreDifferentKeys()
    {
        var other = World.Create("Other"u8);
        var map = HashMapDynamic.Create<Entity, int>(Memory.Allocator);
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
    public void DestroyingAWorldGivesBackItsMemory()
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
    public void AWorldThatWasDestroyedIsAProblem()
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
    public void AQueryKeepsTheTablesMadeAfterIt()
    {
        var query = _world.Query<TestSpeed>();
        var before = query.Count;
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 }).Set(new TestPosition { X = 2 }).Add<TestSleeping>();
        _ = _world.CreateEntity().Set(new TestPosition { X = 3 }).Set(new TestSpeed { Value = 4 });

        Assert.Equal(0, before);
        Assert.Equal(2, query.Count);
        Assert.Equal([1, 4], GetSpeeds(query).Order());
    }

    [Fact]
    public void QueriesKeepTheirOwnTablesInTheOrderTheyWereMade()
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
    public void AQueryIsReadToItsEndWhileOthersAreMade()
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
    public void AJobWithAQueryOfAnotherWorldIsAProblem()
    {
        var other = World.Create("Other"u8);

        var job = _world.Schedule(default(MovingJob), other.Query<TestPosition>(), 64);

        Assert.True(job.IsDone);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("another world", StringComparison.Ordinal));
        other.Destroy();
    }

    [Fact]
    public void AWorldHasOneOfASingleton()
    {
        var hadWind = _world.Has<TestWind>();
        _world.Set(new TestWind { Value = 3 });
        _world.Get<TestWind>().Value += 4;

        Assert.False(hadWind);
        Assert.True(_world.Has<TestWind>());
        Assert.Equal(7, _world.Get<TestWind>().Value);
        Assert.Equal(0, _world.Count);
        Assert.Equal(0, _world.Query<TestWind>().Count);
        Assert.True(_world.Remove<TestWind>());
        Assert.False(_world.Remove<TestWind>());
        Assert.False(_world.Has<TestWind>());
    }

    [Fact]
    public void ASingletonIsApartFromTheEntitiesWithItsComponent()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        _world.Set(new TestSpeed { Value = 2 });
        entity.Get<TestSpeed>().Value = 3;

        Assert.Equal(2, _world.Get<TestSpeed>().Value);
        Assert.Equal(1, _world.Query<TestSpeed>().Count);
    }

    [Fact]
    public void AJobReadsASingleton()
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
    public void ASingletonDoesntChangeWhileAJobRunsOnItsWorld()
    {
        _world.Set(new TestWind { Value = 1 });
        _ = _world.CreateEntity().Set(default(TestPosition));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.Query<TestPosition>(), 1);

        _world.Set(new TestWind { Value = 2 });
        var isRemoved = _world.Remove<TestWind>();
        Volatile.Write(ref *isReleased, 1);
        job.Wait();

        Assert.False(isRemoved);
        Assert.Equal(1, _world.Get<TestWind>().Value);
    }

    [Fact]
    public void ASingletonThatWasntSetIsAProblem()
    {
        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref _world.Get<TestWind>()));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("set it first", StringComparison.Ordinal));
    }

    [Fact]
    public void AComponentAnEntityDoesntHaveIsAProblem()
    {
        var entity = _world.CreateEntity().Set(default(TestSpeed));

        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref entity.Get<TestPosition>()));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("doesn't have", StringComparison.Ordinal));
    }

    [Fact]
    public void ATagOrARelationshipReadAsAComponentIsAProblem()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity().Add<TestSleeping>().Add<TestLikes>(target);

        Assert.True(entity.Has<TestSleeping>());
        Assert.True(entity.Has<TestLikes>());
        Assert.False(IsReadAsComponent<TestSleeping>(entity));
        Assert.False(IsReadAsComponent<TestLikes>(entity));
        Assert.Equal(2, LogMessages.Messages.Count(static message => message.Contains("doesn't have", StringComparison.Ordinal)));
    }

    [Fact]
    public void AComponentOfADestroyedEntityIsAProblem()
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
    public void AComponentHasTheSameNumberInEveryWorld()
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
    public void SystemsRunInTheOrderOfTheirPhasesThenAsTheyWereAdded()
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
    public void ASystemKeepsItsDataBetweenRuns()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(default(RecordingSystem));

        _world.Progress();
        _world.Progress();
        _world.Progress();

        Assert.Equal(3, _world.Get<TestRecord>().Runs);
    }

    [Fact]
    public void ASystemRunsOnceInItsProgressesPerRun()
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
    public void ASystemThatRunsInFewerThanOneProgressIsAProblem()
    {
        _world.AddSystem(default(UnrunnableSystem));

        Assert.Equal(0, _world.SystemCount);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("fewer than one progress", StringComparison.Ordinal));
    }

    [Fact]
    public void ChangesWhileASystemRunsAreMadeAfterIt()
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
        Assert.Equal([2, 9], GetSpeeds(_world.Query<TestSpeed>()).Order());
        Assert.Equal(3, _world.Count);
    }

    [Fact]
    public void RunningSystemsMakesNoGarbage()
    {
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
    public void ChangesFromTheJobsOfASystemAreMadeAfterItInTheOrderOfTheirRows()
    {
        _world.Set(default(TestRecord));
        var target = _world.CreateEntity();
        var entities = stackalloc Entity[8];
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
    public void ChangingEntitiesFromAJobThatNoSystemScheduledIsAProblem()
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
    public void ChangesFromJobsMakeNoGarbage()
    {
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
    public void DestroyingAWorldDestroysItsSystems()
    {
        var world = World.Create("Systems"u8);
        var destroyCount = stackalloc int[1];
        world.AddSystem(new RecordingSystem { DestroyCount = destroyCount });
        world.AddSystem(new RecordingSystem { DestroyCount = destroyCount }, SystemPhase.OnStore);

        world.Destroy();

        Assert.Equal(2, *destroyCount);
    }

    [Fact]
    public void AddingASystemWhileSystemsRunIsAProblem()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(default(AddingSystem));

        _world.Progress();
        _world.Progress();

        Assert.Equal(0, _world.Get<TestRecord>().Runs);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("while its systems ran", StringComparison.Ordinal));
    }

    [Fact]
    public void TheWorldListHasEachLiveWorldInTheOrderTheyWereMade()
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
