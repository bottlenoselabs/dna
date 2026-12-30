// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class CollectionCheckTests : IDisposable
{
    public CollectionCheckTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void GivenAFullBoundedArray_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        var items = ArrayBounded.Create<int>(Memory.Allocator, 1);
        Assert.True(items.Add(1));

        Assert.False(items.Add(2));

        Assert.Equal([1], items.AsSpan().ToArray());
        Assert.Contains("is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public void GivenABoundedArrayWithTooLittleRoom_WhenManyItemsAreAdded_ThenItIsAProblemAndNoneIsAdded()
    {
        var items = ArrayBounded.Create<int>(Memory.Allocator, 3);
        _ = items.Add(1);

        Assert.False(items.AddRange([2, 3, 4]));

        Assert.Equal([1], items.AsSpan().ToArray());
        Assert.Contains("no room for 3 more", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        items.Destroy();
    }

    [Fact]
    public void GivenAFullInlineArray_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        var owner = new NumbersOwner { After = 5 };
        for (var i = 0; i < 4; i++)
        {
            Assert.True(owner.Numbers.Add(i));
        }

        Assert.False(owner.Numbers.Add(4));

        Assert.Equal([0, 1, 2, 3], owner.Numbers.AsSpan().ToArray());
        Assert.Equal(5, owner.After);
        Assert.Contains("is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFullMap_WhenAnotherKeyIsSetOrAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 1);
        Assert.True(map.Set(new(1), 10));

        Assert.False(map.Set(new(2), 20));
        Assert.False(map.Add(new(2), 20));

        Assert.Equal(1, map.Count);
        Assert.False(map.ContainsKey(new(2)));
        Assert.True(map.TryGetValue(new(1), out var value));
        Assert.Equal(10, value);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("HashMapBounded of 1 items is full", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAFullPool_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var first = pool.Add(1);

        Assert.True(pool.Add(2).IsNone);

        Assert.Equal(1, pool.Get(first));
        Assert.Equal(1, pool.Count);
        Assert.Contains("is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        pool.Destroy();
    }

    [Fact]
    public void GivenARemovedItem_WhenThePoolIsAskedForIt_ThenItIsAProblem()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var removed = pool.Add(1);
        Assert.True(pool.Remove(removed));
        _ = pool.Add(2);

        _ = Assert.Throws<NullReferenceException>(() => pool.Get(removed));

        Assert.Contains("an item that it doesn't have", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        pool.Destroy();
    }

    [Fact]
    public void GivenAnIdOfAnotherPool_WhenThePoolIsAskedForIt_ThenItIsAProblem()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var other = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        _ = pool.Add(1);
        var otherId = other.Add(2);

        _ = Assert.Throws<NullReferenceException>(() => pool.Get(otherId));

        Assert.Contains("from another ObjectPoolBounded", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        pool.Destroy();
        other.Destroy();
    }

    [Fact]
    public void WhenAnItemIsRemovedOrInsertedOutsideAnArray_ThenItIsAProblemAndTheCountStays()
    {
        var items = ArrayDynamic.Create<int>(Memory.Allocator);
        var bounded = ArrayBounded.Create<int>(Memory.Allocator, 2);
        var inline = default(ArrayBoundedInline<int, FourNumbers>);
        Assert.True(items.Add(1));
        Assert.True(bounded.Add(1));
        Assert.True(inline.Add(1));

        items.RemoveAt(1);
        Assert.False(items.Insert(2, 1));
        bounded.RemoveAt(1);
        Assert.False(bounded.Insert(2, 1));
        inline.RemoveAt(1);

        Assert.Equal(1, items.Count);
        Assert.Equal(1, bounded.Count);
        Assert.Equal(1, inline.Count);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("The index", message, StringComparison.Ordinal));
        Assert.Equal(5, FailedChecks.Messages.Count);
        items.Destroy();
        bounded.Destroy();
    }

    [Fact]
    public void WhenAnItemOutsideAnArrayIsRead_ThenItIsAProblem()
    {
        var items = ArrayBounded.Create<int>(Memory.Allocator, 4);
        var grown = ArrayDynamic.Create<int>(Memory.Allocator);
        var frozen = ArrayFrozen.Create<int>(Memory.Allocator, 1);
        var inline = default(ArrayBoundedInline<int, FourNumbers>);
        Assert.True(items.Add(1));
        Assert.True(grown.Add(1));
        Assert.True(inline.Add(1));

        _ = Assert.Throws<IndexOutOfRangeException>(() => items[1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => items[4]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => items[-1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => grown[1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => grown[4]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => frozen[1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => frozen[-1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => inline[1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => inline[4]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => inline[-1]);

        Assert.Equal(1, items[0]);
        Assert.Equal(1, grown[0]);
        Assert.Equal(1, inline[0]);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("The index", message, StringComparison.Ordinal));
        Assert.Equal(10, FailedChecks.Messages.Count);
        items.Destroy();
        grown.Destroy();
        frozen.Destroy();
    }

    [Fact]
    public void GivenAFullQueue_WhenAnItemIsEnqueued_ThenItIsAProblemAndNothingIsEnqueued()
    {
        var owner = new QueueOwner { After = 5 };
        for (var i = 0; i < 3; i++)
        {
            Assert.True(owner.Numbers.Enqueue(i));
        }

        Assert.False(owner.Numbers.Enqueue(3));

        Assert.Equal(3, owner.Numbers.Count);
        Assert.Equal(0, owner.Numbers.Peek());
        Assert.Equal(2, owner.Numbers.PeekBack());
        Assert.Equal(5, owner.After);
        Assert.Contains("is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnEmptyQueue_WhenAnItemIsDequeued_ThenItIsAProblemAndItStaysEmpty()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);
        Assert.True(queue.Enqueue(1));
        _ = queue.Dequeue();

        Assert.Equal(0, queue.Dequeue());

        Assert.Equal(0, queue.Count);
        Assert.Contains("was dequeued from", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnEmptyQueue_WhenItIsPeekedAt_ThenItIsAProblem()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);

        _ = queue.Peek();
        _ = queue.PeekBack();

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("was peeked at", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
    }

    [Fact]
    public void WhenAnItemOutsideAQueueIsRead_ThenItIsAProblem()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);
        Assert.True(queue.Enqueue(1));

        _ = Assert.Throws<IndexOutOfRangeException>(() => queue[1]);
        _ = Assert.Throws<IndexOutOfRangeException>(() => queue[-1]);

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("The index", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
    }

    [Fact]
    public void WhenACollectionIsMadeWithANegativeCapacity_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(ArrayBounded.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(ArrayFrozen.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(ObjectPoolBounded.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, -1).IsAlive);

        Assert.Equal(4, FailedChecks.Messages.Count);
    }

    [Fact]
    public void WhenAnArrayThatIsTooLargeIsMade_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(ArrayBounded.Create<byte>(Memory.Allocator, int.MaxValue - MemoryStackArray.SizeBytes + 1).IsAlive);
        Assert.False(ArrayBounded.Create<byte>(Memory.Allocator, int.MaxValue).IsAlive);
        Assert.False(ArrayBounded.Create<long>(Memory.Allocator, int.MaxValue).IsAlive);
        Assert.False(ArrayFrozen.Create<byte>(Memory.Allocator, int.MaxValue - MemoryStackArray.SizeBytes + 1).IsAlive);
        Assert.False(ArrayFrozen.Create<byte>(Memory.Allocator, int.MaxValue).IsAlive);
        Assert.False(ArrayFrozen.Create<long>(Memory.Allocator, int.MaxValue).IsAlive);

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("An Array", message, StringComparison.Ordinal));
        Assert.Equal(6, FailedChecks.Messages.Count);
    }

    [Fact]
    public void WhenAMapThatIsTooLargeIsMade_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 200_000_000).IsAlive);

        Assert.Contains("a capacity of 200000000 items", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAnArrayIsMadeFromAnAllocatorThatIsNotAlive_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(ArrayBounded.Create<int>(default, 1).IsAlive);
        Assert.False(ArrayFrozen.Create<int>(default, 1).IsAlive);
        Assert.False(ArrayDynamic.Create<int>(default).IsAlive);

        Assert.Equal(3, FailedChecks.Messages.Count);
    }

    [Fact]
    public void WhenACollectionThatWasNeverMadeIsUsed_ThenItIsAProblem()
    {
        Assert.False(default(ArrayBounded<int>).Add(1));
        Assert.Equal(0, default(ArrayBounded<int>).Count);
        Assert.True(default(ArrayFrozen<int>).AsSpan().IsEmpty);
        Assert.False(default(ArrayDynamic<int>).Add(1));
        Assert.Equal(4, FailedChecks.Messages.Count);
        _ = Assert.Throws<NullReferenceException>(static () => default(ObjectPoolBounded<int>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(HashMapBounded<HashKey<int>, int>).Set(new(1), 1));

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("was used before it was made", message, StringComparison.Ordinal));
        Assert.Equal(6, FailedChecks.Messages.Count);
    }

    [Fact]
    public void WhenACollectionThatWasNeverMadeIsDestroyed_ThenItIsNotAProblem()
    {
        default(ArrayBounded<int>).Destroy();
        default(ArrayDynamic<int>).Destroy();
        default(ArrayFrozen<int>).Destroy();
        default(ObjectPoolBounded<int>).Destroy();
        default(HashMapBounded<HashKey<int>, int>).Destroy();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenADestroyedArray_WhenItIsUsed_ThenItIsAProblem()
    {
        var frozen = ArrayFrozen.Create<int>(Memory.Allocator, 3);
        var bounded = ArrayBounded.Create<int>(Memory.Allocator, 3);
        Assert.True(bounded.Add(1));
        frozen.Destroy();
        bounded.Destroy();

        Assert.False(frozen.IsAlive);
        Assert.False(bounded.IsAlive);
        Assert.True(frozen.AsSpan().IsEmpty);
        _ = Assert.Throws<IndexOutOfRangeException>(() => frozen[0]);
        Assert.True(bounded.AsSpan().IsEmpty);
        _ = Assert.Throws<IndexOutOfRangeException>(() => bounded[0]);
        Assert.False(bounded.Add(2));
        Assert.Equal(0, bounded.Count);
        bounded.Clear();

        Assert.Equal(7, FailedChecks.Count("after it was destroyed"));
    }

    [Fact]
    public void GivenADestroyedArray_WhenItIsDestroyedAgain_ThenItIsAProblem()
    {
        var frozen = ArrayFrozen.Create<int>(Memory.Allocator, 3);
        var bounded = ArrayBounded.Create<int>(Memory.Allocator, 3);
        var dynamic = ArrayDynamic.Create<int>(Memory.Allocator);
        frozen.Destroy();
        bounded.Destroy();
        dynamic.Destroy();

        frozen.Destroy();
        bounded.Destroy();
        dynamic.Destroy();

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("after it was destroyed", message, StringComparison.Ordinal));
        Assert.Equal(3, FailedChecks.Messages.Count);
    }

    [Fact]
    public void GivenADestroyedPool_WhenItIsUsed_ThenItIsAProblem()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 3);
        var id = pool.Add(1);
        pool.Destroy();

        Assert.False(pool.IsAlive);
        _ = Assert.Throws<NullReferenceException>(() => pool.Contains(id));
        _ = Assert.Throws<NullReferenceException>(() => pool.Add(2));
        _ = Assert.Throws<NullReferenceException>(() => pool.Count);
        Assert.Equal(3, FailedChecks.Count("after it was destroyed"));
    }

    [Fact]
    public void GivenADestroyedMap_WhenItIsUsed_ThenItIsAProblem()
    {
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 3);
        Assert.True(map.Add(new(1), 1));
        map.Destroy();

        Assert.False(map.IsAlive);
        _ = Assert.Throws<NullReferenceException>(() => map.ContainsKey(new(1)));
        _ = Assert.Throws<NullReferenceException>(() => map.Set(new(2), 2));
        _ = Assert.Throws<NullReferenceException>(() => map.Count);
        Assert.Equal(3, FailedChecks.Count("after it was destroyed"));
    }

    [Fact]
    public void GivenADestroyedPoolAndMap_WhenTheyAreDestroyedAgain_ThenItIsAProblem()
    {
        var pool = ObjectPoolBounded.Create<int>(Memory.Allocator, 3);
        var map = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 3);
        pool.Destroy();
        map.Destroy();

        pool.Destroy();
        map.Destroy();

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("after it was destroyed", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
    }

    [Fact]
    public void GivenADestroyedPoolAndMapWhoseAllocatorIsToo_WhenTheyAreDestroyedAgain_ThenItIsNotAProblem()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Collections"u8);
        var pool = ObjectPoolBounded.Create<int>(allocator, 1);
        var map = HashMapBounded.Create<HashKey<int>, int>(allocator, 1);
        pool.Destroy();
        map.Destroy();
        allocator.Destroy();

        pool.Destroy();
        map.Destroy();

        Assert.False(pool.IsAlive);
        Assert.False(map.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenArraysAreMade_ThenEachHasAGenerationOfItsOwn()
    {
        var first = ArrayBounded.Create<int>(Memory.Allocator, 1);
        var second = ArrayBounded.Create<int>(Memory.Allocator, 1);

        Assert.True(first.IsAlive);
        Assert.True(second.IsAlive);
        Assert.True(first.Add(1));
        Assert.True(second.Add(1));

        Assert.NotEqual(GetGeneration(ref first[0]), GetGeneration(ref second[0]));
        first.Destroy();
        second.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenPoolsAndMapsAreMade_ThenEachHasAGenerationOfItsOwn()
    {
        var firstPool = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var secondPool = ObjectPoolBounded.Create<int>(Memory.Allocator, 1);
        var firstMap = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 1);
        var secondMap = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 1);

        Assert.NotEqual(GetHandleGeneration(firstPool), GetHandleGeneration(secondPool));
        Assert.NotEqual(GetHandleGeneration(firstMap), GetHandleGeneration(secondMap));
        firstPool.Destroy();
        secondPool.Destroy();
        firstMap.Destroy();
        secondMap.Destroy();
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenAnArrayIsMade_ThenItsAllocatorLendsMemoryForItsHeaderAndItsItems()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Arrays"u8);

        var frozen = ArrayFrozen.Create<int>(allocator, 100);
        Assert.Equal(448, allocator.AllocatedBytes);
        var bounded = ArrayBounded.Create<int>(allocator, 100);
        Assert.Equal(448 + 448, allocator.AllocatedBytes);

        frozen.Destroy();
        bounded.Destroy();
        allocator.Destroy();
    }

    [Fact]
    public void GivenDestroyedArraysWhoseAllocatorIsToo_WhenTheyAreDestroyedAgain_ThenItIsNotAProblem()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Arrays"u8);
        var frozen = ArrayFrozen.Create<int>(allocator, 1);
        var bounded = ArrayBounded.Create<int>(allocator, 1);
        frozen.Destroy();
        bounded.Destroy();
        allocator.Destroy();

        Assert.False(frozen.IsAlive);
        Assert.False(bounded.IsAlive);
        frozen.Destroy();
        bounded.Destroy();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenCollectionsWithItems_WhenTheyAreDestroyed_ThenTheyGiveTheirMemoryBack()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Collections"u8);
        var array = ArrayDynamic.Create<int>(allocator);
        var frozen = ArrayFrozen.Create<int>(allocator, 100);
        var bounded = ArrayBounded.Create<int>(allocator, 100);
        var pool = ObjectPoolBounded.Create<int>(allocator, 100);
        var map = HashMapBounded.Create<HashKey<int>, int>(allocator, 100);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(array.Add(i));
            Assert.True(bounded.Add(i));
            Assert.False(pool.Add(i).IsNone);
            Assert.True(map.Set(new(i), i));
        }

        array.Destroy();
        frozen.Destroy();
        bounded.Destroy();
        pool.Destroy();
        map.Destroy();
        allocator.Destroy();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenCollectionsThatAreNotDestroyed_WhenTheirAllocatorIs_ThenTheyAreLeaks()
    {
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Collections"u8);
        _ = ArrayDynamic.Create<int>(allocator);
        _ = ArrayFrozen.Create<int>(allocator, 1);
        _ = ArrayBounded.Create<int>(allocator, 1);

        allocator.Destroy();

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains("'Collections' was destroyed with 3 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(CollectionCheckTests) + ".cs", message, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(ArrayFrozen), message, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(ArrayBounded), message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAHashKeyIsUsedForALargerType_ThenItIsAProblem()
    {
        var map = HashMapBounded.Create<HashKey<Guid>, int>(Memory.Allocator, 1);

        _ = map.Add(new(Guid.Empty), 1);

        Assert.Contains("was given a type of 16 bytes", FailedChecks.Messages[0], StringComparison.Ordinal);
        map.Destroy();
    }

    [Fact]
    public void WhenAHashKeyIsUsedForATypeOfThreeBytes_ThenItIsAProblem()
    {
        var map = HashMapBounded.Create<HashKey<ThreeBytes>, int>(Memory.Allocator, 1);

        _ = map.Add(default, 1);

        Assert.Contains("was given a type of 3 bytes", FailedChecks.Messages[0], StringComparison.Ordinal);
        map.Destroy();
    }

    private static uint GetHandleGeneration<T>(T collection)
        where T : unmanaged
    {
        unsafe
        {
            return MemoryMarshal.Cast<T, uint>(new ReadOnlySpan<T>(in collection))[^2];
        }
    }

    private static uint GetGeneration(ref int firstItem)
    {
        unsafe
        {
            return ((MemoryStackArray*)Unsafe.AsPointer(ref firstItem) - 1)->Generation;
        }
    }
}
