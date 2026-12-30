// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GC))]
public sealed class QueueBoundedInlineTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenItemsAreEnqueued_ThenTheyLeaveInTheOrderTheyCame()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);

        for (var i = 0; i < 4; i++)
        {
            Assert.True(queue.Enqueue(i));
        }

        Assert.True(queue.IsFull);
        Assert.Equal(4, queue.Capacity);
        Assert.Equal(0, queue.Peek());
        Assert.Equal(3, queue.PeekBack());
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(i, queue.Dequeue());
        }

        Assert.True(queue.IsEmpty);
    }

    [Fact]
    public void GivenAQueueThatIsDequeuedWhenFull_WhenItemsAreEnqueued_ThenItWrapsAroundInsideItsOwner()
    {
        var owner = new QueueOwner
        {
            Before = 1,
            After = 2
        };
        ref var numbers = ref owner.Numbers;
        for (var i = 0; i < 10; i++)
        {
            if (numbers.IsFull)
            {
                _ = numbers.Dequeue();
            }

            Assert.True(numbers.Enqueue(i));
        }

        Assert.Equal([7, 8, 9], ToList(owner.Numbers));
        Assert.Equal(7, owner.Numbers[0]);
        Assert.Equal(9, owner.Numbers[2]);
        Assert.Equal(9, owner.Numbers.PeekBack());
        owner.Numbers.AsSpans(out var first, out var second);
        Assert.Equal([7, 8], first.ToArray());
        Assert.Equal([9], second.ToArray());
        Assert.Equal((1, 2), (owner.Before, owner.After));
    }

    [Fact]
    public void GivenAQueueThatDoesNotWrap_WhenItIsReadAsSpans_ThenItIsOneSpan()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);
        Assert.True(queue.Enqueue(1));
        Assert.True(queue.Enqueue(2));

        queue.AsSpans(out var first, out var second);

        Assert.Equal([1, 2], first.ToArray());
        Assert.True(second.IsEmpty);
    }

    [Fact]
    public void GivenAQueueWithRoomThatLostItsFirstItem_WhenItIsReadAsSpans_ThenItHasOnlyItsItems()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);
        Assert.True(queue.Enqueue(1));
        Assert.True(queue.Enqueue(2));
        _ = queue.Dequeue();
        Assert.True(queue.Enqueue(3));

        queue.AsSpans(out var first, out var second);

        Assert.Equal([2, 3], first.ToArray());
        Assert.True(second.IsEmpty);
    }

    [Fact]
    public void WhenItemsAreChangedByReference_ThenTheQueueHasTheChanges()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);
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
    }

    [Fact]
    public void GivenAQueueThatWraps_WhenItIsCleared_ThenItIsEmptyAndFillsFromTheStart()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);
        for (var i = 0; i < 4; i++)
        {
            Assert.True(queue.Enqueue(i));
        }

        _ = queue.Dequeue();
        Assert.True(queue.Enqueue(4));

        queue.Clear();

        Assert.True(queue.IsEmpty);
        for (var i = 5; i < 9; i++)
        {
            Assert.True(queue.Enqueue(i));
        }

        queue.AsSpans(out var first, out _);
        Assert.Equal([5, 6, 7, 8], first.ToArray());
    }

    [Fact]
    public void GivenACopyOfAQueue_WhenItIsChanged_ThenTheFirstStaysAsItWas()
    {
        var owner = default(QueueOwner);
        Assert.True(owner.Numbers.Enqueue(1));

        var copy = owner;
        copy.Numbers[0] = 2;
        Assert.True(copy.Numbers.Enqueue(3));

        Assert.Equal([1], ToList(owner.Numbers));
        Assert.Equal([2, 3], ToList(copy.Numbers));
    }

    [Fact]
    public void WhenAQueueIsReadThroughAReadOnlyReference_ThenItIsReadInPlace()
    {
        var owner = default(QueueOwner);
        Assert.True(owner.Numbers.Enqueue(1));

        Assert.True(Unsafe.AreSame(ref owner.Numbers.Peek(), ref PeekThrough(owner)));
    }

    [Fact]
    public void GivenAQueueThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var queue = default(QueueBoundedInline<int, FourNumbers>);
        _ = Use(ref queue);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = 0;
        for (var i = 0; i < RepeatCount; i++)
        {
            result = Use(ref queue);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(0, result);
    }

    private static ref int PeekThrough(in QueueOwner owner)
    {
        return ref owner.Numbers.Peek();
    }

    private static int Use(ref QueueBoundedInline<int, FourNumbers> queue)
    {
        for (var i = 0; i < 3; i++)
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

    private static List<int> ToList(in QueueBoundedInline<int, ThreeNumbers> queue)
    {
        var items = new List<int>();
        foreach (var item in queue)
        {
            items.Add(item);
        }

        return items;
    }
}
