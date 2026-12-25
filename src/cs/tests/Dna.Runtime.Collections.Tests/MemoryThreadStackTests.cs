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
    public void TheArraysOfAThreadShareItsStack()
    {
        var under = ArrayDynamic.Create<int>(Memory.Stack);
        var above = ArrayDynamic.Create<int>(Memory.Stack);

        Assert.False(under.Add(1));
        Assert.True(above.Add(2));
        above.Destroy();
        Assert.True(under.Add(3));

        Assert.Equal([3], under.AsSpan().ToArray());
        Assert.Contains("while there's another array above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        under.Destroy();
    }

    [Fact]
    public void TwoThreadsGrowTheirArraysAtOnce()
    {
        const int count = 100_000;
        var cancellation = TestContext.Current.CancellationToken;
        var items = ArrayDynamic.Create<int>(Memory.Stack);
        using var isMade = new ManualResetEventSlim();
        using var isGrown = new ManualResetEventSlim();
        var isOtherRight = false;
        var other = new System.Threading.Thread(() =>
        {
            var others = ArrayDynamic.Create<int>(Memory.Stack);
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
    public void AnArrayOnAThreadsStackAllocatesNothing()
    {
        ArrayDynamic.Create<int>(Memory.Stack).Destroy();
        var before = Memory.GeneralBudget.Allocated;
        var countBefore = MemoryThreadFunctions.FindAllocations().Count;

        for (var i = 0; i < 1_000; i++)
        {
            var items = ArrayDynamic.Create<int>(Memory.Stack);
            Assert.Equal(100, items.AddMany(100).Length);
            items.Destroy();
        }

        Assert.Equal(countBefore, MemoryThreadFunctions.FindAllocations().Count);
        Assert.Equal(before, Memory.GeneralBudget.Allocated);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void AThreadThatDestroysItsStackGetsAnother()
    {
        var stack = Memory.Stack;
        var destroyed = ArrayDynamic.Create<int>(stack);

        stack.Destroy();

        Assert.False(stack.IsAlive);
        Assert.False(destroyed.IsAlive);
        var items = ArrayDynamic.Create<int>(Memory.Stack);
        Assert.True(items.Add(1));
        items.Destroy();
        Memory.Stack.Destroy();
        Memory.Shutdown();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void AnotherCopyOfTheLibraryFindsTheSameStack()
    {
        var stack = Memory.Stack;

        var others = GetStack(LoadAnotherCopy());

        Assert.True(IsAlive(others));
        stack.Destroy();
        Assert.False(IsAlive(others));
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void ACheckInAnotherCopyLeavesTheArraysFromBeforeAlone()
    {
        var items = ArrayDynamic.Create<int>(Memory.Stack);
        var copy = LoadAnotherCopy();
        var check = copy.GetType(typeof(MemoryStackCheck).FullName!)!.GetMethod(nameof(MemoryStackCheck.Begin))!.Invoke(null, null)!;
        var end = check.GetType().GetMethod(nameof(MemoryStackCheck.End))!.CreateDelegate<EndCheck>(check);

        Assert.True(IsAlive(GetStack(copy)));
        end("AnotherSystem"u8);

        Assert.Empty(FailedChecks.Messages);
        items.Destroy();
    }

    [Fact]
    public void TheMemoryEndsTheStackOfEachThread()
    {
        var other = new System.Threading.Thread(static () => ArrayDynamic.Create<int>(Memory.Stack).Destroy());
        other.Start();
        other.Join();
        var stack = Memory.Stack;
        ArrayDynamic.Create<int>(stack).Destroy();

        Memory.Shutdown();

        Assert.False(stack.IsAlive);
        Assert.False(Memory.Stack.IsAlive);
        Assert.Empty(FailedChecks.Messages);
        TestMemory.InitializeShared();
        var items = ArrayDynamic.Create<int>(Memory.Stack);
        Assert.True(items.Add(1));
        Assert.False(stack.IsAlive);
        items.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void AnArrayLeftOnAThreadsStackIsAProblem()
    {
        var items = ArrayDynamic.Create<int>(Memory.Stack);

        Memory.Shutdown();

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains("left on a thread's Memory.Stack, from ", message, StringComparison.Ordinal);
        Assert.Contains("MemoryThreadStackTests.cs:", message, StringComparison.Ordinal);
        Assert.False(items.IsAlive);
    }

    [Fact]
    public void AThreadThatTheMemoryHasNoRoomForGetsNoStack()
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
