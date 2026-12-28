// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class HashSetDynamicTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenAnItemIsAddedTwiceAndRemovedOnce_ThenItIsNotInTheSet()
    {
        var set = HashSetDynamic.Create<int, HashKey<int>>(Memory.Allocator);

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

    [Fact]
    public void WhenASetIsReadWithForeach_ThenItGivesEachItem()
    {
        var set = HashSetDynamic.Create<int, HashKey<int>>(Memory.Allocator, 1);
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
        var set = HashSetDynamic.Create<StringInline>(Memory.Allocator);

        Assert.True(set.Add("Player"u8));
        Assert.False(set.Add("Player"u8));
        Assert.True(set.Contains("Player"u8));
        Assert.False(set.Contains("Enemy"u8));
        set.Destroy();
    }

    [Fact]
    public void GivenASetThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var set = HashSetDynamic.Create<int, HashKey<int>>(Memory.Allocator);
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

    private static int Use(HashSetDynamic<int, HashKey<int>> set)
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
