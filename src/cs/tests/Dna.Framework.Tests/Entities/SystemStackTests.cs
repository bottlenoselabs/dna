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
    public void EachThreadOfAParallelSystemHasAStack(int workerCount)
    {
        CreateWorld(workerCount);
        var entities = CreateMoving(EntityCount);
        _world.AddSystem(default(SortingParallelSystem), _world.Query<TestPosition, TestSpeed>());
        var items = ArrayDynamic.Create<int>(Memory.Stack);
        Assert.True(items.Add(1));

        for (var i = 0; i < 20; i++)
        {
            _world.Progress();
            Assert.True(items.Add(2));
        }

        for (var i = 0; i < entities.Length; i++)
        {
            var speed = entities[i].Get<TestSpeed>().Value;
            Assert.Equal(speed < 4 ? -speed : speed, entities[i].Get<TestPosition>().X);
        }

        items.Destroy();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public unsafe void TwoThreadsOfAParallelSystemEachHaveAStack()
    {
        var arrivedCount = 0;
        var threadIds = stackalloc ulong[MeetingParallelSystem.BatchCount];
        CreateWorld(1);
        var entities = CreateMoving(EntitiesOfTwoBatches);
        var system = new MeetingParallelSystem
        {
            ArrivedCount = &arrivedCount,
            ThreadIds = threadIds
        };
        _world.AddSystem(system, _world.Query<TestPosition>());

        _world.Progress();

        Assert.NotEqual(threadIds[0], threadIds[1]);
        Assert.Equal(Enumerable.Range(0, entities.Length), entities.Select(static entity => entity.Get<TestPosition>().X));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public unsafe void AnArrayThatAWorkerLeavesOnItsStackIsAProblem()
    {
        var arrivedCount = 0;
        var threadIds = stackalloc ulong[MeetingParallelSystem.BatchCount];
        CreateWorld(1);
        _ = CreateMoving(EntitiesOfTwoBatches);
        var system = new MeetingParallelSystem
        {
            ArrivedCount = &arrivedCount,
            ThreadIds = threadIds,
            LeavesItsArray = true
        };
        _world.AddSystem(system, _world.Query<TestPosition>());

        _world.Progress();
        _world.Progress();

        Assert.InRange(LogMessages.Messages.Count, 3, 4);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("The system 'MeetingParallelSystem' left an array on Memory.Stack, from ", message, StringComparison.Ordinal));
        LogMessages.Messages.Clear();
        _world.Destroy();
        Jobs.Shutdown();
        Memory.Shutdown();
        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("left on a thread's Memory.Stack, from ", message, StringComparison.Ordinal));
    }

    [Fact]
    public void ASystemThatLeavesAnArrayOnTheStackIsAProblem()
    {
        CreateWorld(0);
        _world.AddSystem(default(LeavingSystem));

        _world.Progress();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("The system 'LeavingSystem' left an array on Memory.Stack, from ", message, StringComparison.Ordinal);
        Assert.Contains("LeavingSystem.cs:10", message, StringComparison.Ordinal);
        Memory.Stack.Destroy();
    }

    [Fact]
    public void AParallelSystemThatLeavesAnArrayOnTheStackIsAProblem()
    {
        CreateWorld(0);
        _ = _world.CreateEntity().Set(default(TestSpeed));
        _world.AddSystem(default(LeavingParallelSystem), _world.Query<TestSpeed>());

        _world.Progress();

        Assert.Contains("The system 'LeavingParallelSystem' left an array on Memory.Stack", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Memory.Stack.Destroy();
    }

    [Fact]
    public void ASystemThatReplacesTheArrayItLeftIsAProblemEachTime()
    {
        const int progressCount = 3;
        CreateWorld(0);
        _world.AddSystem(default(ReplacingSystem));

        for (var i = 0; i < progressCount; i++)
        {
            _world.Progress();
        }

        Assert.Equal(progressCount, LogMessages.Messages.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("The system 'ReplacingSystem' left an array on Memory.Stack", message, StringComparison.Ordinal));
    }

    [Fact]
    public void ASystemThatDestroysAnArrayItDidntMakeIsAProblem()
    {
        CreateWorld(0);
        _world.AddSystem(default(StackDestroyingSystem));
        _world.Progress();
        Assert.Empty(LogMessages.Messages);
        var items = ArrayDynamic.Create<int>(Memory.Stack);

        _world.Progress();

        Assert.Contains("The system 'StackDestroyingSystem' destroyed an array on Memory.Stack that it didn't make", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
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
}
