// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class CollectionCheckTests : IDisposable
{
    public CollectionCheckTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Fact]
    public void AFullFixedArrayAddsNothing()
    {
        var items = ArrayFixed.Create<int>(Memory.Allocator, 1);
        Assert.True(items.Add(1));

        Assert.False(items.Add(2));
        Assert.False(items.Insert(0, 2));

        Assert.Equal([1], items.AsSpan().ToArray());
        Assert.All(LogMessages.Messages, static message => Assert.Contains("is full", message, StringComparison.Ordinal));
        Assert.Equal(2, LogMessages.Messages.Count);
        items.Destroy();
    }

    [Fact]
    public void AFullDequePushesNothing()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 1);
        Assert.True(deque.PushBack(1));

        Assert.False(deque.PushBack(2));
        Assert.False(deque.PushFront(2));

        Assert.Equal(1, deque.Count);
        Assert.Equal(1, deque.PeekFront());
        Assert.All(LogMessages.Messages, static message => Assert.Contains("is full", message, StringComparison.Ordinal));
        Assert.Equal(2, LogMessages.Messages.Count);
        deque.Destroy();
    }

    [Fact]
    public void PoppingFromAnEmptyDequeIsAProblem()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 1);

        Assert.Equal(0, deque.PopFront());
        Assert.Equal(0, deque.PopBack());

        Assert.All(LogMessages.Messages, static message => Assert.Contains("empty DequeFixed", message, StringComparison.Ordinal));
        Assert.Equal(2, LogMessages.Messages.Count);
        deque.Destroy();
    }

    [Fact]
    public void PoppingFromAnEmptyDynamicDequeIsAProblem()
    {
        var deque = DequeDynamic.Create<int>(Memory.Allocator);

        Assert.Equal(0, deque.PopFront());
        Assert.Equal(0, deque.PopBack());

        Assert.All(LogMessages.Messages, static message => Assert.Contains("empty DequeDynamic", message, StringComparison.Ordinal));
        Assert.Equal(2, LogMessages.Messages.Count);
        deque.Destroy();
    }

    [Fact]
    public void AnIndexOutsideADequeIsAProblem()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 2);
        Assert.True(deque.PushBack(1));

        _ = Assert.Throws<NullReferenceException>(() => deque[1]);

        Assert.Contains("The index", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        deque.Destroy();
    }

    [Fact]
    public void AFullPoolAddsNothing()
    {
        var pool = ObjectPool.Create<int>(Memory.Allocator, 1);
        var first = pool.Add(1);

        Assert.True(pool.Add(2).IsNone);

        Assert.Equal(1, pool.Get(first));
        Assert.Equal(1, pool.Count);
        Assert.Contains("is full", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        pool.Destroy();
    }

    [Fact]
    public void AskingAPoolForARemovedItemIsAProblem()
    {
        var pool = ObjectPool.Create<int>(Memory.Allocator, 1);
        var removed = pool.Add(1);
        Assert.True(pool.Remove(removed));
        _ = pool.Add(2);

        _ = Assert.Throws<NullReferenceException>(() => pool.Get(removed));

        Assert.Contains("an item that it doesn't have", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        pool.Destroy();
    }

    [Fact]
    public void AnIndexOutsideAnArrayIsAProblem()
    {
        var items = ArrayDynamic.Create<int>(Memory.Allocator);
        Assert.True(items.Add(1));

        items.RemoveAt(1);
        Assert.False(items.Insert(3, 1));

        Assert.Equal(1, items.Count);
        Assert.All(LogMessages.Messages, static message => Assert.Contains("The index", message, StringComparison.Ordinal));
        Assert.Equal(2, LogMessages.Messages.Count);
        items.Destroy();
    }

    [Fact]
    public void DequeuingFromAnEmptyQueueIsAProblem()
    {
        var queue = Queue.Create<int>(Memory.Allocator);

        Assert.Equal(0, queue.Dequeue());

        Assert.Contains("empty Queue", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        queue.Destroy();
    }

    [Fact]
    public void ANegativeCapacityGivesNoCollection()
    {

        Assert.False(ArrayFixed.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(ArrayDynamic.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(Queue.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(DequeFixed.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(DequeDynamic.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(ObjectPool.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(HashMap.Create<int, int, HashKey<int>>(Memory.Allocator, -1).IsAlive);
        Assert.False(HashSet.Create<int, HashKey<int>>(Memory.Allocator, -1).IsAlive);

        Assert.Equal(8, LogMessages.Messages.Count);
    }

    [Fact]
    public void ACollectionThatWasNeverMadeIsAProblem()
    {
        _ = Assert.Throws<NullReferenceException>(static () => default(ArrayFixed<int>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(ArrayDynamic<int>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(Queue<int>).Enqueue(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(DequeFixed<int>).PushBack(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(DequeDynamic<int>).PushBack(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(ObjectPool<int>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(HashMap<int, int, HashKey<int>>).Set(1, 1));
        _ = Assert.Throws<NullReferenceException>(static () => default(HashSet<int, HashKey<int>>).Add(1));

        Assert.All(LogMessages.Messages, static message => Assert.Contains("was used before it was made", message, StringComparison.Ordinal));
        Assert.NotEmpty(LogMessages.Messages);
    }

    [Fact]
    public void ACollectionThatWasNeverMadeCanBeDestroyed()
    {
        default(ArrayFixed<int>).Destroy();
        default(ArrayDynamic<int>).Destroy();
        default(Queue<int>).Destroy();
        default(DequeFixed<int>).Destroy();
        default(DequeDynamic<int>).Destroy();
        default(ObjectPool<int>).Destroy();
        default(HashMap<int, int, HashKey<int>>).Destroy();
        default(HashSet<int, HashKey<int>>).Destroy();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void DestroyedCollectionsGiveTheirMemoryBack()
    {
        var allocator = Memory.CreateAllocator(Memory.EngineBudget, "Collections"u8);
        var array = ArrayDynamic.Create<int>(allocator, 1);
        var queue = Queue.Create<int>(allocator, 1);
        var deque = DequeFixed.Create<int>(allocator, 100);
        var dynamicDeque = DequeDynamic.Create<int>(allocator, 1);
        var pool = ObjectPool.Create<int>(allocator, 100);
        var map = HashMap.Create<int, int, HashKey<int>>(allocator, 1);
        var set = HashSet.Create<int, HashKey<int>>(allocator, 1);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(array.Add(i));
            Assert.True(queue.Enqueue(i));
            Assert.True(deque.PushFront(i));
            Assert.True(dynamicDeque.PushFront(i));
            Assert.False(pool.Add(i).IsNone);
            Assert.True(map.Set(i, i));
            Assert.True(set.Add(i));
        }

        array.Destroy();
        queue.Destroy();
        deque.Destroy();
        dynamicDeque.Destroy();
        pool.Destroy();
        map.Destroy();
        set.Destroy();
        allocator.Destroy();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ACollectionThatIsNeverDestroyedIsALeak()
    {
        var allocator = Memory.CreateAllocator(Memory.EngineBudget, "Collections"u8);
        _ = ArrayDynamic.Create<int>(allocator);

        allocator.Destroy();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("'Collections' was destroyed with 2 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(CollectionCheckTests) + ".cs", message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHashKeyForALargerTypeIsAProblem()
    {
        var map = HashMap.Create<Guid, int, HashKey<Guid>>(Memory.Allocator);

        _ = map.Add(Guid.Empty, 1);

        Assert.Contains("was given a type of 16 bytes", LogMessages.Messages.First(), StringComparison.Ordinal);
        map.Destroy();
    }
}
