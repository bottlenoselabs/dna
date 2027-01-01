// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityBatchTests : IDisposable
{
    private readonly World _world;

    public EntityBatchTests()
    {
        _world = World.Create("Batches"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
    }

    [Fact]
    public void GivenABatch_WhenItsRowsAreIterated_ThenEachOfItsRowsIsGivenOnce()
    {
        var table = CreateTable(10);
        var batch = new EntityBatch(table, 3, 7);

        var rows = new List<int>();
        foreach (var row in batch)
        {
            rows.Add(row);
        }

        Assert.Equal([3, 4, 5, 6], rows);
        Assert.Equal(4, batch.Count);
    }

    [Fact]
    public void GivenAnEmptyBatch_WhenItsRowsAreIterated_ThenThereAreNone()
    {
        var table = CreateTable(10);
        var batch = new EntityBatch(table, 4, 4);

        var count = 0;
        foreach (var row in batch)
        {
            count += row.ToInt32();
        }

        Assert.Equal(0, count);
    }

    [Fact]
    public void GivenATable_WhenAllItsRowsAreIterated_ThenEachRowIsGivenOnce()
    {
        var table = CreateTable(5);

        var rows = new List<int>();
        foreach (var row in table.AllRows)
        {
            rows.Add(row);
        }

        Assert.Equal([0, 1, 2, 3, 4], rows);
    }

    [Fact]
    public void GivenABatch_WhenItsRowsAreWritten_ThenOnlyTheItemsOfItsRowsChange()
    {
        var table = CreateTable(6);
        var batch = new EntityBatch(table, 2, 4);

        var positions = batch.Write<TestPosition>();
        foreach (var row in batch)
        {
            positions.Get(row).X = 100 + row;
        }

        var all = new List<int>();
        foreach (ref readonly var position in batch.Read<TestPosition>())
        {
            all.Add(position.X);
        }

        Assert.Equal([0, 1, 102, 103, 4, 5], all);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(4, 6)]
    public void GivenARowOfAnotherBatch_WhenItIsWritten_ThenItFails(int start, int end)
    {
        var table = CreateTable(6);
        var otherRow = GetFirstRow(new EntityBatch(table, start, end));

        Assert.Throws<IndexOutOfRangeException>(() => Write(table, otherRow));
    }

    [Fact]
    public void GivenADefaultRow_WhenItIsWrittenInALaterBatch_ThenItFails()
    {
        var table = CreateTable(6);

        Assert.Throws<IndexOutOfRangeException>(() => Write(table, default));
    }

    private static void Write(in EntityTable table, EntityRow row)
    {
        var batch = new EntityBatch(table, 2, 4);
        batch.Write<TestPosition>().Get(row).X = 1;
    }

    private static EntityRow GetFirstRow(in EntityBatch batch)
    {
        var rows = batch.GetEnumerator();
        Assert.True(rows.MoveNext());
        return rows.Current;
    }

    private EntityTable CreateTable(int count)
    {
        var entity = default(Entity);
        for (var i = 0; i < count; i++)
        {
            entity = _world.CreateEntity().Set(new TestPosition { X = i });
        }

        return FindTable(entity);
    }

    private EntityTable FindTable(Entity entity)
    {
        for (var i = 0; i < _world.TableCount; i++)
        {
            var table = _world.GetTable(i);
            if (table.GetEntities().Contains(entity))
            {
                return table;
            }
        }

        return default;
    }
}
