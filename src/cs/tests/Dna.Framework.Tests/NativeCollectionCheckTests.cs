// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class NativeCollectionCheckTests : IDisposable
{
    public NativeCollectionCheckTests()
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
        var items = NativeArrayFixed.Create<int>(Memory.Allocator, 1);
        Assert.True(items.Add(1));

        Assert.False(items.Add(2));
        Assert.False(items.Insert(0, 2));

        Assert.Equal([1], items.AsSpan().ToArray());
        Assert.All(LogMessages.Messages, static message => Assert.Contains("is full", message, StringComparison.Ordinal));
        Assert.Equal(2, LogMessages.Messages.Count);
        items.Destroy();
    }

    [Fact]
    public void AnIndexOutsideAnArrayIsAProblem()
    {
        var items = NativeArrayDynamic.Create<int>(Memory.Allocator);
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
        var queue = NativeQueue.Create<int>(Memory.Allocator);

        Assert.Equal(0, queue.Dequeue());

        Assert.Contains("empty NativeQueue", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        queue.Destroy();
    }

    [Fact]
    public void ANegativeCapacityGivesNoCollection()
    {

        Assert.False(NativeArrayFixed.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(NativeArrayDynamic.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(NativeQueue.Create<int>(Memory.Allocator, -1).IsAlive);
        Assert.False(NativeHashMap.Create<int, int, HashKey<int>>(Memory.Allocator, -1).IsAlive);
        Assert.False(NativeHashSet.Create<int, HashKey<int>>(Memory.Allocator, -1).IsAlive);

        Assert.Equal(5, LogMessages.Messages.Count);
    }

    [Fact]
    public void ACollectionThatWasNeverMadeIsAProblem()
    {
        _ = Assert.Throws<NullReferenceException>(static () => default(NativeArrayFixed<int>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(NativeArrayDynamic<int>).Add(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(NativeQueue<int>).Enqueue(1));
        _ = Assert.Throws<NullReferenceException>(static () => default(NativeHashMap<int, int, HashKey<int>>).Set(1, 1));
        _ = Assert.Throws<NullReferenceException>(static () => default(NativeHashSet<int, HashKey<int>>).Add(1));

        Assert.All(LogMessages.Messages, static message => Assert.Contains("was used before it was made", message, StringComparison.Ordinal));
        Assert.NotEmpty(LogMessages.Messages);
    }

    [Fact]
    public void ACollectionThatWasNeverMadeCanBeDestroyed()
    {
        default(NativeArrayFixed<int>).Destroy();
        default(NativeArrayDynamic<int>).Destroy();
        default(NativeQueue<int>).Destroy();
        default(NativeHashMap<int, int, HashKey<int>>).Destroy();
        default(NativeHashSet<int, HashKey<int>>).Destroy();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void DestroyedCollectionsGiveTheirMemoryBack()
    {
        var allocator = Memory.CreateAllocator(Memory.EngineBudget, "Collections"u8);
        var array = NativeArrayDynamic.Create<int>(allocator, 1);
        var queue = NativeQueue.Create<int>(allocator, 1);
        var map = NativeHashMap.Create<int, int, HashKey<int>>(allocator, 1);
        var set = NativeHashSet.Create<int, HashKey<int>>(allocator, 1);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(array.Add(i));
            Assert.True(queue.Enqueue(i));
            Assert.True(map.Set(i, i));
            Assert.True(set.Add(i));
        }

        array.Destroy();
        queue.Destroy();
        map.Destroy();
        set.Destroy();
        allocator.Destroy();

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ACollectionThatIsNeverDestroyedIsALeak()
    {
        var allocator = Memory.CreateAllocator(Memory.EngineBudget, "Collections"u8);
        _ = NativeArrayDynamic.Create<int>(allocator);

        allocator.Destroy();

        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("'Collections' was destroyed with 2 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(NativeCollectionCheckTests) + ".cs", message, StringComparison.Ordinal);
    }
}
