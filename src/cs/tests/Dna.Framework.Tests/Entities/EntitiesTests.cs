// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class EntitiesTests : IDisposable
{
    private readonly EntityComponent<TestPosition> _position;
    private readonly EntityComponent<TestSpeed> _speed;
    private readonly EntityTag _sleeping;

    public EntitiesTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(3).IsError);
        Assert.False(Entities.Initialize().IsError);
        _position = Entities.RegisterComponent<TestPosition>();
        _speed = Entities.RegisterComponent<TestSpeed>();
        _sleeping = Entities.RegisterTag();
    }

    public void Dispose()
    {
        Entities.Shutdown();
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
        var entity = Entities.Create(_position, position);

        Assert.True(Entities.IsAlive(entity));
        Assert.True(Entities.Has(entity, _position));
        Assert.False(Entities.Has(entity, _speed));
        Assert.Equal(2, Entities.Get(entity, _position).Y);
        Assert.Equal(1, Entities.Count);
        Assert.Equal(3, Entities.ComponentCount);
    }

    [Fact]
    public void ADestroyedEntityIsGoneAndItsPlaceGoesToANewOne()
    {
        var old = Entities.Create(_speed, new TestSpeed { Value = 1 });

        Assert.True(Entities.Destroy(old));
        var added = Entities.Create(_speed, new TestSpeed { Value = 2 });

        Assert.False(Entities.IsAlive(old));
        Assert.False(Entities.Destroy(old));
        Assert.False(Entities.Has(old, _speed));
        Assert.True(Entities.IsAlive(added));
        Assert.NotEqual(old, added);
        Assert.Equal(2, Entities.Get(added, _speed).Value);
        Assert.Equal(1, Entities.Count);
    }

    [Fact]
    public void DestroyingAnEntityKeepsTheOthersComponents()
    {
        var entities = new Entity[5];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = Entities.Create(_speed, new TestSpeed { Value = i });
        }

        Assert.True(Entities.Destroy(entities[1]));

        for (var i = 0; i < entities.Length; i++)
        {
            if (i != 1)
            {
                Assert.Equal(i, Entities.Get(entities[i], _speed).Value);
            }
        }
    }

    [Fact]
    public void ComponentsCanBeAddedAndRemoved()
    {
        var entity = Entities.Create(_position, new TestPosition { X = 3 });
        var other = Entities.Create(_position, new TestPosition { X = 4 });

        Entities.Set(entity, _speed, new TestSpeed { Value = 5 });
        Entities.Set(entity, _speed, new TestSpeed { Value = 6 });

        Assert.Equal(3, Entities.Get(entity, _position).X);
        Assert.Equal(6, Entities.Get(entity, _speed).Value);
        Assert.Equal(4, Entities.Get(other, _position).X);
        Assert.True(Entities.Remove(entity, _position));
        Assert.False(Entities.Remove(entity, _position));
        Assert.False(Entities.Has(entity, _position));
        Assert.Equal(6, Entities.Get(entity, _speed).Value);
        Assert.Equal(4, Entities.Get(other, _position).X);
    }

    [Fact]
    public void AQueryFindsEachEntityWithItsComponents()
    {
        _ = Entities.Create(_position, default(TestPosition));
        _ = Entities.Create(_speed, default(TestSpeed));
        _ = Entities.Create(_position, new TestPosition { X = 1 }, _speed, new TestSpeed { Value = 1 });
        _ = Entities.Create(_speed, new TestSpeed { Value = 2 }, _position, new TestPosition { X = 2 });
        var query = Entities.Query(_position).With(_speed);

        var found = new List<int>();
        foreach (var table in Entities.GetTables(query))
        {
            Assert.Equal(table.Count, table.GetEntities().Length);
            foreach (var position in table.GetSpan(_position))
            {
                found.Add(position.X);
            }
        }

        Assert.Equal([1, 2], found);
        Assert.Equal(2, Entities.CountOf(query));
        Assert.Equal(3, Entities.CountOf(Entities.Query(_speed)));
    }

    [Fact]
    public void AQueryCanLeaveOutEntitiesWithAComponent()
    {
        _ = Entities.Create(_speed, new TestSpeed { Value = 1 });
        _ = Entities.Create(_speed, new TestSpeed { Value = 2 }, _position, default(TestPosition));
        var query = Entities.Query(_speed).Without(_position);

        var found = new List<int>();
        foreach (var table in Entities.GetTables(query))
        {
            foreach (var speed in table.GetSpan(_speed))
            {
                found.Add(speed.Value);
            }
        }

        Assert.Equal([1], found);
        Assert.Equal(1, Entities.CountOf(query));
    }

    [Fact]
    public void ATagCanBeAddedAndRemovedAndKeepsTheComponents()
    {
        var entity = Entities.Create(_speed, new TestSpeed { Value = 7 });

        Assert.True(Entities.Add(entity, _sleeping));
        Assert.False(Entities.Add(entity, _sleeping));

        Assert.True(Entities.Has(entity, _sleeping));
        Assert.Equal(7, Entities.Get(entity, _speed).Value);
        Assert.True(Entities.Remove(entity, _sleeping));
        Assert.False(Entities.Remove(entity, _sleeping));
        Assert.False(Entities.Has(entity, _sleeping));
        Assert.Equal(7, Entities.Get(entity, _speed).Value);
    }

    [Fact]
    public void ATagHasNoColumn()
    {
        var entity = Entities.Create(_speed, default(TestSpeed));
        Assert.True(Entities.Add(entity, _sleeping));
        var tagOnly = Entities.Create();
        Assert.True(Entities.Add(tagOnly, _sleeping));

        var columnCounts = new List<int>();
        foreach (var table in Entities.GetTables(Entities.Query(_sleeping)))
        {
            columnCounts.Add(table.ColumnCount);
        }

        Assert.Equal([0, 1], columnCounts.Order());
    }

    [Fact]
    public void AQueryFindsOrLeavesOutEntitiesWithATag()
    {
        var awake = Entities.Create(_speed, new TestSpeed { Value = 1 });
        var asleep = Entities.Create(_speed, new TestSpeed { Value = 2 });
        Assert.True(Entities.Add(asleep, _sleeping));

        Assert.Equal([1], GetSpeeds(Entities.Query(_speed).Without(_sleeping)));
        Assert.Equal([2], GetSpeeds(Entities.Query(_speed).With(_sleeping)));
        Assert.Equal(1, Entities.CountOf(Entities.Query(_sleeping)));
        Assert.True(Entities.IsAlive(awake));
    }

    [Fact]
    public void AJobRunsOnEachEntityOfAQuery()
    {
        const int count = 10_000;
        var entities = new Entity[count];
        for (var i = 0; i < count; i++)
        {
            entities[i] = i % 3 == 0
                ? Entities.Create(_position, new TestPosition { X = i }, _speed, new TestSpeed { Value = 2 })
                : Entities.Create(_speed, new TestSpeed { Value = 2 }, _position, new TestPosition { X = i });
            if (i % 5 == 0)
            {
                Entities.Set(entities[i], _speed, new TestSpeed { Value = 3 });
            }
        }

        var movingJob = new MovingJob
        {
            Position = _position,
            Speed = _speed
        };
        Entities.Schedule(movingJob, Entities.Query(_position).With(_speed), 64).Wait();

        for (var i = 0; i < count; i++)
        {
            Assert.Equal(i + (i % 5 == 0 ? 3 : 2), Entities.Get(entities[i], _position).X);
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

        var job = Entities.Schedule(movingJob, Entities.Query(_position), 64);

        Assert.True(job.IsDone);
    }

    [Fact]
    public void EntitiesDontChangeWhileAJobRunsOnThem()
    {
        _ = Entities.Create(_position, default(TestPosition), _speed, default(TestSpeed));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = Entities.Schedule(blockingJob, Entities.Query(_position), 1);

        var created = Entities.Create();
        Volatile.Write(ref *isReleased, 1);
        job.Wait();

        Assert.True(created.IsNone);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("while a job ran on them", StringComparison.Ordinal));
    }

    [Fact]
    public void AComponentAnEntityDoesntHaveIsAProblem()
    {
        var entity = Entities.Create(_speed, default(TestSpeed));

        Assert.True(System.Runtime.CompilerServices.Unsafe.IsNullRef(ref Entities.Get(entity, _position)));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("doesn't have", StringComparison.Ordinal));
    }

    private List<int> GetSpeeds(in EntityQuery query)
    {
        var speeds = new List<int>();
        foreach (var table in Entities.GetTables(query))
        {
            foreach (var speed in table.GetSpan(_speed))
            {
                speeds.Add(speed.Value);
            }
        }

        return speeds;
    }
}
