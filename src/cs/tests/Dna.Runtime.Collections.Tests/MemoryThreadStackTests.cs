// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;
using System.Runtime.Loader;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryThreadStackTests : IDisposable
{
    private readonly TestMemory _memory;

    private delegate void EndCheck(ReadOnlySpan<byte> system);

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
        var under = Memory.Stack.CreateArrayDynamic<int>();

        var above = Memory.Stack.CreateArrayDynamic<int>();

        Assert.False(under.Add(1));
        Assert.True(above.Add(2));
        above.Destroy();
        Assert.True(under.Add(3));
        Assert.Equal([3], under.AsSpan().ToArray());
        Assert.Contains("while there's another array above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        under.Destroy();
    }

    [Fact]
    public void GivenTwoThreadsWithAnArrayEach_WhenBothArraysGrow_ThenEachKeepsItsOwnItems()
    {
        const int count = 100_000;
        var cancellation = TestContext.Current.CancellationToken;
        var items = Memory.Stack.CreateArrayDynamic<int>();
        using var isMade = new ManualResetEventSlim();
        using var isGrown = new ManualResetEventSlim();
        var isOtherRight = false;
        var other = new System.Threading.Thread(() =>
        {
            var others = Memory.Stack.CreateArrayDynamic<int>();
            others.AddMany(count).Fill(2);
            isMade.Set();
            isGrown.Wait(cancellation);
            isOtherRight = others.Add(2) && others.Count == count + 1 && !others.AsSpan().ContainsAnyExcept(2);
            others.Destroy();
        });
        other.Start();
        isMade.Wait(cancellation);

        items.AddMany(count).Fill(1);
        isGrown.Set();
        other.Join();

        Assert.True(isOtherRight);
        Assert.False(items.AsSpan().ContainsAnyExcept(1));
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadsStackThatWasUsed_WhenItIsUsedAgain_ThenNothingIsAllocated()
    {
        Memory.Stack.CreateArrayDynamic<int>().Destroy();
        var before = Memory.GeneralBudget.Allocated;
        var countBefore = MemoryThreadFunctions.FindAllocations().Count;

        for (var i = 0; i < 1_000; i++)
        {
            var items = Memory.Stack.CreateArrayDynamic<int>();
            Assert.Equal(100, items.AddMany(100).Length);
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
        var destroyed = stack.CreateArrayDynamic<int>();

        stack.Destroy();

        Assert.False(stack.IsAlive);
        Assert.False(destroyed.IsAlive);
        var items = Memory.Stack.CreateArrayDynamic<int>();
        Assert.True(items.Add(1));
        items.Destroy();
        Memory.Stack.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadThatDestroyedEachStackItGot_WhenMemoryShutsDown_ThenItIsNotAProblem()
    {
        Memory.Stack.Destroy();
        _ = Memory.Stack.CreateArrayDynamic<int>();
        Memory.Stack.Destroy();

        Memory.Shutdown();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadsStack_WhenAnotherCopyOfTheLibraryAsksForIt_ThenItIsTheSameStack()
    {
        var stack = Memory.Stack;

        var others = GetStack(LoadAnotherCopy());

        Assert.True(IsAlive(others));
        stack.Destroy();
        Assert.False(IsAlive(others));
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayOnAThreadsStack_WhenASystemInAnotherCopyOfTheLibraryUsesTheStack_ThenItIsNotAProblem()
    {
        var items = Memory.Stack.CreateArrayDynamic<int>();
        var copy = LoadAnotherCopy();

        var check = copy.GetType(typeof(MemoryStackCheck).FullName!)!.GetMethod(nameof(MemoryStackCheck.Begin))!.Invoke(null, null)!;
        var end = check.GetType().GetMethod(nameof(MemoryStackCheck.End))!.CreateDelegate<EndCheck>(check);
        Assert.True(IsAlive(GetStack(copy)));
        end("AnotherSystem"u8);

        Assert.Empty(FailedChecks.Messages);
        items.Destroy();
    }

    [Fact]
    public void GivenTwoThreadsThatUsedTheirStacks_WhenMemoryShutsDown_ThenBothStacksAreDestroyed()
    {
        var other = new System.Threading.Thread(static () => Memory.Stack.CreateArrayDynamic<int>().Destroy());
        other.Start();
        other.Join();
        var stack = Memory.Stack;
        stack.CreateArrayDynamic<int>().Destroy();

        Memory.Shutdown();

        Assert.False(stack.IsAlive);
        Assert.False(Memory.Stack.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAThreadsStackFromAnEarlierMemory_WhenMemoryStartsAgain_ThenTheThreadGetsAnother()
    {
        var stack = Memory.Stack;
        stack.CreateArrayDynamic<int>().Destroy();
        Memory.Shutdown();
        Assert.False(Memory.Stack.IsAlive);

        TestMemory.InitializeShared();

        var items = Memory.Stack.CreateArrayDynamic<int>();
        Assert.True(items.Add(1));
        Assert.False(stack.IsAlive);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayLeftOnAThreadsStack_WhenMemoryShutsDown_ThenTheProblemSaysWhereItWasMade()
    {
        var items = Memory.Stack.CreateArrayDynamic<int>();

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

        var other = new System.Threading.Thread(() => isAlive = Memory.Stack.IsAlive);
        other.Start();
        other.Join();

        state.ThreadCount = threadCount;
        Assert.False(isAlive);
        Assert.Contains("knows 256 threads at most", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    private static Assembly LoadAnotherCopy()
    {
        var copy = new AssemblyLoadContext("Another copy").LoadFromAssemblyPath(typeof(Memory).Assembly.Location);
        var attach = copy.GetType(typeof(Memory).FullName!)!.GetMethod(nameof(Memory.AttachSharedRegistry), BindingFlags.Static | BindingFlags.NonPublic)!;
        _ = attach.Invoke(null, [Memory.SharedRegistryAddress]);
        return copy;
    }

    private static object GetStack(Assembly copy)
    {
        return copy.GetType(typeof(Memory).FullName!)!.GetProperty(nameof(Memory.Stack))!.GetValue(null)!;
    }

    private static bool IsAlive(object stack)
    {
        return (bool)stack.GetType().GetProperty(nameof(MemoryStack.IsAlive))!.GetValue(stack)!;
    }
}
