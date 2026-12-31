// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ParallelSystemTests : IDisposable
{
    private readonly World _world;

    public ParallelSystemTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(3).IsError);
        _world = World.Create("Parallel"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(0, 1, 10_000)]
    [InlineData(3, 1, 10_000)]
    [InlineData(0, -1, 1)]
    [InlineData(3, -1, 1)]
    public void GivenAnyNumberOfWorkers_WhenEachRowSetsItsComponentAndRemovesItsNeighbors_ThenTheLastChangeWins(
        int workerThreadCount,
        int rowsToNeighbor,
        int expectedCount)
    {
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(workerThreadCount).IsError);
        for (var index = 0; index < 10_000; index++)
        {
            _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        }

        _world.AddSystem(new NeighborRemovingSystem { RowsToNeighbor = rowsToNeighbor }, _world.Query<TestSpeed>());

        _world.Progress();

        Assert.Empty(LogMessages.Messages);
        var speeds = _world.Query<TestSpeed>();
        Assert.Equal(expectedCount, speeds.Count);
        foreach (var table in speeds)
        {
            foreach (var speed in table.GetSpan<TestSpeed>())
            {
                Assert.Equal(2, speed.Value);
            }
        }
    }

    [Fact]
    public void GivenManyEntitiesWithAComponent_WhenAParallelSystemRemovesItAndSetsItOnHalf_ThenThatHalfHasIt()
    {
        const int entityCount = 10_000;
        for (var value = 0; value < entityCount; value++)
        {
            _ = _world.CreateEntity().Set(new TestSpeed { Value = value }).Add<TestSleeping>();
        }

        _world.AddSystem(default(SecondThoughtParallelSystem), _world.Query<TestSpeed>(), SystemPhase.OnUpdate);

        _world.Progress();

        Assert.Empty(LogMessages.Messages);
        var speeds = _world.Query<TestSpeed>();
        Assert.Equal(entityCount / 2, speeds.Count);
        Assert.Equal(entityCount / 2, _world.Query<TestSpeed>().With<TestSleeping>().Count);
        Assert.Equal(entityCount / 2, _world.Query<TestSleeping>().Count);
        foreach (var table in speeds)
        {
            foreach (var speed in table.GetSpan<TestSpeed>())
            {
                Assert.Equal(1, speed.Value % 2);
            }
        }
    }

    [Fact]
    public void GivenAParallelSystem_WhenItRuns_ThenItRunsOnEveryRowOfEveryTableOfItsQuery()
    {
        var entities = CreateMoving(3000);
        _world.AddSystem(new MovingSystem { Extra = 1 }, _world.Query<TestPosition, TestSpeed>());

        _world.Progress();
        _world.Progress();

        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(2 * ((i % 7) + 2), entities[i].Get<TestPosition>().X);
        }
    }

    [Fact]
    public void GivenAParallelSystemInALaterPhase_WhenTheWorldProgresses_ThenItRunsAfterTheSystemsBeforeIt()
    {
        var entities = CreateMoving(1000);
        _world.AddSystem(
            default(MovingSystem),
            _world.Query<TestPosition, TestSpeed>(),
            SystemPhase.PostUpdate);
        _world.AddSystem(default(SpeedingSystem), SystemPhase.OnUpdate);

        _world.Progress();

        Assert.Equal(SystemPhase.OnUpdate, _world.GetSystemPhase(0));
        Assert.Equal(SystemPhase.PostUpdate, _world.GetSystemPhase(1));
        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal((i % 7) + 11, entities[i].Get<TestPosition>().X);
        }
    }

    [Fact]
    public void GivenAParallelSystemThatChangesEntities_WhenItRuns_ThenEachChangeIsMade()
    {
        var entities = new Entity[900];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = _world.CreateEntity().Set(new TestSpeed { Value = i });
        }

        _world.AddSystem(default(ChangingParallelSystem), _world.Query<TestSpeed>());

        _world.Progress();

        Assert.Equal(600, _world.Count);
        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(i % 3 != 0, entities[i].IsAlive);
            Assert.Equal(i % 3 == 1, entities[i].IsAlive && entities[i].Has<TestSleeping>());
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenSmallTables_WhenAParallelSystemChangesTheirEntities_ThenEachChangeIsMade()
    {
        var entities = CreateMoving(20);
        _world.AddSystem(default(TogglingParallelSystem), _world.Query<TestPosition, TestSpeed>());

        _world.Progress();

        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(i % 2 != 0, entities[i].Has<TestSleeping>());
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAParallelSystemIsAdded_ThenItIsNamedAsOtherSystemsAre()
    {
        _world.AddSystem(default(MovingSystem), _world.Query<TestPosition>());

        Assert.Equal(1, _world.SystemCount);
        Assert.Equal("MovingSystem", Encoding.UTF8.GetString(_world.GetSystemName(0).AsUtf8()));
    }

    [Fact]
    public void GivenAParallelSystemWithNoRows_WhenItRuns_ThenItDoesNothing()
    {
        _world.AddSystem(default(MovingSystem), _world.Query<TestPosition, TestSpeed>());

        _world.Progress();

        Assert.Equal(0, _world.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAParallelSystemForEverySecondProgress_WhenTheWorldProgressesThreeTimes_ThenItRunsOnce()
    {
        var entities = CreateMoving(1000);
        _world.AddSystem(default(SecondProgressMovingSystem), _world.Query<TestPosition, TestSpeed>());

        _world.Progress();
        _world.Progress();
        _world.Progress();

        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal((i % 7) + 1, entities[i].Get<TestPosition>().X);
        }
    }

    [Fact]
    public void WhenAParallelSystemIsAddedWithAQueryOfAnotherWorld_ThenItIsAProblem()
    {
        var other = World.Create("Other"u8);

        _world.AddSystem(default(MovingSystem), other.Query<TestPosition>());

        Assert.Equal(0, _world.SystemCount);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("another world", StringComparison.Ordinal));
        other.Destroy();
    }

    [Fact]
    public void GivenAParallelSystemThatRan_WhenItRunsAgain_ThenNoGarbageIsMade()
    {
        _ = CreateMoving(3000);
        _world.AddSystem(default(MovingSystem), _world.Query<TestPosition, TestSpeed>());
        _world.Progress();

        var before = GC.GetAllocatedBytesForCurrentThread();
        _world.Progress();
        _world.Progress();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void GivenAParallelSystemThatRan_WhenItRunsAgain_ThenNothingIsAllocated()
    {
        _ = CreateMoving(3000);
        _world.AddSystem(default(MovingSystem), _world.Query<TestPosition, TestSpeed>());
        _world.Progress();

        var before = CountAllocations();
        _world.Progress();
        _world.Progress();

        Assert.Equal(before, CountAllocations());
    }

    [Fact]
    public void GivenAParallelSystemThatChangedEntities_WhenItChangesThemAgain_ThenNothingIsAllocated()
    {
        var entities = CreateMoving(3000);
        _world.AddSystem(default(TogglingParallelSystem), _world.Query<TestPosition, TestSpeed>());
        _world.Progress();
        _world.Progress();

        var before = CountAllocations();
        _world.Progress();

        Assert.Equal(before, CountAllocations());
        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(i % 2 != 0, entities[i].Has<TestSleeping>());
        }

        Assert.Empty(LogMessages.Messages);
    }

    private static long CountAllocations()
    {
        var statistics = new MemoryAllocatorStatistics[Memory.AllocatorCount];
        var count = Memory.GetStatistics(statistics);
        return statistics.Take(count).Single(static allocator => allocator.Name == new StringInline("Parallel"u8)).AllocationCount;
    }

    private Entity[] CreateMoving(int count)
    {
        var entities = new Entity[count];
        for (var i = 0; i < count; i++)
        {
            var entity = _world.CreateEntity().Set(default(TestPosition)).Set(new TestSpeed { Value = (i % 7) + 1 });
            entities[i] = i % 2 == 0 ? entity.Add<TestSleeping>() : entity;
        }

        return entities;
    }
}
