// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace bottlenoselabs.Dna.Runtime.Tests;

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
    public void GivenAnArrayUnderAnother_WhenItemsAreAddedToIt_ThenItIsAProblemAndOnlyTheOneAboveGrows()
    {
        var under = _stack.CreateArrayDynamic<long>();
        Assert.True(under.Add(1));
        var above = _stack.CreateArrayDynamic<int>();
        Assert.True(above.Add(10));

        Assert.False(under.Add(2));
        Assert.False(under.Insert(0, 2));
        Assert.True(under.AddMany(1).IsEmpty);

        Assert.Equal(3, FailedChecks.Messages.Count(static message => message.Contains("can't grow to 2 items while there's another array above it", StringComparison.Ordinal)));
        Assert.Equal([1], under.AsSpan().ToArray());
        Assert.True(above.Add(20));
        Assert.Equal([10, 20], above.AsSpan().ToArray());
        Assert.Equal(3, FailedChecks.Messages.Count);
    }

    [Fact]
    public void GivenAnArrayUnderAnother_WhenZeroItemsAreAddedToIt_ThenItIsNotAProblem()
    {
        var under = _stack.CreateArrayDynamic<long>();
        Assert.True(under.Add(1));
        _ = _stack.CreateArrayDynamic<int>();

        Assert.True(under.AddMany(0).IsEmpty);

        Assert.Equal([1], under.AsSpan().ToArray());
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayThatCouldNotGrow_WhenTheOneAboveItIsDestroyed_ThenItCanGrow()
    {
        var under = _stack.CreateArrayDynamic<long>();
        Assert.True(under.Add(1));
        var above = _stack.CreateArrayDynamic<int>();
        Assert.True(above.Add(10));
        Assert.False(under.Add(2));

        above.Destroy();

        Assert.True(under.Add(3));
        Assert.Equal([1, 3], under.AsSpan().ToArray());
        _ = Assert.Single(FailedChecks.Messages);
    }

    [Fact]
    public void WhenLargeArraysAreFilledOnOneStack_ThenEachKeepsItsItemsAndGrowsOnceItIsOnTop()
    {
        const int count = 100_000;
        var arrays = new ArrayDynamic<int>[4];

        for (var array = 0; array < arrays.Length; array++)
        {
            arrays[array] = _stack.CreateArrayDynamic<int>();
            for (var i = 0; i < count; i++)
            {
                _ = arrays[array].Add(array);
            }
        }

        for (var array = arrays.Length - 1; array >= 0; array--)
        {
            Assert.True(arrays[array].Add(array));
            Assert.Equal(count + 1, arrays[array].Count);
            Assert.False(arrays[array].AsSpan().ContainsAnyExcept(array));
            arrays[array].Destroy();
        }

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayThatIsOnTopAgain_WhenManyItemsAreAdded_ThenItGrowsToHoldThem()
    {
        const int count = 10_000;
        var items = _stack.CreateArrayDynamic<(long, long, long, long, long)>();
        _stack.CreateArrayDynamic<byte>().Destroy();

        for (var i = 0; i < count; i++)
        {
            Assert.True(items.Add((i, 0, 0, 0, i)));
        }

        Assert.Equal(count, items.Count);
        Assert.Equal((count - 1, 0, 0, 0, count - 1), items[count - 1]);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenArraysAreMadeAndDestroyedOneAfterAnother_ThenTheStackTakesNoMoreMemory()
    {
        var before = _allocator.AllocatedBytes;

        for (var round = 0; round < 1_000; round++)
        {
            var items = _stack.CreateArrayDynamic<int>();
            Assert.Equal(0, items.Count);
            Assert.Equal(100, items.AddMany(100).Length);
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
        var below = stack.CreateArrayDynamic<int>();
        Assert.Equal(5_000, below.AddMany(5_000).Length);
        var above = stack.CreateArrayDynamic<int>();
        Assert.True(above.Add(1));

        stack.Destroy();

        Assert.False(below.IsAlive);
        Assert.False(above.IsAlive);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnArrayWithAnItem_WhenItIsDestroyed_ThenItsItemIsOverwritten()
    {
        var items = _stack.CreateArrayDynamic<int>();
        Assert.True(items.Add(1));
        var place = items.AsSpan();

        items.Destroy();

        Assert.All(MemoryMarshal.AsBytes(place).ToArray(), static value => Assert.Equal(MemoryAllocatorFunctions.FreedPattern, value));
    }

    [Fact]
    public void GivenADestroyedArrayWithAnotherInItsPlace_WhenItIsUsed_ThenItIsAProblemAndTheOtherStays()
    {
        var destroyed = _stack.CreateArrayDynamic<int>();
        Assert.True(destroyed.Add(1));
        var place = destroyed.AsSpan();
        destroyed.Destroy();
        var items = _stack.CreateArrayDynamic<int>();
        Assert.True(items.Add(2));
        Assert.True(Unsafe.AreSame(ref place[0], ref items[0]));

        Assert.False(destroyed.IsAlive);
        Assert.False(destroyed.Add(3));
        destroyed.Destroy();

        Assert.Equal([2], items.AsSpan().ToArray());
        Assert.Equal(2, FailedChecks.Messages.Count(static message => message.Contains("after it was destroyed", StringComparison.Ordinal)));
    }

    [Fact]
    public void GivenAnArrayUnderAnother_WhenItIsDestroyed_ThenItIsAProblemUntilTheOneAboveIsDestroyed()
    {
        var under = _stack.CreateArrayDynamic<int>();
        var above = _stack.CreateArrayDynamic<int>();
        Assert.True(above.Add(1));

        under.Destroy();

        Assert.Contains("before the array above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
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
        var under = stack.CreateArrayDynamic<int>();
        under.AddMany(1_000_000).Fill(7);
        ref var far = ref under[500_000];
        var above = stack.CreateArrayDynamic<int>();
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
        var under = stack.CreateArrayDynamic<int>();
        under.AddMany(1_000_000).Fill(7);
        var above = stack.CreateArrayDynamic<int>();
        stack.Destroy();

        Assert.False(under.Add(1));
        _ = Assert.Single(FailedChecks.Messages);
        Assert.Equal(0, above.Count);
        Assert.False(above.Add(1));
        Assert.True(above.AsSpan().IsEmpty);
        Assert.True(above.AddMany(1).IsEmpty);
        above.Destroy();

        Assert.Equal(6, FailedChecks.Messages.Count(static message => message.Contains("after it was destroyed", StringComparison.Ordinal)));
    }

    [Fact]
    public void GivenAnArrayOfADestroyedStack_WhenAnotherStackTakesItsMemory_ThenItIsStillNotAlive()
    {
        var stack = MemoryStack.Create(_allocator);
        var under = stack.CreateArrayDynamic<int>();
        under.AddMany(1_000_000).Fill(7);
        ref var far = ref under[500_000];
        var above = stack.CreateArrayDynamic<int>();
        stack.Destroy();

        var next = MemoryStack.Create(_allocator);
        var items = next.CreateArrayDynamic<int>();
        items.AddMany(1_000_000).Fill(3);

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

        Assert.False(destroyed.CreateArrayDynamic<int>().IsAlive);
        destroyed.Destroy();

        Assert.True(next.IsAlive);
        Assert.Equal(2, FailedChecks.Messages.Count);
        Assert.All(FailedChecks.Messages, static message => Assert.Contains("A MemoryStack was used before it was made", message, StringComparison.Ordinal));
        next.Destroy();
    }

    [Fact]
    public void WhenAnArrayIsMadeOnAStackThatWasNeverMade_ThenItIsAProblemAndItIsNotAlive()
    {
        Assert.False(default(MemoryStack).CreateArrayDynamic<int>().IsAlive);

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
    public void GivenAnAdderThatHasNotEnded_WhenItsStackIsUsed_ThenItIsAProblemUntilTheAdderEnds()
    {
        var under = _stack.CreateArrayDynamic<int>();
        var adder = under.BeginAdding();
        Assert.True(adder.Add(1));

        Assert.False(_stack.CreateArrayDynamic<int>().IsAlive);
        _stack.Destroy();

        Assert.Equal(2, FailedChecks.Messages.Count(static message => message.Contains("while an ArrayAdder added", StringComparison.Ordinal)));
        Assert.True(_stack.IsAlive);
        adder.End();
        Assert.True(_stack.CreateArrayDynamic<int>().IsAlive);
        Assert.Equal([1], under.AsSpan().ToArray());
    }

    [Fact]
    public void GivenAnyNumberOfBytesOnAStack_WhenAVectorIsAddedAboveThem_ThenItIsAligned()
    {
        for (var count = 0; count < 20; count++)
        {
            var bytes = _stack.CreateArrayDynamic<byte>();
            _ = bytes.AddMany(count);

            var vectors = _stack.CreateArrayDynamic<Vector128<float>>();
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
        _ = stack.CreateArrayDynamic<int>();
        _ = stack.CreateArrayDynamic<int>();

        allocator.Destroy();

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains("'Leaking' was destroyed with 1 blocks", message, StringComparison.Ordinal);
        Assert.Contains(nameof(MemoryStackTests) + ".cs", message, StringComparison.Ordinal);
    }
}
