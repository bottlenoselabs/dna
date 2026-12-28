// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class HashSetFixedTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenAnItemIsAddedTwiceAndRemovedOnce_ThenItIsNotInTheSet()
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, 2);

        Assert.True(set.Add(3));
        Assert.False(set.Add(3));
        Assert.True(set.Add(4));

        Assert.Equal(2, set.Count);
        Assert.True(set.Contains(3));
        Assert.True(set.Remove(3));
        Assert.False(set.Contains(3));
        Assert.False(set.Remove(3));
        set.Destroy();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(100)]
    public void GivenAnEmptySet_WhenItIsFilled_ThenItHoldsAsManyItemsAsItWasMadeFor(int capacity)
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, capacity);
        Assert.Equal(capacity, set.Capacity);
        Assert.True(set.IsEmpty);
        Assert.False(set.IsFull);

        for (var i = 0; i < capacity; i++)
        {
            Assert.True(set.Add(i));
        }

        Assert.Equal(capacity, set.Count);
        Assert.Equal(capacity, set.Capacity);
        Assert.True(set.IsFull);
        Assert.False(set.Contains(capacity));
        set.Destroy();
    }

    [Fact]
    public void GivenAFullSet_WhenAnItemItHasIsAddedAgain_ThenItIsNotAddedAndStillThere()
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, 3);
        for (var i = 0; i < 3; i++)
        {
            Assert.True(set.Add(i));
        }

        Assert.False(set.Add(1));

        Assert.True(set.Contains(1));
        Assert.Equal(3, set.Count);
        set.Destroy();
    }

    [Fact]
    public void GivenAFullSet_WhenAnItemIsRemoved_ThenThereIsRoomForAnother()
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, 3);
        for (var i = 0; i < 3; i++)
        {
            Assert.True(set.Add(i));
        }

        Assert.True(set.Remove(1));
        Assert.False(set.IsFull);
        Assert.True(set.Add(3));

        Assert.True(set.IsFull);
        Assert.False(set.Contains(1));
        Assert.True(set.Contains(3));
        set.Destroy();
    }

    [Fact]
    public void WhenASetIsReadWithForeach_ThenItGivesEachItem()
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, 100);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(set.Add(i));
        }

        var items = new List<int>();
        foreach (var item in set)
        {
            items.Add(item);
        }

        items.Sort();
        Assert.Equal(100, items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            Assert.Equal(i, items[i]);
        }

        set.Destroy();
    }

    [Fact]
    public void GivenASetOfNames_WhenANameIsAddedTwice_ThenItIsAddedOnce()
    {
        var set = HashSetFixed.Create<StringInline, StringInline>(Memory.Allocator, 2);

        Assert.True(set.Add("Player"u8));
        Assert.False(set.Add("Player"u8));
        Assert.True(set.Contains("Player"u8));
        Assert.False(set.Contains("Enemy"u8));
        set.Destroy();
    }

    [Fact]
    public void GivenAFullSet_WhenItIsCleared_ThenItIsEmptyAndFillsAgain()
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, 10);
        for (var i = 0; i < 10; i++)
        {
            Assert.True(set.Add(i));
        }

        set.Clear();

        Assert.True(set.IsEmpty);
        Assert.False(set.Contains(3));
        Assert.Equal(10, set.Capacity);
        for (var i = 10; i < 20; i++)
        {
            Assert.True(set.Add(i));
        }

        Assert.True(set.IsFull);
        set.Destroy();
    }

    [Fact]
    public void GivenASetThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, 64);
        Use(set);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = 0;
        for (var i = 0; i < RepeatCount; i++)
        {
            result = Use(set);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(64, result);
        set.Destroy();
    }

    private static int Use(HashSetFixed<int, HashKey<int>> set)
    {
        for (var i = 0; i < 64; i++)
        {
            _ = set.Add(i);
        }

        var count = 0;
        foreach (var item in set)
        {
            count += item >= 0 ? 1 : 0;
        }

        set.Clear();
        return count;
    }
}
