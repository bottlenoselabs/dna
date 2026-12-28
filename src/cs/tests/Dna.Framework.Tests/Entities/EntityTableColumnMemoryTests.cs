// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityTableColumnMemoryTests : IDisposable
{
    public EntityTableColumnMemoryTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Theory]
    [InlineData(16)]
    [InlineData(1 << 17)]
    public void GivenAColumn_WhenItGrowsToMoreThanABlockHolds_ThenItKeepsItsBlock(int sizeBytes)
    {
        var allocator = Memory.CreateAllocator(Memory.EntitiesBudget, "Column"u8);
        var column = default(EntityTableColumnMemory);
        Assert.True(column.Grow(allocator, sizeBytes));

        var isGrown = column.Grow(allocator, 1L << 31);

        Assert.False(isGrown);
        Assert.Equal(sizeBytes, column.Block.Length);
        column.Free(allocator);
        allocator.Destroy();
    }

    [Fact]
    public void WhenAColumnIsSmall_ThenItTakesLessThanAPage()
    {
        var allocator = Memory.CreateAllocator(Memory.EntitiesBudget, "Column"u8);
        var before = Memory.EntitiesBudget.Allocated;
        var column = default(EntityTableColumnMemory);

        Assert.True(column.Grow(allocator, 64));

        Assert.InRange(Memory.EntitiesBudget.Allocated - before, 64, 1024);
        column.Free(allocator);
        allocator.Destroy();
    }
}
