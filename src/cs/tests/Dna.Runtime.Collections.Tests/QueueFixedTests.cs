// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class QueueFixedTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenItemsAreEnqueued_ThenTheyLeaveInTheOrderTheyCame()
    {
        var queue = QueueFixed.Create<int>(Memory.Allocator, 4);

        for (var i = 0; i < 4; i++)
        {
            Assert.True(queue.Enqueue(i));
        }

        Assert.True(queue.IsFull);
        Assert.Equal(0, queue.Peek());
        Assert.Equal(3, queue.PeekBack());
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(i, queue.Dequeue());
        }

        Assert.True(queue.IsEmpty);
        queue.Destroy();
    }

    [Fact]
    public void GivenAQueueThatIsDequeuedWhenFull_WhenItemsAreEnqueued_ThenItWrapsAroundItsArray()
    {
        var queue = QueueFixed.Create<int>(Memory.Allocator, 3);
        for (var i = 0; i < 7; i++)
        {
            if (queue.IsFull)
            {
                _ = queue.Dequeue();
            }

            Assert.True(queue.Enqueue(i));
        }

        var items = new List<int>();
        foreach (var item in queue)
        {
            items.Add(item);
        }

        Assert.Equal([4, 5, 6], items);
        Assert.Equal(4, queue[0]);
        Assert.Equal(6, queue[2]);
        Assert.Equal(3, queue.Capacity);
        queue.Destroy();
    }

    [Fact]
    public void WhenItemsAreChangedByReference_ThenTheQueueHasTheChanges()
    {
        var queue = QueueFixed.Create<int>(Memory.Allocator, 2);
        Assert.True(queue.Enqueue(1));
        Assert.True(queue.Enqueue(2));

        foreach (ref var item in queue)
        {
            item += 100;
        }

        queue.Peek()++;
        queue.PeekBack()++;
        queue[1]++;

        Assert.Equal(102, queue.Dequeue());
        Assert.Equal(104, queue.Dequeue());
        queue.Destroy();
    }

    [Fact]
    public void GivenAQueueThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var queue = QueueFixed.Create<int>(Memory.Allocator, 64);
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

    private static int Use(QueueFixed<int> queue)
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
