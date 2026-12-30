// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class WorldCopyTests : IDisposable
{
    private const int EntityCount = 100;

    private readonly World _world;
    private readonly WorldCopy _copy;

    public WorldCopyTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(3).IsError);
        _world = World.Create("Copied"u8);
        _copy = WorldCopy.Create(Memory.Allocator);
    }

    public void Dispose()
    {
        _copy.Destroy();
        _world.Destroy();
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("never given back", StringComparison.Ordinal));
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenARestoredWorldIsPlayedAgain_ThenEachProgressHasTheSameHash()
    {
        const int progressCount = 20;
        var hashes = new ulong[progressCount];
        Fill();
        PlayAndHash(5);
        _world.Save(_copy);
        for (var i = 0; i < progressCount; i++)
        {
            hashes[i] = PlayAndHash(i);
        }

        _world.Restore(_copy);

        for (var i = 0; i < progressCount; i++)
        {
            Assert.Equal(hashes[i], PlayAndHash(i));
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAWorldIsRestored_ThenItsEntitiesAreThoseThatWereSaved()
    {
        var kept = _world.CreateEntity().Set(new TestPosition { X = 1 });
        var destroyed = _world.CreateEntity().Set(new TestPosition { X = 2 });
        _world.Save(_copy);
        destroyed.Destroy();
        var added = _world.CreateEntity().Set(new TestPosition { X = 3 });
        var last = _world.CreateEntity();
        kept.Get<TestPosition>().X = 4;

        _world.Restore(_copy);

        Assert.Equal(2, _world.Count);
        Assert.Equal(1, kept.Get<TestPosition>().X);
        Assert.Equal(2, destroyed.Get<TestPosition>().X);
        Assert.False(added.IsAlive);
        Assert.False(last.IsAlive);
        Assert.Equal(last, _world.CreateEntity());
    }

    [Fact]
    public void GivenATableMadeAfterACopy_WhenTheWorldIsRestored_ThenTablesAreMadeInTheSameOrderAsWithoutIt()
    {
        var both = _world.Query<TestPosition>();
        var entity = _world.CreateEntity().Set(new TestPosition { X = 1 });
        _world.Save(_copy);
        _ = entity.Add<TestSleeping>().Add<TestMarker>();
        var tableCount = _world.TableCount;

        _world.Restore(_copy);
        _ = _world.CreateEntity().Add<TestMarker>().Set(new TestPosition { X = 2 });
        _ = _world.CreateEntity().Add<TestSleeping>().Set(new TestPosition { X = 3 });

        Assert.True(_world.TableCount > tableCount);
        Assert.Equal([1, 2, 3], ReadPositions(both));
        Assert.Equal(3, both.Count);
    }

    [Fact]
    public void GivenAnOlderAndANewerCopy_WhenTheWorldGoesBackAndThenForward_ThenItIsAsInTheNewerCopy()
    {
        var newer = WorldCopy.Create(Memory.Allocator);
        Fill();
        _world.Save(_copy);
        _ = _world.CreateEntity().Add<TestMarker>().Set(new TestSpeed { Value = 7 });
        _ = PlayAndHash(1);
        _world.Save(newer);
        var hash = _world.GetStateHash();
        var count = _world.TableCount;

        _world.Restore(_copy);
        _ = _world.CreateEntity().Set(new TestShown { Count = 3 });
        _world.Restore(newer);

        Assert.Equal(hash, _world.GetStateHash());
        Assert.Equal(count, _world.TableCount);
        newer.Destroy();
    }

    [Fact]
    public void GivenANewerCopyWithOtherTables_WhenTheWorldGoesBackAndThenForward_ThenEntitiesHaveTheirComponents()
    {
        var newer = WorldCopy.Create(Memory.Allocator);
        _world.Save(_copy);
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 7 });
        _world.Save(newer);

        _world.Restore(_copy);
        _ = _world.CreateEntity().Set(new TestShown { Count = 3 });
        _world.Restore(newer);

        Assert.Equal(7, entity.Get<TestSpeed>().Value);
        Assert.False(entity.Has<TestShown>());
        newer.Destroy();
    }

    [Fact]
    public void WhenAWorldIsRestoredInALoopOverItsEntities_ThenACheckFails()
    {
        _ = _world.CreateEntity().Set(new TestPosition { X = 1 });
        _world.Save(_copy);

        foreach (var table in _world.Query<TestPosition>())
        {
            _world.Restore(_copy);
        }

        Assert.Contains("while the loop went through it", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenATableGrewAfterACopy_ThenItsRowsAreRestored()
    {
        _ = _world.CreateEntity().Set(new TestPosition { X = 1 });
        _world.Save(_copy);
        for (var i = 0; i < EntityCount; i++)
        {
            _ = _world.CreateEntity().Set(new TestPosition { X = i });
        }

        _world.Restore(_copy);

        Assert.Equal([1], ReadPositions(_world.Query<TestPosition>()));
    }

    [Fact]
    public void WhenEntitiesWithRelationshipsAreRestored_ThenDestroyingATargetDestroysItsChildren()
    {
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity().Add<ChildOf>(parent);
        _world.Save(_copy);
        parent.Destroy();

        _world.Restore(_copy);

        Assert.Equal(parent, child.GetTarget<ChildOf>());
        parent.Destroy();
        Assert.False(child.IsAlive);
    }

    [Fact]
    public void WhenComponentsAreRestored_ThenTheirMarkedFieldsAreToo()
    {
        var entity = _world.CreateEntity().Set(new TestState { Shown = 1 });
        _world.Save(_copy);
        entity.Get<TestState>().Shown = 2;

        _world.Restore(_copy);

        Assert.Equal(1, entity.Get<TestState>().Shown);
    }

    [Fact]
    public void WhenSingletonsAreRestored_ThenWhatIsMarkedStaysAsItIs()
    {
        SetState(1);
        _world.Set(new TestShown { Count = 1 });
        _world.Save(_copy);
        SetState(2);
        _world.Set(new TestShown { Count = 2 });

        _world.Restore(_copy);

        Assert.Equal(1, _world.Get<TestState>().Count);
        Assert.Equal(2, _world.Get<TestState>().Shown);
        Assert.Equal(2, _world.Get<TestShown>().Count);
    }

    [Fact]
    public void WhenSingletonsWereSetAndRemovedAfterACopy_ThenTheWorldHasThoseThatWereSaved()
    {
        _world.Set(new TestPosition { X = 1 });
        _world.Save(_copy);
        Assert.True(_world.Remove<TestPosition>());
        _world.Set(new TestSpeed { Value = 1 });

        _world.Restore(_copy);

        Assert.Equal(1, _world.Get<TestPosition>().X);
        Assert.False(_world.Has<TestSpeed>());
    }

    [Fact]
    public void GivenASingletonWithAnEntity_WhenItIsRestored_ThenItHasTheSameEntity()
    {
        var entity = _world.CreateEntity();
        _world.Set(new TestTarget { Entity = entity });
        _world.Save(_copy);
        _world.Set(default(TestTarget));

        _world.Restore(_copy);

        Assert.Equal(entity, _world.Get<TestTarget>().Entity);
    }

    [Fact]
    public void WhenAWorldIsRestored_ThenASystemThatRunsLessOftenRunsInTheSameProgress()
    {
        _world.Set(default(TestRecord));
        _world.AddSystem(default(ThirdProgressSystem));
        _world.Progress();
        _world.Save(_copy);
        _world.Progress();
        _world.Restore(_copy);

        _world.Progress();

        Assert.Equal(0, _world.Get<TestRecord>().Runs);
        _world.Progress();
        Assert.Equal(1, _world.Get<TestRecord>().Runs);
    }

    [Fact]
    public void WhenAWorldIsSavedInTheSameCopyAgain_ThenTheLastSaveIsRestored()
    {
        Fill();
        _world.Save(_copy);
        var entity = _world.CreateEntity().Set(new TestPosition { X = 5 });
        _world.Save(_copy);
        entity.Destroy();

        _world.Restore(_copy);

        Assert.Equal(5, entity.Get<TestPosition>().X);
    }

    [Fact]
    public void WhenACopyIsAskedForItsWorld_ThenOnlyTheSavedOneIs()
    {
        var other = World.Create("Other"u8);
        Assert.False(_copy.IsOf(_world));

        _world.Save(_copy);

        Assert.True(_copy.IsOf(_world));
        Assert.False(_copy.IsOf(other));
        Assert.False(default(WorldCopy).IsOf(_world));
        other.Destroy();
        Assert.False(_copy.IsOf(other));
    }

    [Fact]
    public void WhenACopyOfAnotherWorldIsRestored_ThenACheckFails()
    {
        var other = World.Create("Other"u8);
        other.Save(_copy);
        var entity = _world.CreateEntity();

        _world.Restore(_copy);

        Assert.Contains("another world", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.True(entity.IsAlive);
        other.Destroy();
    }

    [Fact]
    public void WhenAnEmptyCopyIsRestored_ThenACheckFails()
    {
        _world.Restore(_copy);

        Assert.Contains("no world was saved", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASystemAddedAfterACopy_WhenTheWorldIsRestored_ThenACheckFails()
    {
        _world.Save(_copy);
        _world.AddSystem(new CountingSystem(1));

        _world.Restore(_copy);

        Assert.Contains("before a system was added", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenASystemSavesItsWorld_ThenACheckFails()
    {
        _world.AddSystem(new SavingSystem { Copy = _copy });

        _world.Progress();

        Assert.Contains("while its systems", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(_copy.IsOf(_world));
    }

    [Fact]
    public void WhenASystemRestoresItsWorld_ThenACheckFails()
    {
        _world.AddSystem(new RestoringSystem { Copy = _copy });
        _world.Save(_copy);

        _world.Progress();

        Assert.Contains("while its systems", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenASystemThatIsRunOnceSavesItsWorld_ThenACheckFails()
    {
        _world.Run(new SavingSystem { Copy = _copy });

        Assert.Contains("while its systems", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(_copy.IsOf(_world));
    }

    [Fact]
    public void GivenAJobThatRunsOnEntities_WhenTheWorldIsSaved_ThenACheckFails()
    {
        _ = _world.CreateEntity().Set(default(TestPosition));
        var isReleased = stackalloc int[1];
        var blockingJob = new BlockingEntityJob { IsReleased = isReleased };
        var job = _world.Schedule(blockingJob, _world.Query<TestPosition>(), 1);

        _world.Save(_copy);
        Volatile.Write(ref *isReleased, 1);
        job.Wait();

        Assert.Contains("while its systems or a job ran", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(_copy.IsOf(_world));
    }

    [Fact]
    public void WhenACopyIsDestroyedTwice_ThenNoCheckFails()
    {
        var copy = WorldCopy.Create(Memory.Allocator);
        copy.Destroy();

        copy.Destroy();
        default(WorldCopy).Destroy();

        Assert.False(copy.IsAlive);
        Assert.Empty(LogMessages.Messages);
    }

    private void Fill()
    {
        for (var i = 0; i < EntityCount; i++)
        {
            var entity = _world.CreateEntity().Set(new TestPosition { X = i }).Set(new TestSpeed { Value = i % 7 });
            if (i % 3 == 0)
            {
                _ = entity.Add<TestSleeping>();
            }
        }

        _world.Set(default(TestRecord));
        _world.AddSystem(default(ThirdProgressSystem));
        _world.AddSystem(new CountingSystem(1));
        _world.AddSystem(default(MovingSystem), _world.Query<TestPosition, TestSpeed>());
    }

    private void SetState(int value)
    {
        var state = new TestState
        {
            Count = value,
            Shown = value
        };
        _world.Set(state);
    }

    private ulong PlayAndHash(int progress)
    {
        _world.Progress();
        var added = _world.CreateEntity().Set(new TestPosition { X = progress });
        if (progress % 2 == 0)
        {
            _ = added.Set(new TestSpeed { Value = progress }).Add<TestMarker>();
        }

        FindEntity(progress * 5).Destroy();
        _ = FindEntity(progress * 3).Add<TestMarker>();
        return _world.GetStateHash();
    }

    private Entity FindEntity(int number)
    {
        var left = number;
        foreach (var table in _world.Query<TestPosition>())
        {
            var entities = table.GetEntities();
            if (left < entities.Length)
            {
                return entities[left];
            }

            left -= entities.Length;
        }

        return default;
    }

    private static int[] ReadPositions(EntityQuery query)
    {
        var positions = new List<int>();
        foreach (var table in query)
        {
            foreach (ref readonly var position in table.GetSpan<TestPosition>())
            {
                positions.Add(position.X);
            }
        }

        return [.. positions];
    }
}
