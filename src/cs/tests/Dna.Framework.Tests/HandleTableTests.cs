// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed unsafe class HandleTableTests
{
    private const uint Capacity = 3;

    [Fact]
    public void AHandleIs8Bytes()
    {
        Assert.Equal(8, Unsafe.SizeOf<Handle<long>>());
    }

    [Fact]
    public void ADefaultHandleIsNeverAlive()
    {
        var block = CreateTable(out var table);

        Assert.True(default(Handle<long>).IsNone);
        Assert.False(table.IsAlive(default));
        Assert.False(table.Remove(default));
        Assert.False(table.TryGetHandle(0, out _));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void AHandleFindsItsStateUntilItIsRemoved()
    {
        var block = CreateTable(out var table);
        var first = table.Add(0);
        var second = table.Add(0);
        table.GetState(first.Id) = 1;
        table.GetState(second.Id) = 2;

        Assert.Equal(1, table.GetState(first.Id));
        Assert.Equal(2, table.GetState(second.Id));
        Assert.True(table.Remove(first));
        Assert.False(table.IsAlive(first));
        Assert.True(table.IsAlive(second));
        Assert.False(table.Remove(first));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void AnOldHandleIsntAliveWhenItsPlaceIsReused()
    {
        var block = CreateTable(out var table);
        var old = table.Add(0);
        table.GetState(old.Id) = 1;
        _ = table.Remove(old);

        var reused = table.Add(0);

        Assert.Equal(old.Id, reused.Id);
        Assert.NotEqual(old.Generation, reused.Generation);
        Assert.Equal(0, table.GetState(reused.Id));
        Assert.False(table.IsAlive(old));
        Assert.False(table.Remove(old));
        Assert.True(table.IsAlive(reused));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void AFullTableGivesNoHandleUntilOneIsRemoved()
    {
        var block = CreateTable(out var table);
        _ = table.Add(0);
        var middle = table.Add(0);
        var last = table.Add(0);

        Assert.Equal(Capacity, last.Id);
        Assert.True(table.Add(0).IsNone);
        _ = table.Remove(middle);
        Assert.Equal(middle.Id, table.Add(0).Id);
        Assert.True(table.Add(0).IsNone);
        Assert.Equal(Capacity, table.HighestId);
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void OnlyTakenIdsHaveHandles()
    {
        var block = CreateTable(out var table);
        var first = table.Add(0);
        var second = table.Add(0);
        _ = table.Remove(first);

        Assert.False(table.TryGetHandle(first.Id, out var none));
        Assert.True(none.IsNone);
        Assert.True(table.TryGetHandle(second.Id, out var found));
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
