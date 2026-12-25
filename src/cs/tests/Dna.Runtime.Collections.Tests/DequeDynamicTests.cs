// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
public sealed class DequeDynamicTests
{
    private const int RepeatCount = 1000;

    [Fact]
    public void GivenADequeWithRoomForOne_WhenItemsArePushedAtBothEnds_ThenItGrowsInOrder()
    {
        var deque = DequeDynamic.Create<int>(Memory.Allocator, 1);

        for (var i = 0; i < 5; i++)
        {
            Assert.True(deque.PushBack(i));
            Assert.True(deque.PushFront(-i - 1));
        }

        Assert.Equal(10, deque.Count);
        Assert.InRange(deque.Capacity, 10, int.MaxValue);
        Assert.Equal([-5, -4, -3, -2, -1, 0, 1, 2, 3, 4], ToList(deque));
        Assert.Equal(-5, deque[0]);
        Assert.Equal(4, deque[9]);
        deque.Destroy();
    }

    [Fact]
    public void GivenADequeThatWrapsAround_WhenItGrows_ThenItsItemsAreInOrderInOneSpan()
    {
        var deque = DequeDynamic.Create<int>(Memory.Allocator, 4);
        for (var i = 0; i < 4; i++)
        {
            Assert.True(deque.PushBack(i));
        }

        Assert.Equal(0, deque.PopFront());
        Assert.Equal(1, deque.PopFront());
        Assert.True(deque.PushBack(4));
        Assert.True(deque.PushBack(5));

        Assert.True(deque.PushBack(6));

        Assert.Equal([2, 3, 4, 5, 6], ToList(deque));
        deque.AsSpans(out var first, out var second);
        Assert.Equal([2, 3, 4, 5, 6], first.ToArray());
        Assert.True(second.IsEmpty);
        deque.Destroy();
    }

    [Fact]
    public void GivenAFullDeque_WhenItsFrontItemIsPushedAgain_ThenItHasTheItemTwice()
    {
        var deque = DequeDynamic.Create<int>(Memory.Allocator, 1);
        Assert.True(deque.PushBack(7));

        Assert.True(deque.PushFront(deque.PeekFront()));

        Assert.Equal(7, deque.PopBack());
        Assert.Equal(7, deque.PopBack());
        deque.Destroy();
    }

    [Fact]
    public void GivenAnEmptyDeque_WhenRoomIsReserved_ThenItHasTheRoomAndIsStillEmpty()
    {
        var deque = DequeDynamic.Create<int>(Memory.Allocator, 1);

        Assert.True(deque.Reserve(64));

        Assert.Equal(64, deque.Capacity);
        Assert.True(deque.IsEmpty);
        deque.Destroy();
    }

    [Fact]
    public void GivenADequeThatWasUsed_WhenItIsUsedAgain_ThenNoGarbageIsMade()
    {
        var deque = DequeDynamic.Create<int>(Memory.Allocator, 64);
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

    private static int Use(DequeDynamic<int> deque)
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
            sum -= deque.PopFront();
        }

        return sum;
    }

    private static List<int> ToList(DequeDynamic<int> deque)
    {
        var items = new List<int>();
        foreach (var item in deque)
        {
            items.Add(item);
        }

        return items;
    }
}
