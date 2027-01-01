// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class HandleTableTests
{
    private const uint Capacity = 3;

    [Fact]
    public void WhenTheSizeOfAHandleIsRead_ThenItIs8Bytes()
    {
        Assert.Equal(8, Unsafe.SizeOf<TableHandle<long>>());
    }

    [Fact]
    public void GivenADefaultHandle_WhenItIsLookedFor_ThenItIsNotAlive()
    {
        var block = CreateTable(out var table);

        Assert.True(default(TableHandle<long>).IsNone);
        Assert.False(table.IsAlive(default));
        Assert.False(table.Remove(default));
        Assert.False(table.TryGetHandle(0, out _));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void GivenTwoHandles_WhenTheirStatesAreSet_ThenEachFindsItsOwn()
    {
        var block = CreateTable(out var table);
        var first = table.Add(0);
        var second = table.Add(0);

        table.GetState(first.Slot) = 1;
        table.GetState(second.Slot) = 2;

        Assert.Equal(1, table.GetState(first.Slot));
        Assert.Equal(2, table.GetState(second.Slot));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void GivenTwoHandles_WhenOneIsRemoved_ThenOnlyTheOtherIsAlive()
    {
        var block = CreateTable(out var table);
        var first = table.Add(0);
        var second = table.Add(0);

        Assert.True(table.Remove(first));

        Assert.False(table.IsAlive(first));
        Assert.True(table.IsAlive(second));
        Assert.False(table.Remove(first));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void GivenAHandleThatWasRemoved_WhenItsPlaceIsReused_ThenTheOldHandleIsNotAlive()
    {
        var block = CreateTable(out var table);
        var old = table.Add(0);
        table.GetState(old.Slot) = 1;
        _ = table.Remove(old);

        var reused = table.Add(0);

        Assert.Equal(old.Slot, reused.Slot);
        Assert.NotEqual(old.Generation, reused.Generation);
        Assert.Equal(0, table.GetState(reused.Slot));
        Assert.False(table.IsAlive(old));
        Assert.False(table.Remove(old));
        Assert.True(table.IsAlive(reused));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void GivenAFullTable_WhenAHandleIsAdded_ThenItIsNoneUntilOneIsRemoved()
    {
        var block = CreateTable(out var table);
        _ = table.Add(0);
        var middle = table.Add(0);
        var last = table.Add(0);

        Assert.Equal(Capacity, last.Slot);
        Assert.True(table.Add(0).IsNone);
        _ = table.Remove(middle);
        Assert.Equal(middle.Slot, table.Add(0).Slot);
        Assert.True(table.Add(0).IsNone);
        Assert.Equal(Capacity, table.HighestSlot);
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void GivenAHandleThatWasRemoved_WhenHandlesAreLookedForByTheirSlot_ThenOnlyATakenOneIsFound()
    {
        var block = CreateTable(out var table);
        var first = table.Add(0);
        var second = table.Add(0);
        _ = table.Remove(first);

        Assert.False(table.TryGetHandle(first.Slot, out var none));
        Assert.True(none.IsNone);
        Assert.True(table.TryGetHandle(second.Slot, out var found));
        Assert.True(table.IsAlive(found));
        Assert.Equal(second.Generation, found.Generation);
        Memory.Allocator.Free(block);
    }

    private static MemoryBlock CreateTable(out HandleTable<long> table)
    {
        var block = Memory.Allocator.Allocate((int)HandleTable<long>.GetSize(Capacity));
        table = default;
        table.Initialize(block.Address, Capacity);
        return block;
    }
}
