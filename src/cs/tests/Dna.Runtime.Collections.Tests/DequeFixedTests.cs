// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class DequeFixedTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenItemsArePushedAndPoppedAtBothEnds_ThenTheyAreInOrder()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 4);

        Assert.True(deque.PushBack(2));
        Assert.True(deque.PushBack(3));
        Assert.True(deque.PushFront(1));
        Assert.True(deque.PushFront(0));

        Assert.True(deque.IsFull);
        Assert.Equal(0, deque.PeekFront());
        Assert.Equal(3, deque.PeekBack());
        Assert.Equal([0, 1, 2, 3], ToList(deque));
        Assert.Equal(0, deque.PopFront());
        Assert.Equal(3, deque.PopBack());
        Assert.Equal(1, deque.PopFront());
        Assert.Equal(2, deque.PopBack());
        Assert.True(deque.IsEmpty);
        deque.Destroy();
    }

    [Fact]
    public void GivenADequeThatIsPoppedWhenFull_WhenItemsArePushed_ThenItWrapsAroundItsArray()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 4);
        for (var i = 0; i < 10; i++)
        {
            if (deque.IsFull)
            {
                _ = deque.PopFront();
            }

            Assert.True(deque.PushBack(i));
        }

        Assert.Equal(4, deque.Capacity);
        Assert.Equal([6, 7, 8, 9], ToList(deque));
        Assert.Equal(6, deque[0]);
        Assert.Equal(9, deque[3]);
        deque.AsSpans(out var first, out var second);
        Assert.Equal([6, 7], first.ToArray());
        Assert.Equal([8, 9], second.ToArray());
        deque.Destroy();
    }

    [Fact]
    public void GivenADequeThatDoesNotWrap_WhenItIsReadAsSpans_ThenItIsOneSpan()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 4);
        Assert.True(deque.PushBack(1));
        Assert.True(deque.PushBack(2));

        deque.AsSpans(out var first, out var second);

        Assert.Equal([1, 2], first.ToArray());
        Assert.True(second.IsEmpty);
        deque.Destroy();
    }

    [Fact]
    public void WhenItemsAreChangedByReference_ThenTheDequeHasTheChanges()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 4);
        Assert.True(deque.PushBack(1));
        Assert.True(deque.PushFront(2));

        foreach (ref var item in deque)
        {
            item += 100;
        }

        deque[0]++;
        deque.PeekBack()++;

        Assert.Equal(103, deque.PopFront());
        Assert.Equal(102, deque.PopFront());
        deque.Destroy();
    }

    [Fact]
    public void GivenADequeWithAnItem_WhenItIsCleared_ThenItIsEmptyAndCanBeUsedAgain()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 2);
        Assert.True(deque.PushFront(1));

        deque.Clear();

        Assert.True(deque.IsEmpty);
        Assert.True(deque.PushBack(2));
        Assert.Equal(2, deque.PeekFront());
        deque.Destroy();
    }

    [Fact]
    public void GivenADequeThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var deque = DequeFixed.Create<int>(Memory.Allocator, 64);
        Use(deque);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = 0;
        for (var i = 0; i < RepeatCount; i++)
        {
            result = Use(deque);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(0, result);
        deque.Destroy();
    }

    private static int Use(DequeFixed<int> deque)
    {
        for (var i = 0; i < 32; i++)
        {
            _ = deque.PushBack(i);
            _ = deque.PushFront(i);
        }

        var sum = 0;
        foreach (var item in deque)
        {
            sum += item;
        }

        while (!deque.IsEmpty)
        {
            sum -= deque.PopBack();
        }

        return sum;
    }

    private static List<int> ToList(DequeFixed<int> deque)
    {
        var items = new List<int>();
        foreach (var item in deque)
        {
            items.Add(item);
        }

        return items;
    }
}
