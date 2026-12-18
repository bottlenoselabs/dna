// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class WorldTests : IDisposable
{
    private readonly World _world;
    private readonly EntityComponent<TestPosition> _position;
    private readonly EntityComponent<TestSpeed> _speed;
    private readonly EntityTag _sleeping;

    public WorldTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(3).IsError);
        _world = World.Create("Test"u8);
        _position = _world.RegisterComponent<TestPosition>();
        _speed = _world.RegisterComponent<TestSpeed>();
        _sleeping = _world.RegisterTag();
    }

    public void Dispose()
    {
        _world.Destroy();
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void AnEntityHasTheComponentsItWasMadeWith()
    {
        var position = new TestPosition
        {
            X = 1,
            Y = 2
        };
        var entity = _world.CreateEntity(_position, position);

        Assert.True(_world.Contains(entity));
        Assert.True(_world.Has(entity, _position));
        Assert.False(_world.Has(entity, _speed));
        Assert.Equal(2, _world.Get(entity, _position).Y);
        Assert.Equal(1, _world.Count);
        Assert.Equal(3, _world.ComponentCount);
    }

    [Fact]
    public void ADestroyedEntityIsGoneAndItsPlaceGoesToANewOne()
    {
        var old = _world.CreateEntity(_speed, new TestSpeed { Value = 1 });

        Assert.True(_world.DestroyEntity(old));
        var added = _world.CreateEntity(_speed, new TestSpeed { Value = 2 });

        Assert.False(_world.Contains(old));
        Assert.False(_world.DestroyEntity(old));
        Assert.False(_world.Has(old, _speed));
        Assert.True(_world.Contains(added));
        Assert.NotEqual(old, added);
        Assert.Equal(2, _world.Get(added, _speed).Value);
        Assert.Equal(1, _world.Count);
    }

    [Fact]
    public void DestroyingAnEntityKeepsTheOthersComponents()
    {
        var entities = new Entity[5];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = _world.CreateEntity(_speed, new TestSpeed { Value = i });
        }

        Assert.True(_world.DestroyEntity(entities[1]));

        for (var i = 0; i < entities.Length; i++)
        {
            if (i != 1)
            {
                Assert.Equal(i, _world.Get(entities[i], _speed).Value);
            }
        }
    }

    [Fact]
    public void ComponentsCanBeAddedAndRemoved()
    {
        var entity = _world.CreateEntity(_position, new TestPosition { X = 3 });
        var other = _world.CreateEntity(_position, new TestPosition { X = 4 });

        _world.Set(entity, _speed, new TestSpeed { Value = 5 });
        _world.Set(entity, _speed, new TestSpeed { Value = 6 });

        Assert.Equal(3, _world.Get(entity, _position).X);
        Assert.Equal(6, _world.Get(entity, _speed).Value);
        Assert.Equal(4, _world.Get(other, _position).X);
        Assert.True(_world.Remove(entity, _position));
        Assert.False(_world.Remove(entity, _position));
        Assert.False(_world.Has(entity, _position));
        Assert.Equal(6, _world.Get(entity, _speed).Value);
        Assert.Equal(4, _world.Get(other, _position).X);
    }

    [Fact]
    public void AQueryFindsEachEntityWithItsComponents()
    {
        _ = _world.CreateEntity(_position, default(TestPosition));
        _ = _world.CreateEntity(_speed, default(TestSpeed));
        _ = _world.CreateEntity(_position, new TestPosition { X = 1 }, _speed, new TestSpeed { Value = 1 });
        _ = _world.CreateEntity(_speed, new TestSpeed { Value = 2 }, _position, new TestPosition { X = 2 });
        var query = _world.CreateQuery().With(_position).With(_speed);

        var found = new List<int>();
        foreach (var table in query)
        {
            Assert.Equal(table.Count, table.GetEntities().Length);
            foreach (var position in table.GetSpan(_position))
            {
                found.Add(position.X);
            }
        }

        Assert.Equal([1, 2], found);
        Assert.Equal(2, query.Count);
        Assert.Equal(3, _world.CreateQuery().With(_speed).Count);
    }

    [Fact]
    public void AQueryCanLeaveOutEntitiesWithAComponent()
    {
        _ = _world.CreateEntity(_speed, new TestSpeed { Value = 1 });
        _ = _world.CreateEntity(_speed, new TestSpeed { Value = 2 }, _position, default(TestPosition));
        var query = _world.CreateQuery().With(_speed).Without(_position);

        var found = new List<int>();
        foreach (var table in query)
        {
            foreach (var speed in table.GetSpan(_speed))
            {
                found.Add(speed.Value);
            }
        }

        Assert.Equal([1], found);
        Assert.Equal(1, query.Count);
    }

    [Fact]
    public void ATagCanBeAddedAndRemovedAndKeepsTheComponents()
    {
        var entity = _world.CreateEntity(_speed, new TestSpeed { Value = 7 });

        Assert.True(_world.Add(entity, _sleeping));
        Assert.False(_world.Add(entity, _sleeping));

        Assert.True(_world.Has(entity, _sleeping));
        Assert.Equal(7, _world.Get(entity, _speed).Value);
        Assert.True(_world.Remove(entity, _sleeping));
        Assert.False(_world.Remove(entity, _sleeping));
        Assert.False(_world.Has(entity, _sleeping));
        Assert.Equal(7, _world.Get(entity, _speed).Value);
    }

    [Fact]
    public void ATagHasNoColumn()
    {
        var entity = _world.CreateEntity(_speed, default(TestSpeed));
        Assert.True(_world.Add(entity, _sleeping));
        var tagOnly = _world.CreateEntity();
        Assert.True(_world.Add(tagOnly, _sleeping));

        var columnCounts = new List<int>();
        foreach (var table in _world.CreateQuery().With(_sleeping))
        {
            columnCounts.Add(table.ColumnCount);
        }

        Assert.Equal([0, 1], columnCounts.Order());
    }

    [Fact]
    public void AQueryFindsOrLeavesOutEntitiesWithATag()
    {
        var awake = _world.CreateEntity(_speed, new TestSpeed { Value = 1 });
        var asleep = _world.CreateEntity(_speed, new TestSpeed { Value = 2 });
        Assert.True(_world.Add(asleep, _sleeping));

        Assert.Equal([1], GetSpeeds(_world.CreateQuery().With(_speed).Without(_sleeping)));
        Assert.Equal([2], GetSpeeds(_world.CreateQuery().With(_speed).With(_sleeping)));
        Assert.Equal(1, _world.CreateQuery().With(_sleeping).Count);
        Assert.True(_world.Contains(awake));
    }

    [Fact]
    public void AJobRunsOnEachEntityOfAQuery()
    {
        const int count = 10_000;
        var entities = new Entity[count];
        for (var i = 0; i < count; i++)
        {
            entities[i] = i % 3 == 0
                ? _world.CreateEntity(_position, new TestPosition { X = i }, _speed, new TestSpeed { Value = 2 })
                : _world.CreateEntity(_speed, new TestSpeed { Value = 2 }, _position, new TestPosition { X = i });
            if (i % 5 == 0)
            {
                _world.Set(entities[i], _speed, new TestSpeed { Value = 3 });
            }
        }

        var movingJob = new MovingJob
        {
            Position = _position,
            Speed = _speed
        };
        _world.Schedule(movingJob, _world.CreateQuery().With(_position).With(_speed), 64).Wait();

        for (var i = 0; i < count; i++)
        {
            Assert.Equal(i + (i % 5 == 0 ? 3 : 2), _world.Get(entities[i], _position).X);
        }
    }

    [Fact]
    public void AJobWithNothingToDoWaitsForWhatItCameAfter()
    {
        var movingJob = new MovingJob
        {
            Position = _position,
            Speed = _speed
        };

        var job = _world.Schedule(movingJob, _world.CreateQuery().With(_position), 64);

        Assert.True(job.IsDone);
    }

    [Fact]
    public void EntitiesDontChangeWhileAJobRunsOnThem()
    {
        _ = _world.CreateEntity(_position, default(TestPosition), _speed, default(TestSpeed));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.CreateQuery().With(_position), 1);

        var created = _world.CreateEntity();
        Volatile.Write(ref *isReleased, 1);
        job.Wait();

        Assert.True(created.IsNone);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("while a job ran on their world", StringComparison.Ordinal));
    }

    [Fact]
    public void WorldsKeepTheirOwnEntitiesAndComponents()
    {
        var other = World.Create("Other"u8);
        var otherSpeed = other.RegisterComponent<TestSpeed>();
        var entity = _world.CreateEntity(_speed, new TestSpeed { Value = 1 });
        var otherEntity = other.CreateEntity(otherSpeed, new TestSpeed { Value = 2 });
        _ = other.CreateEntity(otherSpeed, new TestSpeed { Value = 3 });

        Assert.True(_world.Name == "Test"u8);
        Assert.True(other.Name == "Other"u8);
        Assert.Equal(1, _world.Count);
        Assert.Equal(2, other.Count);
        Assert.Equal(1, other.ComponentCount);
        Assert.Equal(1, _world.Get(entity, _speed).Value);
        Assert.Equal(2, other.Get(otherEntity, otherSpeed).Value);
        Assert.Equal(2, other.CreateQuery().With(otherSpeed).Count);
        other.Destroy();

        Assert.False(other.IsAlive);
        Assert.Equal(1, _world.Get(entity, _speed).Value);
    }

    [Fact]
    public void DestroyingAWorldGivesBackItsMemory()
    {
        var world = World.Create("Speeds"u8);
        var speed = world.RegisterComponent<TestSpeed>();
        for (var i = 0; i < 1000; i++)
        {
            _ = world.CreateEntity(speed, new TestSpeed { Value = i });
        }

        var allocated = Memory.EntitiesBudget.Allocated;
        world.Destroy();

        Assert.True(Memory.EntitiesBudget.Allocated < allocated);
        Assert.False(world.IsAlive);
    }

    [Fact]
    public void AWorldThatWasDestroyedIsAProblem()
    {
        var world = World.Create("Destroyed"u8);
        world.Destroy();

        var tableCount = 0;
        foreach (var table in world.CreateQuery())
        {
            tableCount += table.Count;
        }

        Assert.Equal(0, tableCount);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("after it was destroyed", StringComparison.Ordinal));
    }

    [Fact]
    public void AQueryKeepsTheTablesMadeAfterIt()
    {
        var query = _world.CreateQuery().With(_speed);
        var before = query.Count;
        var entity = _world.CreateEntity(_speed, new TestSpeed { Value = 1 });
        _world.Set(entity, _position, new TestPosition { X = 2 });
        _ = _world.CreateEntity(_position, new TestPosition { X = 3 }, _speed, new TestSpeed { Value = 4 });
        Assert.True(_world.Add(entity, _sleeping));

        Assert.Equal(0, before);
        Assert.Equal(2, query.Count);
        Assert.Equal([1, 4], GetSpeeds(query).Order());
    }

    [Fact]
    public void AQueryThatIsChangedFindsItsTablesAgain()
    {
        _ = _world.CreateEntity(_speed, new TestSpeed { Value = 1 });
        _ = _world.CreateEntity(_position, default(TestPosition), _speed, new TestSpeed { Value = 2 });
        var query = _world.CreateQuery().With(_speed);
        var before = query.Count;

        _ = query.Without(_position);

        Assert.Equal(2, before);
        Assert.Equal([1], GetSpeeds(query));
    }

    [Fact]
    public void AWorldHasUpToTheMostComponentsAndTags()
    {
        var world = World.Create("Many"u8);
        var tags = new List<EntityTag>();
        while (world.ComponentCount < World.MaximumComponentCount - 1)
        {
            tags.Add(world.RegisterTag());
        }

        var last = world.RegisterComponent<TestSpeed>();
        var entity = world.CreateEntity(last, new TestSpeed { Value = 5 });
        foreach (var tag in tags)
        {
            Assert.True(world.Add(entity, tag));
        }

        var query = world.CreateQuery().With(last).With(tags[^1]).With(tags[63]).With(tags[64]);
        var oneMore = world.RegisterTag();

        Assert.Equal(256, World.MaximumComponentCount);
        Assert.Equal(1, query.Count);
        Assert.Equal(5, world.Get(entity, last).Value);
        Assert.True(world.Has(entity, tags[200]));
        Assert.True(oneMore.IsNone);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("at most 256", StringComparison.Ordinal));
        world.Destroy();
    }

    [Fact]
    public void AJobWithAQueryOfAnotherWorldIsAProblem()
    {
        var other = World.Create("Other"u8);
        var otherPosition = other.RegisterComponent<TestPosition>();
        var movingJob = new MovingJob
        {
            Position = _position,
            Speed = _speed
        };

        var job = _world.Schedule(movingJob, other.CreateQuery().With(otherPosition), 64);

        Assert.True(job.IsDone);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("another world", StringComparison.Ordinal));
        other.Destroy();
    }

    [Fact]
    public void AWorldHasOneOfASingleton()
    {
        var wind = _world.RegisterComponent<TestSpeed>();
        var hadWind = _world.HasSingleton(wind);
        _world.SetSingleton(wind, new TestSpeed { Value = 3 });
        _world.GetSingleton(wind).Value += 4;

        Assert.False(hadWind);
        Assert.True(_world.HasSingleton(wind));
        Assert.Equal(7, _world.GetSingleton(wind).Value);
        Assert.Equal(0, _world.Count);
        Assert.Equal(0, _world.CreateQuery().With(wind).Count);
        Assert.True(_world.RemoveSingleton(wind));
        Assert.False(_world.RemoveSingleton(wind));
        Assert.False(_world.HasSingleton(wind));
    }

    [Fact]
    public void ASingletonIsApartFromTheEntitiesWithItsComponent()
    {
        var entity = _world.CreateEntity(_speed, new TestSpeed { Value = 1 });
        _world.SetSingleton(_speed, new TestSpeed { Value = 2 });
        _world.Get(entity, _speed).Value = 3;

        Assert.Equal(2, _world.GetSingleton(_speed).Value);
        Assert.Equal(1, _world.CreateQuery().With(_speed).Count);
    }

    [Fact]
    public void AJobReadsASingleton()
    {
        var wind = _world.RegisterComponent<TestSpeed>();
        _world.SetSingleton(wind, new TestSpeed { Value = 5 });
        var entities = new Entity[300];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = _world.CreateEntity(_position, new TestPosition { X = i });
        }

        var windJob = new WindJob
        {
            Position = _position,
            Wind = wind
        };
        _world.Schedule(windJob, _world.CreateQuery().With(_position), 64).Wait();

        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(i + 5, _world.Get(entities[i], _position).X);
        }
    }

    [Fact]
    public void ASingletonDoesntChangeWhileAJobRunsOnItsWorld()
    {
        var wind = _world.RegisterComponent<TestSpeed>();
        _world.SetSingleton(wind, new TestSpeed { Value = 1 });
        _ = _world.CreateEntity(_position, default(TestPosition));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.CreateQuery().With(_position), 1);

        _world.SetSingleton(wind, new TestSpeed { Value = 2 });
        var isRemoved = _world.RemoveSingleton(wind);
        Volatile.Write(ref *isReleased, 1);
        job.Wait();

        Assert.False(isRemoved);
        Assert.Equal(1, _world.GetSingleton(wind).Value);
    }

    [Fact]
    public void ASingletonThatWasntSetIsAProblem()
    {
        var wind = _world.RegisterComponent<TestSpeed>();

        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref _world.GetSingleton(wind)));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("set it first", StringComparison.Ordinal));
    }

    [Fact]
    public void AComponentAnEntityDoesntHaveIsAProblem()
    {
        var entity = _world.CreateEntity(_speed, default(TestSpeed));

        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref _world.Get(entity, _position)));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("doesn't have", StringComparison.Ordinal));
    }

    private List<int> GetSpeeds(EntityQuery query)
    {
        var speeds = new List<int>();
        foreach (var table in query)
        {
            foreach (var speed in table.GetSpan(_speed))
            {
                speeds.Add(speed.Value);
            }
        }

        return speeds;
    }
}
