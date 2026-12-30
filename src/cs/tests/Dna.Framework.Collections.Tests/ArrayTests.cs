// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GC))]
[CollectionDefinition(nameof(GC), DisableParallelization = true)]
public sealed class ArrayTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenABoundedArrayIsFilledChangedAndCleared_ThenItsItemsStayInOrderAndItIsUsedAgain()
    {
        var items = ArrayBounded.Create<int>(Memory.Allocator, 4);
        var copy = items;
        foreach (var item in new[] { 10, 20, 30, 40 })
        {
            Assert.True(copy.Add(item));
        }

        items.RemoveAt(1);
        Assert.Equal([10, 30, 40], items.AsSpan().ToArray());
        Assert.Equal(3, items.Count);
        Assert.Equal(4, items.Capacity);

        items.Clear();
        Assert.True(items.IsEmpty);
        Assert.True(items.Add(50));
        Assert.Equal(50, items[0]);
        items.Destroy();
    }

    [Fact]
    public void WhenItemsAreInsertedInABoundedArray_ThenTheyAreInOrder()
    {
        var items = ArrayBounded.Create<int>(Memory.Allocator, 5);

        Assert.True(items.Insert(0, 2));
        Assert.True(items.Insert(1, 4));
        Assert.True(items.Insert(0, 1));
        Assert.True(items.Insert(2, 3));
        Assert.True(items.Insert(0, items[2]));

        Assert.Equal([3, 1, 2, 3, 4], items.AsSpan().ToArray());
        items.Destroy();
    }

    [Fact]
    public void GivenABoundedArrayWithItems_WhenManyAreAddedAtOnce_ThenTheyComeAfterThemAndCanFillIt()
    {
        var items = ArrayBounded.Create<int>(Memory.Allocator, 6);
        _ = items.Add(1);

        Assert.True(items.AddRange([2, 3]));
        Assert.True(items.AddRange(default));
        Assert.True(items.AddRange(items.AsSpan()));

        Assert.Equal([1, 2, 3, 1, 2, 3], items.AsSpan().ToArray());
        items.Destroy();
    }

    [Fact]
    public void WhenAnInlineArrayIsFilledChangedAndCleared_ThenItsItemsAreInItsOwner()
    {
        var owner = new NumbersOwner
        {
            Before = 1,
            After = 2
        };
        ref var numbers = ref owner.Numbers;
        foreach (var number in new[] { 10, 20, 30, 40 })
        {
            Assert.True(numbers.Add(number));
        }

        numbers.RemoveAt(1);
        Assert.Equal([10, 30, 40], owner.Numbers.AsSpan().ToArray());
        Assert.Equal(3, numbers.Count);
        Assert.Equal(4, numbers.Capacity);

        numbers.Clear();
        Assert.True(owner.Numbers.IsEmpty);
        Assert.True(numbers.Add(50));
        Assert.Equal(50, owner.Numbers[0]);
        Assert.Equal((1, 2), (owner.Before, owner.After));
    }

    [Fact]
    public void GivenACopyOfAnInlineArray_WhenItIsChanged_ThenTheFirstStaysAsItWas()
    {
        var owner = default(NumbersOwner);
        Assert.True(owner.Numbers.Add(1));

        var copy = owner;
        copy.Numbers[0] = 2;
        Assert.True(copy.Numbers.Add(3));

        Assert.Equal([1], owner.Numbers.AsSpan().ToArray());
        Assert.Equal([2, 3], copy.Numbers.AsSpan().ToArray());
    }

    [Fact]
    public void WhenAnInlineArrayIsReadThroughAReadOnlyReference_ThenItIsReadInPlace()
    {
        var owner = default(NumbersOwner);
        Assert.True(owner.Numbers.Add(1));

        Assert.True(Unsafe.AreSame(ref owner.Numbers[0], ref GetFirst(owner)));
    }

    [Fact]
    public void WhenAFrozenArrayIsMade_ThenItHasAllItsItemsAndTheyCanChange()
    {
        var items = ArrayFrozen.Create<int>(Memory.Allocator, 3);
        var copy = items;
        Assert.Equal([0, 0, 0], items.AsSpan().ToArray());

        copy[1] = 20;
        foreach (ref var item in items)
        {
            item++;
        }

        Assert.Equal([1, 21, 1], items.AsSpan().ToArray());
        Assert.Equal(21, items[1]);
        Assert.Equal(3, items.Count);
        items.Destroy();
    }

    [Fact]
    public void WhenAFrozenArrayOfNoItemsIsMade_ThenItIsAliveAndEmpty()
    {
        var items = ArrayFrozen.Create<int>(Memory.Allocator, 0);

        Assert.True(items.IsAlive);
        Assert.True(items.IsEmpty);
        items.Destroy();
    }

    [Fact]
    public void GivenAnEmptyDynamicArray_WhenItemsAreAdded_ThenItGrowsAndKeepsItsItems()
    {
        var items = ArrayDynamic.Create<long>(Memory.Allocator);

        for (var i = 0; i < 100; i++)
        {
            Assert.True(items.Add(i));
        }

        Assert.Equal(100, items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            Assert.Equal(i, items[i]);
        }

        items.Destroy();
    }

    [Fact]
    public void GivenAnArrayWithItems_WhenSomeAreRemoved_ThenTheOthersStayInOrderOrTheLastTakesTheirPlace()
    {
        var items = ArrayDynamic.Create<int>(Memory.Allocator);
        foreach (var item in new[] { 10, 20, 30, 40, 50 })
        {
            Assert.True(items.Add(item));
        }

        items.RemoveAt(1);
        Assert.Equal([10, 30, 40, 50], items.AsSpan().ToArray());

        items.RemoveAtSwapBack(0);
        Assert.Equal([50, 30, 40], items.AsSpan().ToArray());

        Assert.Equal(1, items.IndexOf(30));
        Assert.True(items.Contains(40));
        Assert.False(items.Contains(10));

        items.Clear();
        Assert.True(items.IsEmpty);
        items.Destroy();
    }

    [Fact]
    public void WhenForeachChangesEachItem_ThenEveryItemIsChanged()
    {
        var items = ArrayBounded.Create<int>(Memory.Allocator, 4);
        Assert.True(items.Add(1));
        Assert.True(items.Add(2));
        Assert.True(items.Add(3));

        var count = 0;
        foreach (ref var item in items)
        {
            item *= 10;
            count++;
        }

        items[0]++;
        Assert.Equal(3, count);
        Assert.Equal([11, 20, 30], items.AsSpan().ToArray());
        items.Destroy();

        var owner = default(NumbersOwner);
        Assert.True(owner.Numbers.Add(1));
        Assert.True(owner.Numbers.Add(2));

        count = 0;
        foreach (ref var number in owner.Numbers)
        {
            number *= 10;
            count++;
        }

        Assert.Equal(2, count);
        Assert.Equal([10, 20], owner.Numbers.AsSpan().ToArray());
    }

    [Fact]
    public void GivenACopyOfAnArray_WhenAnItemIsAddedToIt_ThenTheArrayHasItToo()
    {
        var items = ArrayDynamic.Create<int>(Memory.Allocator);
        var copy = items;

        Assert.True(copy.Add(7));

        Assert.Equal(1, items.Count);
        Assert.Equal(7, items[0]);
        items.Destroy();
    }

    [Fact]
    public void GivenAnArrayThatGrows_WhenItsOwnItemsAreAddedToIt_ThenTheyAreTheSame()
    {
        var items = ArrayDynamic.Create<long>(Memory.Allocator);
        Assert.True(items.Add(10));
        Assert.True(items.Add(20));

        Assert.True(items.Add(items[0]));
        Assert.True(items.Insert(0, items[1]));
        Assert.True(items.Insert(0, items[3]));

        Assert.Equal([10, 20, 10, 20, 10], items.AsSpan().ToArray());
        items.Destroy();
    }

    [Fact]
    public void GivenAnArrayThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var items = ArrayDynamic.Create<int>(Memory.Allocator);
        Use(items);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = 0;
        for (var i = 0; i < RepeatCount; i++)
        {
            result = Use(items);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(result > 0);
        items.Destroy();
    }

    private static ref int GetFirst(in NumbersOwner owner)
    {
        return ref owner.Numbers[0];
    }

    private static int Use(ArrayDynamic<int> items)
    {
        items.Clear();
        for (var i = 0; i < 64; i++)
        {
            _ = items.Add(i);
        }

        _ = items.Insert(0, -1);
        items.RemoveAt(10);
        items.RemoveAtSwapBack(0);
        var sum = 0;
        foreach (var item in items)
        {
            sum += item;
        }

        return sum + items.IndexOf(63);
    }
}
