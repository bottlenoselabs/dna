// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class HashMapDynamicTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenValuesAreSet_ThenTheyAreFoundByTheirKeys()
    {
        var map = HashMapDynamic.Create<int, long, HashKey<int>>(Memory.Allocator, 2);

        for (var i = 0; i < 1000; i++)
        {
            Assert.True(map.Set(i, i * 10L));
        }

        Assert.Equal(1000, map.Count);
        for (var i = 0; i < 1000; i++)
        {
            Assert.True(map.TryGetValue(i, out var value));
            Assert.Equal(i * 10L, value);
        }

        Assert.False(map.TryGetValue(1000, out _));
        Assert.False(map.ContainsKey(-1));
        map.Destroy();
    }

    [Fact]
    public void GivenWholeNumbersOfAnySizeAsKeys_WhenTheyAreAdded_ThenTheyAreFound()
    {
        var longs = HashMapDynamic.Create<long, int, HashKey<long>>(Memory.Allocator);
        var bytes = HashMapDynamic.Create<byte, int, HashKey<byte>>(Memory.Allocator);
        var shorts = HashMapDynamic.Create<short, int, HashKey<short>>(Memory.Allocator);

        Assert.True(longs.Add(1L << 40, 1));
        Assert.True(longs.Add((1L << 40) + 1, 2));
        Assert.True(longs.Add(-1, 3));
        Assert.True(bytes.Add(255, 4));
        Assert.True(shorts.Add(-2, 5));

        Assert.True(longs.TryGetValue((1L << 40) + 1, out var value));
        Assert.Equal(2, value);
        Assert.False(longs.ContainsKey(1));
        Assert.True(bytes.ContainsKey(255));
        Assert.False(bytes.ContainsKey(254));
        Assert.True(shorts.ContainsKey(-2));
        longs.Destroy();
        bytes.Destroy();
        shorts.Destroy();
    }

    [Fact]
    public void GivenAKeyInAMap_WhenItIsAddedAgain_ThenItsValueIsKept()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);
        Assert.True(map.Add(1, 10));

        Assert.False(map.Add(1, 20));

        Assert.True(map.TryGetValue(1, out var value));
        Assert.Equal(10, value);
        Assert.Equal(1, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAKeyInAMap_WhenItIsSetAgain_ThenItsValueIsReplaced()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);
        Assert.True(map.Add(1, 10));

        Assert.True(map.Set(1, 30));

        Assert.True(map.TryGetValue(1, out var value));
        Assert.Equal(30, value);
        Assert.Equal(1, map.Count);
        map.Destroy();
    }

    [Fact]
    public void WhenAValueIsChangedByReference_ThenTheMapHasTheChange()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);
        Assert.True(map.Set(5, 1));

        map.GetValueRefOrNullRef(5) += 41;

        Assert.True(map.TryGetValue(5, out var value));
        Assert.Equal(42, value);
        map.Destroy();
    }

    [Fact]
    public void GivenAKeyThatIsNotInAMap_WhenItsValueIsTakenByReference_ThenTheReferenceIsNull()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);
        Assert.True(map.Set(5, 1));

        Assert.True(Unsafe.IsNullRef(ref map.GetValueRefOrNullRef(6)));
        map.Destroy();
    }

    [Fact]
    public void GivenKeysWithTheSameHash_WhenSomeAreRemoved_ThenTheOthersAreStillFound()
    {
        var map = HashMapDynamic.Create<CollectionKey, int>(Memory.Allocator);
        for (var i = 0; i < 50; i++)
        {
            Assert.True(map.Set(new CollectionKey(i, i % 3), i));
        }

        for (var i = 0; i < 50; i += 2)
        {
            Assert.True(map.Remove(new CollectionKey(i, i % 3)));
        }

        Assert.False(map.Remove(new CollectionKey(0, 0)));
        Assert.Equal(25, map.Count);
        for (var i = 0; i < 50; i++)
        {
            Assert.Equal(i % 2 == 1, map.TryGetValue(new CollectionKey(i, i % 3), out var value));
            Assert.Equal(i % 2 == 1 ? i : 0, value);
        }
        map.Destroy();
    }

    [Fact]
    public void WhenForeachChangesEachValueByItsKey_ThenEveryValueIsChanged()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);
        for (var i = 1; i <= 5; i++)
        {
            Assert.True(map.Set(i, i));
        }

        foreach (var entry in map)
        {
            entry.Value *= entry.Key;
        }

        var squares = new List<int>();
        foreach (var entry in map)
        {
            squares.Add(entry.Value);
        }

        squares.Sort();
        Assert.Equal([1, 4, 9, 16, 25], squares);
        map.Destroy();
    }

    [Fact]
    public void GivenAMapWithAValue_WhenItIsCleared_ThenItIsEmpty()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);
        Assert.True(map.Set(1, 1));

        map.Clear();

        Assert.True(map.IsEmpty);
        Assert.False(map.ContainsKey(1));
        foreach (var entry in map)
        {
            Assert.Fail($"The key {entry.Key} is still there.");
        }
        map.Destroy();
    }

    [Fact]
    public void GivenAMapThatGrows_WhenItsOwnValueIsSetForAnotherKey_ThenTheValueIsTheSame()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator, 1);
        Assert.True(map.Set(0, 42));

        for (var i = 1; i < 100; i++)
        {
            Assert.True(map.Set(i, map.GetValueRefOrNullRef(i - 1)));
        }

        Assert.True(map.TryGetValue(99, out var value));
        Assert.Equal(42, value);
        map.Destroy();
    }

    [Fact]
    public void GivenAFullMap_WhenAnotherKeyIsSet_ThenItsCapacityDoubles()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator, 6);
        for (var i = 0; i < 6; i++)
        {
            Assert.True(map.Set(i, i));
        }

        Assert.Equal(6, map.Capacity);

        Assert.True(map.Set(6, 6));

        Assert.Equal(12, map.Capacity);
        Assert.Equal(7, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAMapWithItems_WhenRoomIsReserved_ThenItHasTheRoomAndAsManyItems()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator, 6);
        for (var i = 0; i < 7; i++)
        {
            Assert.True(map.Set(i, i));
        }

        Assert.True(map.Reserve(100));

        Assert.Equal(192, map.Capacity);
        Assert.Equal(7, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenNamesAsKeys_WhenANameIsSetAgain_ThenItsValueIsReplaced()
    {
        var map = HashMapDynamic.Create<StringInline, int>(Memory.Allocator);
        Assert.True(map.Set("Health"u8, 100));
        Assert.True(map.Set("Energy"u8, 50));

        Assert.True(map.Set("Health"u8, 90));

        Assert.Equal(2, map.Count);
        Assert.True(map.TryGetValue("Health"u8, out var health));
        Assert.Equal(90, health);
        Assert.False(map.ContainsKey("health"u8));
        map.Destroy();
    }

    [Fact]
    public void WhenAMapIsReadWithForeach_ThenItsOrderIsTheSameInEveryRun()
    {
        var map = HashMapDynamic.Create<StringInline, int>(Memory.Allocator);
        Assert.True(map.Set("Health"u8, 1));
        Assert.True(map.Set("Energy"u8, 2));
        Assert.True(map.Set("Armor"u8, 3));
        Assert.True(map.Set("Speed"u8, 4));

        var order = new List<int>();
        foreach (var entry in map)
        {
            order.Add(entry.Value);
        }

        Assert.Equal([2, 1, 4, 3], order);
        map.Destroy();
    }

    [Fact]
    public void GivenNumbersThatDifferOnlyInTheirUpperHalf_WhenTheyAreAdded_ThenTheyAreDifferentKeys()
    {
        var map = HashMapDynamic.Create<long, int, HashKey<long>>(Memory.Allocator);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(map.Add((long)i << 32, i));
        }

        Assert.True(map.Add(-1, -1));
        Assert.Equal(101, map.Count);
        Assert.True(map.TryGetValue(99L << 32, out var value));
        Assert.Equal(99, value);
        map.Destroy();
    }

    [Fact]
    public void GivenAMapThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);
        Use(map);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = 0;
        for (var i = 0; i < RepeatCount; i++)
        {
            result = Use(map);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(2080, result);
        map.Destroy();
    }

    private static int Use(HashMapDynamic<int, int, HashKey<int>> map)
    {
        for (var i = 0; i < 64; i++)
        {
            _ = map.Set(i, i);
        }

        var sum = 0;
        foreach (var entry in map)
        {
            sum += entry.Value;
        }

        for (var i = 0; i < 64; i++)
        {
            _ = map.Remove(i);
        }

        for (var i = 0; i < 64; i++)
        {
            _ = map.Add(i, i);
        }

        sum += map.Count;
        map.Clear();
        return sum;
    }
}
