// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Runtime.Tests;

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
    public void GivenAFullFixedMap_WhenAnotherKeyIsSetOrAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        var map = HashMapFixed.Create<int, int, HashKey<int>>(Memory.Allocator, 1);
        Assert.True(map.Set(1, 10));

        Assert.False(map.Set(2, 20));
        Assert.False(map.Add(2, 20));

        Assert.Equal(1, map.Count);
        Assert.False(map.ContainsKey(2));
        Assert.True(map.TryGetValue(1, out var value));
        Assert.Equal(10, value);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("HashSetFixed of 1 items is full", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
        map.Destroy();
    }

    [Fact]
    public void GivenAFullFixedSet_WhenItemsAreAdded_ThenOnlyANewOneIsAProblemAndNothingIsAdded()
    {
        var set = HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, 1);
        Assert.True(set.Add(1));

        Assert.False(set.Add(1));
        Assert.Empty(FailedChecks.Messages);
        Assert.False(set.Add(2));

        Assert.Equal(1, set.Count);
        Assert.True(set.Contains(1));
        Assert.False(set.Contains(2));
        Assert.Contains("HashSetFixed of 1 items is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        set.Destroy();
    }

    [Fact]
    public void GivenAFullDeque_WhenAnItemIsPushed_ThenItIsAProblemAndNothingIsPushed()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 1);
        Assert.True(deque.PushBack(1));

        Assert.False(deque.PushBack(2));
        Assert.False(deque.PushFront(2));

        Assert.Equal(1, deque.Count);
        Assert.Equal(1, deque.PeekFront());
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("is full", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
        deque.Destroy();
    }

    [Fact]
    public void GivenAnEmptyDeque_WhenAnItemIsPopped_ThenItIsAProblem()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 1);

        Assert.Equal(0, deque.PopFront());
        Assert.Equal(0, deque.PopBack());

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("empty DequeFixed", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
        deque.Destroy();
    }

    [Fact]
    public void GivenAnEmptyDynamicDeque_WhenAnItemIsPopped_ThenItIsAProblem()
    {
        var deque = DequeDynamic.Create<int>(Memory.Allocator);

        Assert.Equal(0, deque.PopFront());
        Assert.Equal(0, deque.PopBack());

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("empty DequeDynamic", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
        deque.Destroy();
    }

    [Fact]
    public void WhenAnItemOutsideADequeIsRead_ThenItIsAProblem()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 2);
        Assert.True(deque.PushBack(1));

        _ = Assert.Throws<NullReferenceException>(() => deque[1]);

        Assert.Contains("The index", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        deque.Destroy();
    }

    [Fact]
    public void GivenAFullPool_WhenAnItemIsAdded_ThenItIsAProblemAndNothingIsAdded()
    {
        var pool = ObjectPool.Create<int>(Memory.Allocator, 1);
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
        var pool = ObjectPool.Create<int>(Memory.Allocator, 1);
        var removed = pool.Add(1);
        Assert.True(pool.Remove(removed));
        _ = pool.Add(2);

        _ = Assert.Throws<NullReferenceException>(() => pool.Get(removed));

        Assert.Contains("an item that it doesn't have", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        pool.Destroy();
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
    public void GivenAFullFixedQueue_WhenAnItemIsEnqueued_ThenItIsAProblemAndNothingIsEnqueued()
    {
        var queue = QueueFixed.Create<int>(Memory.Allocator, 1);
        Assert.True(queue.Enqueue(1));

        Assert.False(queue.Enqueue(2));

        Assert.Equal(1, queue.Count);
        Assert.Contains("is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        queue.Destroy();
    }

    [Fact]
    public void GivenAnEmptyQueue_WhenAnItemIsDequeued_ThenItIsAProblem()
    {
        var queue = QueueDynamic.Create<int>(Memory.Allocator);

        Assert.Equal(0, queue.Dequeue());

        Assert.Contains("empty QueueDynamic", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        queue.Destroy();
    }

    [Fact]
    public void WhenACollectionIsMadeWithANegativeCapacity_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(ArrayBounded.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(ArrayFrozen.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(QueueFixed.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(QueueDynamic.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(DequeFixed.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(DequeDynamic.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(ObjectPool.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator, -1).IsAlive);
        Assert.False(HashMapFixed.Create<int, int, HashKey<int>>(Memory.Allocator, -1).IsAlive);
        Assert.False(HashSetDynamic.Create<int, HashKey<int>>(Memory.Allocator, -1).IsAlive);
        Assert.False(HashSetFixed.Create<int, HashKey<int>>(Memory.Allocator, -1).IsAlive);

        Assert.Equal(11, FailedChecks.Messages.Count);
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
        _ = Assert.Throws<NullReferenceException>(static () => default(QueueFixed<int>).Enqueue(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(QueueDynamic<int>).Enqueue(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(DequeFixed<int>).PushBack(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(DequeDynamic<int>).PushBack(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(ObjectPool<int>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(HashMapDynamic<int, int, HashKey<int>>).Set(1, 1));
        _ = Assert.Throws<NullReferenceException>(static () => default(HashMapFixed<int, int, HashKey<int>>).Set(1, 1));
        _ = Assert.Throws<NullReferenceException>(static () => default(HashSetDynamic<int, HashKey<int>>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(HashSetFixed<int, HashKey<int>>).Add(1));

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("was used before it was made", message, StringComparison.Ordinal));
        Assert.Equal(13, FailedChecks.Messages.Count);
    }

    [Fact]
    public void WhenACollectionThatWasNeverMadeIsDestroyed_ThenItIsNotAProblem()
    {
        default(ArrayBounded<int>).Destroy();
        default(ArrayDynamic<int>).Destroy();
        default(ArrayFrozen<int>).Destroy();
        default(QueueFixed<int>).Destroy();
        default(QueueDynamic<int>).Destroy();
        default(DequeFixed<int>).Destroy();
        default(DequeDynamic<int>).Destroy();
        default(ObjectPool<int>).Destroy();
        default(HashMapDynamic<int, int, HashKey<int>>).Destroy();
        default(HashMapFixed<int, int, HashKey<int>>).Destroy();
        default(HashSetDynamic<int, HashKey<int>>).Destroy();
        default(HashSetFixed<int, HashKey<int>>).Destroy();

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

        Assert.True(frozen.AsSpan().IsEmpty);
        _ = Assert.Throws<IndexOutOfRangeException>(() => frozen[0]);
        Assert.True(bounded.AsSpan().IsEmpty);
        _ = Assert.Throws<IndexOutOfRangeException>(() => bounded[0]);
        Assert.False(bounded.Add(2));
        Assert.Equal(0, bounded.Count);
        bounded.Clear();

        Assert.Equal(7, FailedChecks.Messages.Count(static message => message.Contains("after it was destroyed", StringComparison.Ordinal)));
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
        var queue = QueueDynamic.Create<int>(allocator, 1);
        var fixedQueue = QueueFixed.Create<int>(allocator, 100);
        var deque = DequeFixed.Create<int>(allocator, 100);
        var dynamicDeque = DequeDynamic.Create<int>(allocator, 1);
        var pool = ObjectPool.Create<int>(allocator, 100);
        var map = HashMapDynamic.Create<int, int, HashKey<int>>(allocator, 1);
        var fixedMap = HashMapFixed.Create<int, int, HashKey<int>>(allocator, 100);
        var set = HashSetDynamic.Create<int, HashKey<int>>(allocator, 1);
        var fixedSet = HashSetFixed.Create<int, HashKey<int>>(allocator, 100);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(array.Add(i));
            Assert.True(bounded.Add(i));
            Assert.True(queue.Enqueue(i));
            Assert.True(fixedQueue.Enqueue(i));
            Assert.True(deque.PushFront(i));
            Assert.True(dynamicDeque.PushFront(i));
            Assert.False(pool.Add(i).IsNone);
            Assert.True(map.Set(i, i));
            Assert.True(fixedMap.Set(i, i));
            Assert.True(set.Add(i));
            Assert.True(fixedSet.Add(i));
        }

        array.Destroy();
        frozen.Destroy();
        bounded.Destroy();
        queue.Destroy();
        fixedQueue.Destroy();
        deque.Destroy();
        dynamicDeque.Destroy();
        pool.Destroy();
        map.Destroy();
        fixedMap.Destroy();
        set.Destroy();
        fixedSet.Destroy();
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
        var map = HashMapDynamic.Create<Guid, int, HashKey<Guid>>(Memory.Allocator);

        _ = map.Add(Guid.Empty, 1);

        Assert.Contains("was given a type of 16 bytes", FailedChecks.Messages.First(), StringComparison.Ordinal);
        map.Destroy();
    }

    private static unsafe uint GetGeneration(ref int firstItem)
    {
        return ((MemoryStackArray*)Unsafe.AsPointer(ref firstItem) - 1)->Generation;
    }
}
