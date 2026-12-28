// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryThreadStackTests : IDisposable
{
    private readonly TestMemory _memory;

    public MemoryThreadStackTests()
    {
        FailedChecks.Capture();
        var options = new MemoryOptions { Size = null };
        _memory = TestMemory.Use(options);
    }

    public void Dispose()
    {
        _memory.Dispose();
        FailedChecks.Release();
    }

    [Fact]
    public void GivenAnArrayOnAThreadsStack_WhenTheThreadMakesAnother_ThenBothAreOnTheSameStack()
    {
        var under = Memory.Stack.CreateArrayBounded<int>(1);

        var above = Memory.Stack.CreateArrayBounded<int>(1);

        under.Destroy();
        Assert.True(under.IsAlive);
        Assert.Contains("before the array above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        above.Destroy();
        under.Destroy();
        Assert.False(under.IsAlive);
    }

    [Fact]
    public void GivenTwoThreadsWithAnArrayEach_WhenBothArraysAreFilled_ThenEachKeepsItsOwnItems()
    {
        const int count = 100_000;
        var items = Memory.Stack.CreateArrayBounded<int>(count);
        var isOtherFilled = 0;
        var isFilled = 0;
        var isOtherRight = false;
        var other = TestThreads.Start(1, _ =>
        {
            var others = Memory.Stack.CreateArrayBounded<int>(count);
            Fill(others, 2);
            Volatile.Write(ref isOtherFilled, 1);
            TestThreads.WaitFor(ref isFilled, 1);
            isOtherRight = others.Count == count && !others.AsSpan().ContainsAnyExcept(2);
            others.Destroy();
        });
        TestThreads.WaitFor(ref isOtherFilled, 1);

        Fill(items, 1);
        Volatile.Write(ref isFilled, 1);
        TestThreads.Join(other);

        Assert.True(isOtherRight);
        Assert.False(items.AsSpan().ContainsAnyExcept(1));
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadsStackThatWasUsed_WhenItIsUsedAgain_ThenNothingIsAllocated()
    {
        Memory.Stack.CreateArrayBounded<int>(1).Destroy();
        var before = Memory.GeneralBudget.Allocated;
        var countBefore = MemoryThreadFunctions.FindAllocations().Count;

        for (var i = 0; i < 1_000; i++)
        {
            var items = Memory.Stack.CreateArrayBounded<int>(100);
            Fill(items, i);
            items.Destroy();
        }

        Assert.Equal(countBefore, MemoryThreadFunctions.FindAllocations().Count);
        Assert.Equal(before, Memory.GeneralBudget.Allocated);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadsStack_WhenItIsDestroyed_ThenTheThreadGetsAnother()
    {
        var stack = Memory.Stack;
        var destroyed = stack.CreateArrayBounded<int>(1);

        stack.Destroy();

        Assert.False(stack.IsAlive);
        Assert.False(destroyed.IsAlive);
        var items = Memory.Stack.CreateArrayBounded<int>(1);
        Assert.True(items.Add(1));
        items.Destroy();
        Memory.Stack.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadThatDestroyedEachStackItGot_WhenMemoryShutsDown_ThenItIsNotAProblem()
    {
        Memory.Stack.Destroy();
        _ = Memory.Stack.CreateArrayBounded<int>(1);
        Memory.Stack.Destroy();

        Memory.Shutdown();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenTwoThreadsThatUsedTheirStacks_WhenMemoryShutsDown_ThenBothStacksAreDestroyed()
    {
        var other = TestThreads.Start(1, static _ => Memory.Stack.CreateArrayBounded<int>(1).Destroy());
        TestThreads.Join(other);
        var stack = Memory.Stack;
        stack.CreateArrayBounded<int>(1).Destroy();

        Memory.Shutdown();

        Assert.False(stack.IsAlive);
        Assert.False(Memory.Stack.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadsStackFromAnEarlierMemory_WhenMemoryStartsAgain_ThenTheThreadGetsAnother()
    {
        var stack = Memory.Stack;
        stack.CreateArrayBounded<int>(1).Destroy();
        Memory.Shutdown();
        Assert.False(Memory.Stack.IsAlive);

        TestMemory.InitializeShared();

        var items = Memory.Stack.CreateArrayBounded<int>(1);
        Assert.True(items.Add(1));
        Assert.False(stack.IsAlive);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayLeftOnAThreadsStack_WhenMemoryShutsDown_ThenTheProblemSaysWhereItWasMade()
    {
        var items = Memory.Stack.CreateArrayBounded<int>(1);

        Memory.Shutdown();

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains("left on a thread's Memory.Stack, from ", message, StringComparison.Ordinal);
        Assert.Contains("MemoryThreadStackTests.cs:", message, StringComparison.Ordinal);
        Assert.False(items.IsAlive);
    }

    [Fact]
    public void GivenNoRoomForAnotherThread_WhenOneAsksForItsStack_ThenItIsAProblemAndItGetsNone()
    {
        ref var state = ref MemoryRegistryFunctions.GetState();
        var threadCount = state.ThreadCount;
        state.ThreadCount = MemoryState.MaximumThreadCount;
        var isAlive = true;

        var other = TestThreads.Start(1, _ => isAlive = Memory.Stack.IsAlive);
        TestThreads.Join(other);

        state.ThreadCount = threadCount;
        Assert.False(isAlive);
        Assert.Contains("knows 256 threads at most", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    private static void Fill(ArrayBounded<int> items, int value)
    {
        while (items.Count < items.Capacity)
        {
            _ = items.Add(value);
        }
    }
}
