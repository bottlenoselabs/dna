// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MemoryStackTests : IDisposable
{
    private readonly MemoryAllocator _allocator;
    private readonly MemoryStack _stack;

    public MemoryStackTests()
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
    public void GivenLargeArraysOnOneStack_WhenTheyAreFilledInTurns_ThenEachHasItsItems()
    {
        const int capacity = 100_000;
        var arrays = new ArrayBounded<int>[4];
        for (var array = 0; array < arrays.Length; array++)
        {
            arrays[array] = _stack.CreateArrayBounded<int>(capacity);
            Assert.Equal(capacity, arrays[array].Capacity);
        }

        for (var i = 0; i < capacity; i++)
        {
            for (var array = 0; array < arrays.Length; array++)
            {
                _ = arrays[array].Add(array);
            }
        }

        for (var array = arrays.Length - 1; array >= 0; array--)
        {
            Assert.Equal(capacity, arrays[array].Count);
            Assert.False(arrays[array].AsSpan().ContainsAnyExcept(array));
            arrays[array].Destroy();
        }

        Assert.Empty(FailedChecks.Messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void GivenAFullArrayUnderAnother_WhenAnItemIsAdded_ThenItIsAProblemAndTheOneAboveStays(int capacity)
    {
        var under = _stack.CreateArrayBounded<int>(capacity);
        Fill(under, 1);
        var above = _stack.CreateArrayBounded<int>(1);
        Assert.True(above.Add(2));

        Assert.False(under.Add(3));

        Assert.Contains($"An ArrayBounded of {capacity} items is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.Equal(capacity, under.Count);
        Assert.Equal([2], above.AsSpan().ToArray());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void WhenAnArrayIsMadeWithACapacityThatNoneCanHave_ThenItIsAProblemAndItIsNotAlive(int capacity)
    {
        Assert.False(_stack.CreateArrayBounded<long>(capacity).IsAlive);

        Assert.Contains($"asked for a capacity of {capacity} items", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.True(_stack.CreateArrayBounded<long>(1).Add(1));
    }

    [Fact]
    public void GivenAStackWhoseMemoryWasUsed_WhenAFrozenArrayIsMadeThere_ThenAllItsItemsAreZeroAndCanChange()
    {
        var used = _stack.CreateArrayBounded<int>(5_000);
        Fill(used, 7);
        used.Destroy();

        var items = _stack.CreateArrayFrozen<int>(5_000);

        Assert.Equal(5_000, items.Count);
        Assert.False(items.AsSpan().ContainsAnyExcept(0));
        items[4_999] = 3;
        Assert.Equal(3, items.AsSpan()[^1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => items[5_000]);
        items.Destroy();
        Assert.False(items.IsAlive);
        Assert.Contains("The index 5000 is outside an array of 5000 items", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void WhenAFrozenArrayIsMadeWithACountThatNoneCanHave_ThenItIsAProblemAndItIsNotAlive(int count)
    {
        Assert.False(_stack.CreateArrayFrozen<long>(count).IsAlive);

        Assert.Contains($"An ArrayFrozen was asked for {count} items", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.True(_stack.CreateArrayFrozen<long>(0).IsAlive);
    }

    [Fact]
    public void GivenAFrozenArray_WhenOneThatDoesNotFitIsMadeAboveIt_ThenItIsAProblemAndOnlyTheFirstIsAlive()
    {
        var under = _stack.CreateArrayFrozen<byte>(1_000);

        Assert.False(_stack.CreateArrayFrozen<byte>(int.MaxValue - MemoryStackArray.SizeBytes).IsAlive);

        Assert.Contains("didn't fit on its MemoryStack", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.True(under.IsAlive);
    }

    [Fact]
    public void GivenAFrozenArrayUnderAnother_WhenItIsDestroyed_ThenItIsAProblemUntilTheOneAboveIsDestroyed()
    {
        var under = _stack.CreateArrayFrozen<int>(1);
        var above = _stack.CreateArrayFrozen<int>(1);
        above[0] = 1;

        under.Destroy();

        Assert.Contains("An ArrayFrozen was destroyed before what's above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.True(under.IsAlive);
        Assert.Equal([1], above.AsSpan().ToArray());
        above.Destroy();
        under.Destroy();
        Assert.False(under.IsAlive);
        _ = Assert.Single(FailedChecks.Messages);
    }

    [Fact]
    public void GivenADestroyedFrozenArrayWithAnotherOfItsSizeInItsPlace_WhenItIsUsed_ThenItIsAProblemAndTheOtherStays()
    {
        var destroyed = _stack.CreateArrayFrozen<int>(2);
        ref var place = ref destroyed[0];
        destroyed.Destroy();
        var items = _stack.CreateArrayFrozen<int>(2);
        items[0] = 2;
        Assert.True(Unsafe.AreSame(ref place, ref items[0]));

        Assert.False(destroyed.IsAlive);
        Assert.True(destroyed.AsSpan().IsEmpty);
        _ = Assert.Throws<IndexOutOfRangeException>(() => destroyed[0]);
        destroyed.Destroy();

        Assert.Equal([2, 0], items.AsSpan().ToArray());
        Assert.Equal(3, FailedChecks.Count("after it was destroyed"));
    }

    [Fact]
    public void WhenSmallArraysAreMadeOnAStack_ThenTheyFitInItsFirstPage()
    {
        var before = _allocator.AllocatedBytes;

        var under = _stack.CreateArrayBounded<int>(1);
        var above = _stack.CreateArrayBounded<int>(1);

        Assert.Equal(before, _allocator.AllocatedBytes);
        above.Destroy();
        under.Destroy();
    }

    [Fact]
    public void WhenArraysAreMadeAndDestroyedOneAfterAnother_ThenTheStackTakesNoMoreMemory()
    {
        const int capacity = 100;
        var before = _allocator.AllocatedBytes;

        for (var round = 0; round < 1_000; round++)
        {
            var items = _stack.CreateArrayBounded<int>(capacity);
            Assert.Equal(0, items.Count);
            Fill(items, round);
            items.Destroy();
        }

        Assert.Equal(before, _allocator.AllocatedBytes);
        Assert.Equal(1, _allocator.LiveCount);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenASmallStackWithArrays_WhenItIsDestroyed_ThenTheyAreNotAlive()
    {
        var stack = MemoryStack.Create(_allocator);
        var below = stack.CreateArrayBounded<int>(5_000);
        Fill(below, 1);
        var above = stack.CreateArrayBounded<int>(1);
        Assert.True(above.Add(1));

        stack.Destroy();

        Assert.False(below.IsAlive);
        Assert.False(above.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayWithAnItem_WhenItIsDestroyed_ThenItsItemIsOverwritten()
    {
        var items = _stack.CreateArrayBounded<int>(1);
        Assert.True(items.Add(1));
        var place = items.AsSpan();

        items.Destroy();

        unsafe
        {
            Assert.All(MemoryMarshal.AsBytes(place).ToArray(), static value => Assert.Equal(MemoryAllocatorFunctions.FreedPattern, value));
        }
    }

    [Fact]
    public void GivenAFrozenArray_WhenItIsDestroyed_ThenItsItemsAreOverwritten()
    {
        var items = _stack.CreateArrayFrozen<int>(4);
        var place = items.AsSpan();

        items.Destroy();

        unsafe
        {
            Assert.All(MemoryMarshal.AsBytes(place).ToArray(), static value => Assert.Equal(MemoryAllocatorFunctions.FreedPattern, value));
        }
    }

    [Fact]
    public void GivenADestroyedArrayWithAnotherInItsPlace_WhenItIsUsed_ThenItIsAProblemAndTheOtherStays()
    {
        var destroyed = _stack.CreateArrayBounded<int>(3);
        Assert.True(destroyed.Add(1));
        ref var place = ref destroyed[0];
        destroyed.Destroy();
        var items = _stack.CreateArrayBounded<int>(2);
        Assert.True(items.Add(2));
        Assert.True(Unsafe.AreSame(ref place, ref items[0]));

        Assert.False(destroyed.IsAlive);
        Assert.Equal(0, destroyed.Count);
        Assert.False(destroyed.Add(3));
        _ = Assert.Throws<IndexOutOfRangeException>(() => destroyed[0]);
        destroyed.Clear();
        destroyed.Destroy();

        Assert.Equal([2], items.AsSpan().ToArray());
        Assert.Equal(5, FailedChecks.Count("after it was destroyed"));
    }

    [Fact]
    public void GivenAnArrayUnderAnother_WhenItIsDestroyed_ThenItIsAProblemUntilTheOneAboveIsDestroyed()
    {
        var under = _stack.CreateArrayBounded<int>(1);
        var above = _stack.CreateArrayBounded<int>(1);
        Assert.True(above.Add(1));

        under.Destroy();

        Assert.Contains("before what's above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.True(under.IsAlive);
        Assert.Equal([1], above.AsSpan().ToArray());
        above.Destroy();
        under.Destroy();
        Assert.False(under.IsAlive);
        _ = Assert.Single(FailedChecks.Messages);
    }

    [Fact]
    public void GivenALargeStackWithArrays_WhenItIsDestroyed_ThenTheyAreTooAndItsMemoryIsGivenBack()
    {
        var before = Memory.GeneralBudget.Allocated;
        var stack = MemoryStack.Create(_allocator);
        var under = stack.CreateArrayBounded<int>(1_000_000);
        Fill(under, 7);
        ref var far = ref under[500_000];
        var above = stack.CreateArrayBounded<int>(1);
        Assert.InRange(Memory.GeneralBudget.Allocated - before, 4_000_000, 6_000_000);

        stack.Destroy();

        Assert.Equal(0, far);
        Assert.False(stack.IsAlive);
        Assert.False(under.IsAlive);
        Assert.False(above.IsAlive);
        Assert.Equal(before, Memory.GeneralBudget.Allocated);
        Assert.Equal(1, _allocator.LiveCount);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenArraysWhoseStackWasDestroyed_WhenTheyAreUsed_ThenItIsAProblem()
    {
        var stack = MemoryStack.Create(_allocator);
        var under = stack.CreateArrayBounded<int>(1_000_000);
        Fill(under, 7);
        var above = stack.CreateArrayBounded<int>(1);
        var frozen = stack.CreateArrayFrozen<int>(1);
        stack.Destroy();

        Assert.False(under.Add(1));
        _ = Assert.Single(FailedChecks.Messages);
        Assert.Equal(0, above.Count);
        Assert.False(above.Add(1));
        Assert.True(above.AsSpan().IsEmpty);
        above.Clear();
        above.Destroy();
        Assert.False(frozen.IsAlive);
        Assert.True(frozen.AsSpan().IsEmpty);
        frozen.Destroy();

        Assert.Equal(8, FailedChecks.Count("after it was destroyed"));
    }

    [Fact]
    public void GivenAnArrayOfADestroyedStack_WhenAnotherStackTakesItsMemory_ThenItIsStillNotAlive()
    {
        var stack = MemoryStack.Create(_allocator);
        var under = stack.CreateArrayBounded<int>(1_000_000);
        Fill(under, 7);
        ref var far = ref under[500_000];
        var above = stack.CreateArrayBounded<int>(1);
        stack.Destroy();

        var next = MemoryStack.Create(_allocator);
        var items = next.CreateArrayBounded<int>(2_000_000);
        Fill(items, 3);

        Assert.True(Unsafe.AreSame(ref far, ref items[500_000]));
        Assert.False(items.AsSpan().ContainsAnyExcept(3));
        Assert.False(above.IsAlive);
        next.Destroy();
        Assert.False(above.IsAlive);
    }

    [Fact]
    public void GivenANewStackAfterADestroyedOne_WhenTheOldOneIsUsed_ThenItIsAProblemAndTheNewOneStays()
    {
        var destroyed = MemoryStack.Create(_allocator);
        destroyed.Destroy();
        var next = MemoryStack.Create(_allocator);

        Assert.False(destroyed.CreateArrayBounded<int>(1).IsAlive);
        destroyed.Destroy();

        Assert.True(next.IsAlive);
        Assert.Equal(2, FailedChecks.Messages.Count);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("A MemoryStack was used before it was made", message, StringComparison.Ordinal));
        next.Destroy();
    }

    [Fact]
    public void WhenAnArrayIsMadeOnAStackThatWasNeverMade_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(default(MemoryStack).CreateArrayBounded<int>(1).IsAlive);

        Assert.Contains("A MemoryStack was used before it was made", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAStackThatWasNeverMadeIsDestroyed_ThenItIsNotAProblem()
    {
        default(MemoryStack).Destroy();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenAStackIsMadeFromAnAllocatorThatIsNotAlive_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(MemoryStack.Create(default).IsAlive);

        Assert.Contains("A memory allocator was used", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAStackWithArrays_WhenItIsCleared_ThenTheyAreNotAliveAndTheNextTakesTheirPlace()
    {
        var under = _stack.CreateArrayBounded<int>(2);
        Fill(under, 1);
        ref var place = ref under[0];
        var above = _stack.CreateArrayFrozen<int>(1);

        _stack.Clear();

        Assert.True(_stack.IsAlive);
        Assert.False(under.IsAlive);
        Assert.False(above.IsAlive);
        var items = _stack.CreateArrayBounded<int>(1);
        Assert.True(items.Add(2));
        Assert.True(Unsafe.AreSame(ref place, ref items[0]));
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayWhoseStackWasCleared_WhenItIsUsed_ThenItIsAProblemAndTheOneInItsPlaceStays()
    {
        var cleared = _stack.CreateArrayBounded<int>(1);
        _stack.Clear();
        var items = _stack.CreateArrayBounded<int>(1);
        Assert.True(items.Add(2));

        Assert.False(cleared.Add(1));
        Assert.True(cleared.AsSpan().IsEmpty);
        cleared.Destroy();

        Assert.Equal([2], items.AsSpan().ToArray());
        Assert.Equal(3, FailedChecks.Count("after it was destroyed"));
    }

    [Fact]
    public void WhenALargeStackIsFilledAndClearedManyTimes_ThenItKeepsTheMemoryOfTheFirstTime()
    {
        const int capacity = 100_000;
        Fill(_stack.CreateArrayBounded<int>(capacity), 1);
        Fill(_stack.CreateArrayBounded<int>(capacity), 1);
        var allocatedBytes = _allocator.AllocatedBytes;

        for (var round = 0; round < 100; round++)
        {
            _stack.Clear();
            Assert.Equal(allocatedBytes, _allocator.AllocatedBytes);
            Fill(_stack.CreateArrayBounded<int>(capacity), round);
            Fill(_stack.CreateArrayBounded<int>(capacity), round);
        }

        Assert.Equal(allocatedBytes, _allocator.AllocatedBytes);
        Assert.Equal(1, _allocator.LiveCount);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenAStackThatIsNotAliveIsCleared_ThenItIsAProblem()
    {
        var destroyed = MemoryStack.Create(_allocator);
        destroyed.Destroy();

        destroyed.Clear();
        default(MemoryStack).Clear();

        Assert.Equal(2, FailedChecks.Count("A MemoryStack was used before it was made"));
    }

    [Fact]
    public void GivenAnyNumberOfBytesOnAStack_WhenAVectorIsAddedAboveThem_ThenItIsAligned()
    {
        for (var count = 0; count < 20; count++)
        {
            var bytes = _stack.CreateArrayBounded<byte>(count);

            var vectors = _stack.CreateArrayBounded<Vector128<float>>(1);
            Assert.True(vectors.Add(Vector128.Create(1f)));

            unsafe
            {
                Assert.Equal(0, (nint)Unsafe.AsPointer(ref vectors[0]) % 16);
            }

            vectors.Destroy();
            bytes.Destroy();
        }

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAStackWithArraysThatIsNotDestroyed_WhenItsAllocatorIs_ThenItIsOneLeak()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Leaking"u8);
        var stack = MemoryStack.Create(allocator);
        _ = stack.CreateArrayBounded<int>(1);
        _ = stack.CreateArrayBounded<int>(1);

        allocator.Destroy();

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains("'Leaking' was destroyed with 1 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(MemoryStackTests) + ".cs", message, StringComparison.Ordinal);
    }

    private static void Fill(ArrayBounded<int> items, int value)
    {
        while (items.Count < items.Capacity)
        {
            _ = items.Add(value);
        }
    }
}
