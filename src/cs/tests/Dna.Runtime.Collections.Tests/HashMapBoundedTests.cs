// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class HashMapBoundedTests
{
    private const int RepeatCount = 1000;
    private const int ChangeCount = 20_000;
    private const int Capacity = 96;
    private const int KeyCount = 256;

    [Fact]
    public void WhenValuesAreSet_ThenTheyAreFoundByTheirKeys()
    {
        var map = HashMapBounded.Create<HashKey<int>, long>(Memory.Allocator, 1000);

        for (var i = 0; i < 1000; i++)
        {
            Assert.True(map.Set(new(i), i * 10L));
        }

        Assert.Equal(1000, map.Count);
        for (var i = 0; i < 1000; i++)
        {
            Assert.True(map.TryGetValue(new(i), out var value));
            Assert.Equal(i * 10L, value);
        }

        Assert.False(map.TryGetValue(new(1000), out _));
        Assert.False(map.ContainsKey(new(-1)));
        map.Destroy();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(100)]
    [InlineData(4096)]
    public void GivenAnEmptyMap_WhenItIsFilled_ThenItHoldsAsManyItemsAsItWasMadeFor(int capacity)
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, capacity);
        Assert.Equal(capacity, map.Capacity);
        Assert.True(map.IsEmpty);
        Assert.False(map.IsFull);

        for (var i = 0; i < capacity; i++)
        {
            Assert.True(map.Add(new(i), i));
        }

        Assert.Equal(capacity, map.Count);
        Assert.Equal(capacity, map.Capacity);
        Assert.True(map.IsFull);
        Assert.False(map.ContainsKey(new(capacity)));
        map.Destroy();
    }

    [Fact]
    public void WhenAMapIsMadeForNoItems_ThenItIsEmptyAndFull()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 0);

        Assert.True(map.IsAlive);
        Assert.Equal(0, map.Capacity);
        Assert.True(map.IsEmpty);
        Assert.True(map.IsFull);
        Assert.False(map.TryGetValue(new(1), out _));
        Assert.False(map.Remove(new(1)));
        map.Destroy();
    }

    [Fact]
    public void GivenAKeyInAMap_WhenItIsAddedAgain_ThenItsValueIsKept()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 2);
        Assert.True(map.Add(new(1), 10));

        Assert.False(map.Add(new(1), 20));

        Assert.True(map.TryGetValue(new(1), out var kept));
        Assert.Equal(10, kept);
        Assert.Equal(1, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAKeyInAMap_WhenItIsSetAgain_ThenItsValueIsReplaced()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 2);
        Assert.True(map.Add(new(1), 10));

        Assert.True(map.Set(new(1), 30));

        Assert.True(map.TryGetValue(new(1), out var replaced));
        Assert.Equal(30, replaced);
        Assert.Equal(1, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAFullMap_WhenAKeyItHasIsSetAgain_ThenItsValueIsReplaced()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 3);
        for (var i = 0; i < 3; i++)
        {
            Assert.True(map.Set(new(i), i));
        }

        Assert.True(map.Set(new(1), 100));

        Assert.True(map.TryGetValue(new(1), out var value));
        Assert.Equal(100, value);
        Assert.Equal(3, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAFullMap_WhenAKeyItHasIsAddedAgain_ThenItsValueIsKept()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 3);
        for (var i = 0; i < 3; i++)
        {
            Assert.True(map.Set(new(i), i));
        }

        Assert.False(map.Add(new(1), 200));

        Assert.True(map.TryGetValue(new(1), out var value));
        Assert.Equal(1, value);
        Assert.Equal(3, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAFullMap_WhenAKeyIsRemoved_ThenThereIsRoomForAnother()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 3);
        for (var i = 0; i < 3; i++)
        {
            Assert.True(map.Set(new(i), i));
        }

        Assert.True(map.Remove(new(1)));
        Assert.False(map.IsFull);
        Assert.True(map.Set(new(3), 3));

        Assert.True(map.IsFull);
        Assert.False(map.ContainsKey(new(1)));
        Assert.True(map.ContainsKey(new(3)));
        map.Destroy();
    }

    [Fact]
    public void WhenAValueIsChangedByReference_ThenTheMapHasTheChange()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 1);
        Assert.True(map.Set(new(7), 1));

        map.GetValueRefOrNullRef(new(7)) += 41;

        Assert.True(map.TryGetValue(new(7), out var value));
        Assert.Equal(42, value);
        map.Destroy();
    }

    [Fact]
    public void GivenAKeyThatIsNotInAMap_WhenItsValueIsTakenByReference_ThenTheReferenceIsNull()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 1);
        Assert.True(map.Set(new(7), 1));

        Assert.True(Unsafe.IsNullRef(ref map.GetValueRefOrNullRef(new(8))));
        map.Destroy();
    }

    [Fact]
    public void GivenAReferenceToAValue_WhenTheMapFills_ThenTheValueStaysWhereItIs()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 1000);
        Assert.True(map.Set(new(0), 42));
        ref var first = ref map.GetValueRefOrNullRef(new(0));

        for (var i = 1; i < 1000; i++)
        {
            Assert.True(map.Set(new(i), first));
        }

        Assert.True(Unsafe.AreSame(ref first, ref map.GetValueRefOrNullRef(new(0))));
        first = 7;
        Assert.True(map.TryGetValue(new(0), out var changed));
        Assert.True(map.TryGetValue(new(999), out var copied));
        Assert.Equal(7, changed);
        Assert.Equal(42, copied);
        map.Destroy();
    }

    [Fact]
    public void GivenKeysWithTheSameHash_WhenSomeAreRemoved_ThenTheOthersAreStillFound()
    {
        var map = HashMapBounded.Create<CollectionKey, int>(Memory.Allocator, 50);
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
    public void GivenANearlyFullMap_WhenItemsAreAddedAndRemoved_ThenItHasTheSameItemsAsADictionary()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, Capacity);
        var expected = new Dictionary<int, int>();
        var timesFull = 0;

        for (var change = 0; change < ChangeCount; change++)
        {
            var key = (int)(Hashing.Mix((ulong)change) % KeyCount);
            if (expected.Remove(key))
            {
                Assert.True(map.Remove(new(key)));
            }
            else if (!map.IsFull)
            {
                expected.Add(key, change);
                Assert.True(map.Add(new(key), change));
            }

            timesFull += map.IsFull ? 1 : 0;
        }

        Assert.True(timesFull > ChangeCount / 4, $"The map was full after {timesFull} of its changes.");
        Assert.Equal(expected.Count, map.Count);
        for (var key = 0; key < KeyCount; key++)
        {
            Assert.Equal(expected.TryGetValue(key, out var value), map.TryGetValue(new(key), out var found));
            Assert.Equal(value, found);
        }

        map.Destroy();
    }

    [Fact]
    public void WhenForeachChangesEachValueByItsKey_ThenEveryValueIsChanged()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 5);
        for (var i = 1; i <= 5; i++)
        {
            Assert.True(map.Set(new(i), i));
        }

        foreach (var entry in map)
        {
            entry.Value *= entry.Key.Value;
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
    public void GivenAFullMap_WhenItIsCleared_ThenItIsEmptyAndFillsAgain()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 10);
        for (var i = 0; i < 10; i++)
        {
            Assert.True(map.Set(new(i), i));
        }

        map.Clear();

        Assert.True(map.IsEmpty);
        Assert.False(map.ContainsKey(new(3)));
        Assert.Equal(10, map.Capacity);
        foreach (var entry in map)
        {
            Assert.Fail($"{entry.Key.Value} is still there.");
        }

        for (var i = 10; i < 20; i++)
        {
            Assert.True(map.Set(new(i), i));
        }

        Assert.True(map.IsFull);
        map.Destroy();
    }

    [Fact]
    public void WhenAMapIsMadeFilledAndDestroyed_ThenItTakesItsMemoryOnceAndGivesItBack()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Maps"u8);

        var map = HashMapBounded.Create<HashKey<uint>, CollectionKey>(allocator, 4096);
        var bytesWhenMade = allocator.AllocatedBytes;
        for (var i = 0; i < 4096; i++)
        {
            Assert.True(map.Set(new((uint)i), new CollectionKey(i, i)));
        }

        Assert.Equal((160 * 1024) + Unsafe.SizeOf<HashMapState>(), bytesWhenMade);
        Assert.Equal(bytesWhenMade, allocator.AllocatedBytes);
        map.Destroy();
        Assert.Equal(0, allocator.AllocatedBytes);
        allocator.Destroy();
    }

    [Fact]
    public void GivenWholeNumbersOfAnySizeAsKeys_WhenTheyAreAdded_ThenTheyAreFound()
    {
        var longs = HashMapBounded.Create<HashKey<long>, int>(Memory.Allocator, 3);
        var bytes = HashMapBounded.Create<HashKey<byte>, int>(Memory.Allocator, 3);
        var shorts = HashMapBounded.Create<HashKey<short>, int>(Memory.Allocator, 3);

        Assert.True(longs.Add(new(1L << 40), 1));
        Assert.True(longs.Add(new((1L << 40) + 1), 2));
        Assert.True(longs.Add(new(-1), 3));
        Assert.True(bytes.Add(new(255), 4));
        Assert.True(shorts.Add(new(-2), 5));

        Assert.True(longs.TryGetValue(new((1L << 40) + 1), out var value));
        Assert.Equal(2, value);
        Assert.False(longs.ContainsKey(new(1)));
        Assert.True(bytes.ContainsKey(new(255)));
        Assert.False(bytes.ContainsKey(new(254)));
        Assert.True(shorts.ContainsKey(new(-2)));
        longs.Destroy();
        bytes.Destroy();
        shorts.Destroy();
    }

    [Fact]
    public void GivenNumbersThatDifferOnlyInTheirUpperHalf_WhenTheyAreAdded_ThenTheyAreDifferentKeys()
    {
        var map = HashMapBounded.Create<HashKey<long>, int>(Memory.Allocator, 101);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(map.Add(new((long)i << 32), i));
        }

        Assert.True(map.Add(new(-1), -1));
        Assert.Equal(101, map.Count);
        Assert.True(map.TryGetValue(new(99L << 32), out var value));
        Assert.Equal(99, value);
        map.Destroy();
    }

    [Fact]
    public void GivenIntegersThatDifferOnlyInTheirUpperHalf_WhenTheyAreAdded_ThenTheyAreDifferentKeys()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 2);

        Assert.True(map.Add(new(1), 1));
        Assert.True(map.Add(new(1 + (1 << 16)), 2));

        Assert.Equal(2, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenShortsThatDifferOnlyInTheirUpperHalf_WhenTheyAreAdded_ThenTheyAreDifferentKeys()
    {
        var map = HashMapBounded.Create<HashKey<short>, int>(Memory.Allocator, 2);

        Assert.True(map.Add(new(1), 1));
        Assert.True(map.Add(new(1 + (1 << 8)), 2));

        Assert.Equal(2, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenNumbersWithTheSameHash_WhenTheyAreAdded_ThenTheyAreDifferentKeys()
    {
        const int First = 16091;
        const int Second = 94704;
        Assert.Equal(Hashing.Mix(First), Hashing.Mix(Second));
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 2);

        Assert.True(map.Add(new(First), 1));
        Assert.True(map.Add(new(Second), 2));

        Assert.Equal(2, map.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenNamesAsKeys_WhenANameIsSetAgain_ThenItsValueIsReplaced()
    {
        var map = HashMapBounded.Create<StringInline, int>(Memory.Allocator, 6);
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
        var map = HashMapBounded.Create<StringInline, int>(Memory.Allocator, 6);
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
    public void GivenAMapThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 64);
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

    private static int Use(HashMapBounded<HashKey<int>, int> map)
    {
        for (var i = 0; i < 64; i++)
        {
            _ = map.Set(new(i), i);
        }

        var sum = 0;
        foreach (var entry in map)
        {
            sum += entry.Value;
        }

        for (var i = 0; i < 64; i++)
        {
            _ = map.Remove(new(i));
        }

        for (var i = 0; i < 64; i++)
        {
            _ = map.Add(new(i), i);
        }

        sum += map.Count;
        map.Clear();
        return sum;
    }
}
