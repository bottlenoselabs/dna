// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;
using System.Runtime.Loader;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryLocalStackDotNetTests : IDisposable
{
    private readonly TestMemory _memory;

    private delegate void EndCheck(ReadOnlySpan<byte> system);

    public MemoryLocalStackDotNetTests()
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
    public void GivenAThreadsStack_WhenAnotherCopyOfTheLibraryAsksForIt_ThenItIsTheSameStack()
    {
        var stack = Memory.LocalStack;

        var others = GetStack(LoadAnotherCopy());

        Assert.True(IsAlive(others));
        stack.Destroy();
        Assert.False(IsAlive(others));
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayOnAThreadsStack_WhenASystemInAnotherCopyOfTheLibraryUsesTheStack_ThenItIsNotAProblem()
    {
        var items = Memory.LocalStack.CreateArrayBounded<int>(1);
        var copy = LoadAnotherCopy();

        var check = copy.GetType(typeof(MemoryStackCheck).FullName!)!.GetMethod(nameof(MemoryStackCheck.Begin))!.Invoke(null, null)!;
        var end = check.GetType().GetMethod(nameof(MemoryStackCheck.End))!.CreateDelegate<EndCheck>(check);
        Assert.True(IsAlive(GetStack(copy)));
        end("AnotherSystem"u8);

        Assert.Empty(FailedChecks.Messages);
        items.Destroy();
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
        return copy.GetType(typeof(Memory).FullName!)!.GetProperty(nameof(Memory.LocalStack))!.GetValue(null)!;
    }

    private static bool IsAlive(object stack)
    {
        return (bool)stack.GetType().GetProperty(nameof(MemoryStack.IsAlive))!.GetValue(stack)!;
    }
}
