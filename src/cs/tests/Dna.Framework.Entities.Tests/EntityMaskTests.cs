// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class EntityMaskTests
{
    [Fact]
    public void GivenAnEmptyMask_WhenComponentsUpToTheMaximumAreAdded_ThenItHasOnlyThose()
    {
        var mask = default(EntityMask);
        var isEmpty = mask.IsEmpty;

        for (var index = 0; index < World.MaximumComponentCount; index += 3)
        {
            mask.Add(index);
        }

        Assert.True(isEmpty);
        Assert.Equal(256, World.MaximumComponentCount);
        for (var index = 0; index < World.MaximumComponentCount; index++)
        {
            Assert.Equal(index % 3 == 0, mask.Has(index));
        }
    }

    [Fact]
    public void GivenMasksWithComponentsInEveryWord_WhenTheyAreCompared_ThenEveryWordCounts()
    {
        var table = default(EntityMask);
        table.Add(1);
        table.Add(64);
        table.Add(200);
        table.Add(255);
        var query = default(EntityMask);
        query.Add(64);
        query.Add(255);
        var excluded = default(EntityMask);
        excluded.Add(130);
        var same = default(EntityMask);
        same.Add(255);
        same.Add(200);
        same.Add(64);
        same.Add(1);

        Assert.True(table.HasAll(query));
        Assert.False(query.HasAll(table));
        Assert.False(table.HasAny(excluded));
        Assert.True(table.IsSameAs(same));
        Assert.Equal(2, table.CountShared(query));
        Assert.Equal(1, table.CountSharedBelow(query, 255));
        Assert.Equal(2, table.CountSharedBelow(same, 200));
        Assert.Equal(200, table.FindShared(same, 65));
        Assert.Equal(-1, table.FindShared(same, 256));
    }

    [Fact]
    public void GivenAMask_WhenAComponentIsRemoved_ThenItLosesOnlyThat()
    {
        var mask = default(EntityMask);
        mask.Add(63);
        mask.Add(64);
        mask.AddAtomically(191);

        mask.Remove(64);

        Assert.True(mask.Has(63));
        Assert.False(mask.Has(64));
        Assert.True(mask.Has(191));
    }
}
