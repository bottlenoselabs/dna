// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class SystemStackTests : IDisposable
{
    private const int EntityCount = 3000;
    private const int EntitiesOfTwoBatches = 512;

    private readonly TestMemory _memory;
    private World _world;

    public SystemStackTests()
    {
        LogMessages.Capture();
        var options = new MemoryOptions { Size = null };
        _memory = TestMemory.Use(options);
    }

    public void Dispose()
    {
        _world.Destroy();
        Jobs.Shutdown();
        _memory.Dispose();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void GivenAnyNumberOfWorkers_WhenAParallelSystemUsesTheStack_ThenEveryRowIsRight(int workerCount)
    {
        CreateWorld(workerCount);
        var entities = CreateMoving(EntityCount);
        _world.AddSystem(default(SortingParallelSystem), _world.Query<TestPosition, TestSpeed>());
        var items = Memory.LocalStack.CreateArrayBounded<int>(20);

        for (var i = 0; i < items.Capacity; i++)
        {
            _world.Progress();
            Assert.True(items.Add(i));
        }

        for (var i = 0; i < entities.Length; i++)
        {
            var speed = entities[i].Get<TestSpeed>().Value;
            Assert.Equal(speed < 4 ? -speed : speed, entities[i].Get<TestPosition>().X);
        }

        Assert.Equal(items.Capacity, items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            Assert.Equal(i, items[i]);
        }

        items.Destroy();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAParallelSystemOnTwoThreads_WhenBothUseTheirStacksAtOnce_ThenEachHasItsOwnItems()
    {
        var arrivedCount = 0;
        var threadIds = stackalloc ulong[MeetingParallelSystem.BatchCount];
        CreateWorld(1);
        var entities = AddMeetingSystem(&arrivedCount, threadIds, leavesItsArray: false);

        _world.Progress();

        unsafe
        {
            Assert.NotEqual(threadIds[0], threadIds[1]);
        }

        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(i, entities[i].Get<TestPosition>().X);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAParallelSystemThatLeavesAnArrayOnAWorkersStack_WhenItRunsTwice_ThenItIsAProblem()
    {
        var arrivedCount = 0;
        var threadIds = stackalloc ulong[MeetingParallelSystem.BatchCount];
        CreateWorld(1);
        _ = AddMeetingSystem(&arrivedCount, threadIds, leavesItsArray: true);

        _world.Progress();
        _world.Progress();

        Assert.InRange(LogMessages.Messages.Count, 3, 4);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("The system 'MeetingParallelSystem' left something on Memory.LocalStack, from ", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenArraysLeftOnTheStacksOfTwoThreads_WhenMemoryShutsDown_ThenItIsAProblemForEachThread()
    {
        var arrivedCount = 0;
        var threadIds = stackalloc ulong[MeetingParallelSystem.BatchCount];
        CreateWorld(1);
        _ = AddMeetingSystem(&arrivedCount, threadIds, leavesItsArray: true);
        _world.Progress();
        _world.Progress();
        LogMessages.Clear();
        _world.Destroy();
        Jobs.Shutdown();

        Memory.Shutdown();

        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("left on a thread's Memory.LocalStack, from ", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenASystemThatLeavesAMapOnTheStack_WhenItRuns_ThenTheProblemSaysWhereTheMapWasMade()
    {
        CreateWorld(0);
        _world.AddSystem(default(LeavingMapSystem));

        _world.Progress();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The system 'LeavingMapSystem' left something on Memory.LocalStack, from ", message, StringComparison.Ordinal);
        Assert.Contains("LeavingMapSystem.cs:10", message, StringComparison.Ordinal);
        Memory.LocalStack.Destroy();
    }

    [Fact]
    public void GivenASystemThatLeavesAnArrayOnTheStack_WhenItRuns_ThenTheProblemSaysWhereTheArrayWasMade()
    {
        CreateWorld(0);
        _world.AddSystem(default(LeavingSystem));

        _world.Progress();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The system 'LeavingSystem' left something on Memory.LocalStack, from ", message, StringComparison.Ordinal);
        Assert.Contains("LeavingSystem.cs:10", message, StringComparison.Ordinal);
        Memory.LocalStack.Destroy();
    }

    [Fact]
    public void GivenAParallelSystemThatLeavesAnArrayOnTheStack_WhenItRuns_ThenItIsAProblem()
    {
        CreateWorld(0);
        _ = _world.CreateEntity().Set(default(TestSpeed));
        _world.AddSystem(default(LeavingParallelSystem), _world.Query<TestSpeed>());

        _world.Progress();

        Assert.Contains("The system 'LeavingParallelSystem' left something on Memory.LocalStack", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Memory.LocalStack.Destroy();
    }

    [Fact]
    public void GivenASystemThatReplacesTheArrayItLeft_WhenItRunsThreeTimes_ThenItIsAProblemEachTime()
    {
        const int progressCount = 3;
        CreateWorld(0);
        _world.AddSystem(default(ReplacingSystem));

        for (var i = 0; i < progressCount; i++)
        {
            _world.Progress();
        }

        Assert.Equal(progressCount, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("The system 'ReplacingSystem' left something on Memory.LocalStack", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenASystemThatDestroysAnEmptyStack_WhenItRuns_ThenItIsNotAProblem()
    {
        CreateWorld(0);
        _world.AddSystem(default(StackDestroyingSystem));

        _world.Progress();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASystemThatDestroysAnArrayItDidNotMake_WhenItRuns_ThenItIsAProblem()
    {
        CreateWorld(0);
        _world.AddSystem(default(StackDestroyingSystem));
        _world.Progress();
        var items = Memory.LocalStack.CreateArrayBounded<int>(1);

        _world.Progress();

        Assert.Contains("The system 'StackDestroyingSystem' destroyed something on Memory.LocalStack that it didn't make", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(items.IsAlive);
    }

    private void CreateWorld(int workerCount)
    {
        Assert.False(Jobs.Initialize(workerCount).IsError);
        _world = World.Create("Stacks"u8);
    }

    private Entity[] CreateMoving(int count)
    {
        var entities = new Entity[count];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = _world.CreateEntity().Set(default(TestPosition)).Set(new TestSpeed { Value = (i % 7) + 1 });
        }

        return entities;
    }

    private Entity[] AddMeetingSystem(
        int* arrivedCount,
        ulong* threadIds,
        bool leavesItsArray)
    {
        var entities = CreateMoving(EntitiesOfTwoBatches);
        var system = new MeetingParallelSystem
        {
            ArrivedCount = arrivedCount,
            ThreadIds = threadIds,
            LeavesItsArray = leavesItsArray
        };
        _world.AddSystem(system, _world.Query<TestPosition>());
        return entities;
    }
}
