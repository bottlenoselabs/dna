// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GC))]
public sealed class ObjectPoolBoundedTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void GivenTwoItems_WhenOneIsChangedByItsId_ThenTheOtherIsNotChanged()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 4);
        var first = pool.Add(1);
        var second = pool.Add(2);

        pool.Get(first) += 10;

        Assert.Equal(11, pool.Get(first));
        Assert.Equal(2, pool.Get(second));
        Assert.Equal(2, pool.Count);
        pool.Destroy();
    }

    [Fact]
    public void GivenTwoItems_WhenOneIsRemoved_ThenOnlyTheOtherIsFound()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 4);
        var first = pool.Add(1);
        var second = pool.Add(2);

        Assert.True(pool.Remove(first));

        Assert.False(pool.Remove(first));
        Assert.False(pool.Contains(first));
        Assert.True(pool.Contains(second));
        Assert.Equal(1, pool.Count);
        pool.Destroy();
    }

    [Fact]
    public void GivenAnItemThatWasRemoved_WhenAnotherTakesItsPlace_ThenTheOldIdDoesNotFindIt()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var old = pool.Add(1);
        Assert.True(pool.Remove(old));

        var added = pool.Add(2);

        Assert.False(added.IsNone);
        Assert.False(pool.Contains(old));
        Assert.False(pool.Remove(old));
        Assert.Equal(2, pool.Get(added));
        pool.Destroy();
    }

    [Fact]
    public void GivenAnIdOfABiggerPool_WhenItIsLookedFor_ThenItIsNotFound()
    {
        var small = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var big = ObjectPoolBounded.Create<int>(Memory.Allocator, 100);
        var last = default(Id<int>);
        for (var i = 0; i < 100; i++)
        {
            last = big.Add(i);
        }

        Assert.False(small.Contains(last));
        small.Destroy();
        big.Destroy();
    }

    [Fact]
    public void GivenAnIdOfAnotherPool_WhenItIsLookedFor_ThenItIsNotFound()
    {
        var first = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var second = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var firstId = first.Add(1);
        var secondId = second.Add(2);

        Assert.False(first.Contains(secondId));
        Assert.False(second.Contains(firstId));
        first.Destroy();
        second.Destroy();
    }

    [Fact]
    public void GivenAnIdOfAnotherPool_WhenItIsRemoved_ThenNothingIsRemoved()
    {
        var first = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var second = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var firstId = first.Add(1);
        var secondId = second.Add(2);

        Assert.False(first.Remove(secondId));

        Assert.Equal(1, first.Get(firstId));
        Assert.Equal(1, first.Count);
        first.Destroy();
        second.Destroy();
    }

    [Fact]
    public void GivenAnIdOfADestroyedPool_WhenItIsLookedForInANewOne_ThenItIsNotFound()
    {
        var old = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var oldId = old.Add(1);
        old.Destroy();
        var added = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        _ = added.Add(2);

        Assert.False(added.Contains(oldId));
        added.Destroy();
    }

    [Fact]
    public void GivenIdsOfTwoPoolsAsKeys_WhenTheirValuesAreSet_ThenEachIdHasItsOwnValue()
    {
        var first = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var second = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var names = HashMapBounded.Create<Id<int>, int>(Memory.Allocator, 2);
        var firstId = first.Add(1);
        var secondId = second.Add(2);

        Assert.True(names.Set(firstId, 10));
        Assert.True(names.Set(secondId, 20));

        Assert.True(firstId != secondId);
        Assert.True(names.TryGetValue(firstId, out var firstName));
        Assert.True(names.TryGetValue(secondId, out var secondName));
        Assert.Equal(10, firstName);
        Assert.Equal(20, secondName);
        names.Destroy();
        first.Destroy();
        second.Destroy();
    }

    [Fact]
    public void GivenADefaultId_WhenItIsLookedFor_ThenItIsNotFound()
    {
        var small = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);

        Assert.False(small.Contains(default));
        small.Destroy();
    }

    [Fact]
    public void GivenAPoolWithARemovedItem_WhenItIsReadWithForeach_ThenItGivesEachItemLeftAndItsId()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 4);
        var first = pool.Add(1);
        var second = pool.Add(2);
        var third = pool.Add(3);
        Assert.True(pool.Remove(second));

        foreach (var entry in pool)
        {
            Assert.True(entry.Id == first || entry.Id == third);
            entry.Value += 10;
        }

        Assert.Equal(11, pool.Get(first));
        Assert.Equal(13, pool.Get(third));
        pool.Destroy();
    }

    [Fact]
    public void WhenItemsAreRemovedInAForeach_ThenTheOthersStay()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 10);
        for (var i = 0; i < 10; i++)
        {
            _ = pool.Add(i);
        }

        foreach (var entry in pool)
        {
            if (entry.Value % 2 == 0)
            {
                Assert.True(pool.Remove(entry.Id));
            }
        }

        var sum = 0;
        foreach (var entry in pool)
        {
            sum += entry.Value;
        }

        Assert.Equal(1 + 3 + 5 + 7 + 9, sum);
        Assert.Equal(5, pool.Count);
        pool.Destroy();
    }

    [Fact]
    public void GivenAFullPool_WhenItIsCleared_ThenItHasRoomAndOldIdsAreNotFound()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 2);
        var first = pool.Add(1);
        var second = pool.Add(2);

        pool.Clear();

        Assert.True(pool.IsEmpty);
        Assert.False(pool.Contains(first));
        Assert.False(pool.Contains(second));
        Assert.False(pool.Add(3).IsNone);
        Assert.False(pool.Add(4).IsNone);
        Assert.False(pool.Contains(first));
        Assert.False(pool.Contains(second));
        pool.Destroy();
    }

    [Fact]
    public void GivenIdsAsKeys_WhenAnItemTakesAnotherOnesPlace_ThenEachIdHasItsOwnValue()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 2);
        var names = HashMapBounded.Create<Id<int>, int>(Memory.Allocator, 2);
        var old = pool.Add(1);
        Assert.True(names.Set(old, 10));
        Assert.True(pool.Remove(old));
        var added = pool.Add(2);
        Assert.True(names.Set(added, 20));

        Assert.True(old != added);
        Assert.True(names.TryGetValue(old, out var oldName));
        Assert.True(names.TryGetValue(added, out var addedName));
        Assert.Equal(10, oldName);
        Assert.Equal(20, addedName);
        names.Destroy();
        pool.Destroy();
    }

    [Fact]
    public void GivenAPoolThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 64);
        _ = Use(pool);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = 0;
        for (var i = 0; i < RepeatCount; i++)
        {
            result = Use(pool);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(0, result);
        pool.Destroy();
    }

    private static int Use(ObjectPoolBounded<int> pool)
    {
        var sum = 0;
        for (var i = 0; i < 64; i++)
        {
            sum += pool.Get(pool.Add(i));
        }

        foreach (var entry in pool)
        {
            sum -= entry.Value;
            _ = pool.Remove(entry.Id);
        }

        return sum + pool.Count;
    }
}
