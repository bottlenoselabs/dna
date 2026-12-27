// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class ArrayAdderTests : IDisposable
{
    private readonly ArrayDynamic<int> _items;

    public ArrayAdderTests()
    {
        FailedChecks.Capture();
        _items = ArrayDynamic.Create<int>(Memory.Allocator);
    }

    public void Dispose()
    {
        if (_items.IsAlive)
        {
            _items.Destroy();
        }

        FailedChecks.Release();
    }

    [Fact]
    public void GivenAnArrayWithAnItem_WhenAnAdderAddsMore_ThenTheyComeAfterIt()
    {
        Assert.True(_items.Add(1));

        var adder = _items.BeginAdding();
        Assert.True(adder.Add(2));
        Assert.True(adder.Add(3));
        adder.End();

        Assert.True(_items.Add(4));
        Assert.Equal([1, 2, 3, 4], _items.AsSpan().ToArray());
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAReferenceToAnItem_WhenAnAdderAddsAMillionMore_ThenTheItemStaysWhereItIs()
    {
        const int count = 1_000_000;
        Assert.True(_items.Add(-1));
        ref var first = ref _items[0];

        var adder = _items.BeginAdding();
        for (var i = 0; i < count; i++)
        {
            _ = adder.Add(i);
        }

        adder.End();

        Assert.True(Unsafe.AreSame(ref first, ref _items[0]));
        Assert.Equal(count + 1, _items.Count);
        var items = _items.AsSpan();
        var wrongCount = 0;
        for (var i = 0; i < items.Length; i++)
        {
            wrongCount += items[i] == i - 1 ? 0 : 1;
        }

        Assert.Equal(0, wrongCount);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnAdderThatHasNotEnded_WhenItsArrayIsUsed_ThenItIsAProblemUntilTheAdderEnds()
    {
        Assert.True(_items.Add(1));
        var adder = _items.BeginAdding();
        Assert.True(adder.Add(2));

        Assert.True(_items.IsAlive);
        Assert.Equal(0, _items.Count);
        Assert.True(_items.AsSpan().IsEmpty);
        Assert.False(_items.Add(3));
        Assert.True(_items.AddMany(1).IsEmpty);
        Assert.False(_items.BeginAdding().Add(4));
        _ = Assert.Throws<IndexOutOfRangeException>(() => _items[0]);
        _items.Clear();
        _items.Destroy();

        Assert.Equal(8, FailedChecks.Messages.Count(static message => message.Contains("while an ArrayAdder added to it", StringComparison.Ordinal)));
        Assert.True(adder.Add(5));
        adder.End();
        Assert.Equal([1, 2, 5], _items.AsSpan().ToArray());
    }

    [Fact]
    public void WhenAnAdderThatWasNeverMadeIsUsed_ThenItIsAProblem()
    {
        var adder = default(ArrayAdder<int>);

        Assert.False(adder.Add(1));
        adder.End();

        Assert.Equal(2, FailedChecks.Messages.Count);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("before BeginAdding", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAnAdderThatEnded_WhenItIsUsedAgain_ThenItIsAProblemAndTheArrayStaysAsItWas()
    {
        var adder = _items.BeginAdding();
        Assert.True(adder.Add(2));
        adder.End();

        Assert.False(adder.Add(3));
        adder.End();

        Assert.Equal([2], _items.AsSpan().ToArray());
        Assert.Equal(2, FailedChecks.Messages.Count);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("before BeginAdding", message, StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAnAdderWhoseCopyEnded_WhenItEndsToo_ThenItIsAProblemAndTheArrayStaysAsItWas()
    {
        var adder = _items.BeginAdding();
        var copy = adder;
        Assert.True(copy.Add(1));
        copy.End();

        adder.End();

        Assert.Equal([1], _items.AsSpan().ToArray());
        Assert.Contains("a copy of it was ended already", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnArrayUnderAnother_WhenAnAdderAddsToIt_ThenItIsAProblemAndNothingIsAdded()
    {
        var stack = MemoryStack.Create(Memory.Allocator);
        var under = stack.CreateArrayDynamic<int>();
        Assert.True(under.Add(1));
        var above = stack.CreateArrayDynamic<int>();

        var adder = under.BeginAdding();
        Assert.False(adder.Add(2));
        adder.End();

        Assert.Equal([1], under.AsSpan().ToArray());
        Assert.True(above.IsAlive);
        Assert.Contains("while there's another array above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        stack.Destroy();
    }
}
