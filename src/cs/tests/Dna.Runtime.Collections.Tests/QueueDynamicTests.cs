// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class QueueDynamicTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenItemsAreEnqueued_ThenTheyLeaveInTheOrderTheyCame()
    {
        var queue = QueueDynamic.Create<int>(Memory.Allocator, 2);

        for (var i = 0; i < 10; i++)
        {
            Assert.True(queue.Enqueue(i));
        }

        Assert.Equal(10, queue.Count);
        Assert.Equal(0, queue.Peek());
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(i, queue.Dequeue());
        }

        Assert.True(queue.IsEmpty);
        queue.Destroy();
    }

    [Fact]
    public void GivenAQueueThatWrapsAround_WhenItGrows_ThenItsItemsAreInOrder()
    {
        var queue = QueueDynamic.Create<int>(Memory.Allocator, 4);
        for (var i = 0; i < 4; i++)
        {
            Assert.True(queue.Enqueue(i));
        }

        Assert.Equal(0, queue.Dequeue());
        Assert.Equal(1, queue.Dequeue());
        Assert.True(queue.Enqueue(4));
        Assert.True(queue.Enqueue(5));

        Assert.True(queue.Enqueue(6));

        var items = new List<int>();
        foreach (var item in queue)
        {
            items.Add(item);
        }

        Assert.Equal([2, 3, 4, 5, 6], items);
        Assert.InRange(queue.Capacity, 5, int.MaxValue);
        queue.Destroy();
    }

    [Fact]
    public void WhenItemsAreChangedByReference_ThenTheQueueHasTheChanges()
    {
        var queue = QueueDynamic.Create<int>(Memory.Allocator);
        Assert.True(queue.Enqueue(1));
        Assert.True(queue.Enqueue(2));

        foreach (ref var item in queue)
        {
            item += 100;
        }

        queue.Peek()++;

        Assert.Equal(102, queue.Dequeue());
        Assert.Equal(102, queue.Dequeue());
        queue.Destroy();
    }

    [Fact]
    public void GivenAFullQueue_WhenItsFirstItemIsEnqueuedAgain_ThenItHasTheItemTwice()
    {
        var queue = QueueDynamic.Create<int>(Memory.Allocator, 1);
        Assert.True(queue.Enqueue(7));

        Assert.True(queue.Enqueue(queue.Peek()));

        Assert.Equal(7, queue.Dequeue());
        Assert.Equal(7, queue.Dequeue());
        queue.Destroy();
    }

    [Fact]
    public void GivenAQueueThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var queue = QueueDynamic.Create<int>(Memory.Allocator);
        Use(queue);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = 0;
        for (var i = 0; i < RepeatCount; i++)
        {
            result = Use(queue);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(0, result);
        queue.Destroy();
    }

    private static int Use(QueueDynamic<int> queue)
    {
        for (var i = 0; i < 64; i++)
        {
            _ = queue.Enqueue(i);
        }

        var sum = 0;
        foreach (var item in queue)
        {
            sum += item;
        }

        while (!queue.IsEmpty)
        {
            sum -= queue.Dequeue();
        }

        return sum;
    }
}
