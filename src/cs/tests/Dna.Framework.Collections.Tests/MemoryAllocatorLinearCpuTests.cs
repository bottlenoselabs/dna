// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryAllocatorLinearCpuTests : IDisposable
{
    private readonly MemoryStack _stack;
    private readonly MemoryAllocatorLinearCpu _memory;

    public MemoryAllocatorLinearCpuTests()
    {
        FailedChecks.Capture();
        _stack = MemoryStack.Create(Memory.Allocator);
        _memory = new MemoryAllocatorLinearCpu(_stack);
    }

    public void Dispose()
    {
        _stack.Destroy();
        FailedChecks.Release();
    }

    [Fact]
    public void WhenEachKindOfCollectionIsMade_ThenTheyAllKeepWhatIsAdded()
    {
        var frozen = _memory.CreateArrayFrozen<int>(3);
        var bounded = _memory.CreateArrayBounded<int>(4);
        var text = _memory.CreateStringBounded(8);
        var map = _memory.CreateHashMapBounded<HashKey<int>, int>(5);
        var builder = _memory.CreateStringBuilder();

        frozen[2] = 1;
        _ = bounded.Add(2);
        _ = text.Append("three"u8);
        _ = map.Set(new(4), 5);
        _ = builder.Append("six"u8);

        Assert.Equal([0, 0, 1], frozen.AsSpan().ToArray());
        Assert.Equal([2], bounded.AsSpan().ToArray());
        Assert.Equal(4, bounded.Capacity);
        Assert.True(text.AsUtf8().SequenceEqual("three"u8));
        Assert.True(map.TryGetValue(new(4), out var value));
        Assert.Equal(5, value);
        Assert.True(builder.AsUtf8().SequenceEqual("six"u8));
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenArrays_WhenTheFramesMemoryIsEmptied_ThenTheyAreNotAlive()
    {
        var frozen = _memory.CreateArrayFrozen<int>(3);
        var bounded = _memory.CreateArrayBounded<int>(4);

        _stack.Clear();

        Assert.False(frozen.IsAlive);
        Assert.False(bounded.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenAnArrayIsMadeWithLessThanNoItems_ThenTheProblemSaysWhere()
    {
        Assert.False(_memory.CreateArrayFrozen<int>(-1).IsAlive);

        Assert.Contains("MemoryAllocatorLinearCpuTests.cs", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }
}
