// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryStackMapTests : IDisposable
{
    private readonly MemoryAllocator _allocator;
    private readonly MemoryStack _stack;

    public MemoryStackMapTests()
    {
        FailedChecks.Capture();
        _allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Stacks"u8);
        _stack = MemoryStack.Create(_allocator);
    }

    public void Dispose()
    {
        if (_stack.IsAlive)
        {
            _stack.Destroy();
        }

        _allocator.Destroy();
        FailedChecks.Release();
    }

    [Fact]
    public void GivenAStackWhoseMemoryWasUsed_WhenAMapIsMadeThere_ThenItIsEmptyAndFillsToItsCapacity()
    {
        const int capacity = 1000;
        var used = _stack.CreateArrayFrozen<byte>(1 << 16);
        used.AsSpan().Fill(byte.MaxValue);
        used.Destroy();

        var map = _stack.CreateHashMapBounded<HashKey<int>, int>(capacity);

        Assert.True(map.IsAlive);
        Assert.True(map.IsEmpty);
        Assert.Equal(capacity, map.Capacity);
        Assert.False(map.ContainsKey(new(-1)));
        for (var i = 0; i < capacity; i++)
        {
            Assert.True(map.Add(new(i), i * 10));
        }

        Assert.True(map.IsFull);
        for (var i = 0; i < capacity; i++)
        {
            Assert.True(map.TryGetValue(new(i), out var value));
            Assert.Equal(i * 10, value);
        }

        map.Destroy();
        Assert.False(map.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAMapBetweenTwoArrays_WhenItIsFilled_ThenTheArraysKeepTheirItems()
    {
        var under = _stack.CreateArrayFrozen<int>(5);
        var map = _stack.CreateHashMapBounded<HashKey<int>, int>(100);
        var above = _stack.CreateArrayFrozen<int>(5);
        under.AsSpan().Fill(1);
        above.AsSpan().Fill(2);

        for (var i = 0; i < 100; i++)
        {
            Assert.True(map.Add(new(i), -1));
        }

        Assert.False(under.AsSpan().ContainsAnyExcept(1));
        Assert.False(above.AsSpan().ContainsAnyExcept(2));
        above.Destroy();
        map.Destroy();
        under.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAMapUnderAnArray_WhenItIsDestroyed_ThenItIsAProblemUntilTheArrayIsDestroyed()
    {
        var map = _stack.CreateHashMapBounded<HashKey<int>, int>(4);
        Assert.True(map.Add(new(1), 10));
        var above = _stack.CreateArrayBounded<int>(1);

        map.Destroy();

        Assert.Contains("before what's above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.Equal(1, map.Count);
        above.Destroy();
        map.Destroy();
        Assert.False(map.IsAlive);
        _ = Assert.Single(FailedChecks.Messages);
    }

    [Fact]
    public void GivenADestroyedMapWithAnotherInItsPlace_WhenItIsUsed_ThenItIsAProblemAndTheOtherStays()
    {
        var destroyed = _stack.CreateHashMapBounded<HashKey<int>, int>(4);
        destroyed.Destroy();
        var other = _stack.CreateHashMapBounded<HashKey<int>, int>(4);
        Assert.True(other.Add(new(1), 10));

        _ = Assert.Throws<NullReferenceException>(() => destroyed.Set(new(1), 20));
        destroyed.Destroy();

        Assert.Equal(2, FailedChecks.Count("after it was destroyed"));
        Assert.False(destroyed.IsAlive);
        Assert.True(other.TryGetValue(new(1), out var value));
        Assert.Equal(10, value);
    }

    [Fact]
    public void GivenAMapWithAnItem_WhenItIsDestroyed_ThenAllItsMemoryIsOverwritten()
    {
        var map = _stack.CreateHashMapBounded<HashKey<int>, int>(4);
        Assert.True(map.Add(new(1), 10));
        unsafe
        {
            var place = MemoryMarshal.AsBytes(HashMapFunctions.GetEntries<HashKey<int>, int>(_stack.TopArray));

            map.Destroy();

            Assert.All(place.ToArray(), static value => Assert.Equal(MemoryAllocatorFunctions.FreedPattern, value));
        }
    }

    [Fact]
    public void GivenAMapOnAStack_WhenTheStackIsDestroyed_ThenTheMapIsNotAlive()
    {
        var map = _stack.CreateHashMapBounded<HashKey<int>, int>(4);

        _stack.Destroy();

        Assert.False(map.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(200_000_000)]
    public void WhenAMapIsMadeWithACapacityThatNoneCanHave_ThenItIsAProblemAndItIsNotAlive(int capacity)
    {
        var map = _stack.CreateHashMapBounded<HashKey<int>, int>(capacity);

        Assert.False(map.IsAlive);
        Assert.Contains("A HashMapBounded was asked for a capacity", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAMapIsMadeOnAStackThatWasNeverMade_ThenItIsAProblemAndItIsNotAlive()
    {
        var map = default(MemoryStack).CreateHashMapBounded<HashKey<int>, int>(4);

        Assert.False(map.IsAlive);
        _ = Assert.Single(FailedChecks.Messages);
    }
}
