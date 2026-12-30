// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class LargeTableTests : IDisposable
{
    private const int BodiesInABlock = (1 << 16) / TestBody.SizeBytes;
    private const int ManyCount = 20 * BodiesInABlock;

    public LargeTableTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Theory]
    [InlineData(BodiesInABlock)]
    [InlineData(BodiesInABlock + 1)]
    [InlineData(ManyCount)]
    public void WhenATableGetsManyEntities_ThenEachKeepsItsComponents(int count)
    {
        var world = World.Create("Large"u8);

        var entities = AddBodies(world, count);

        AssertBodies(entities);
        world.Destroy();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALargeTable_WhenItGrows_ThenItsComponentsStayWhereTheyAre()
    {
        var world = World.Create("Large"u8);
        var first = AddBodies(world, BodiesInABlock + 1)[0];
        ref var body = ref first.Get<TestBody>();

        _ = AddBodies(world, ManyCount);

        Assert.True(Unsafe.AreSame(ref body, ref first.Get<TestBody>()));
        world.Destroy();
    }

    [Fact]
    public void GivenCopiesFromBeforeAndAfterALargeTable_WhenItsWorldGoesBackAndForward_ThenEachEntityHasItsComponents()
    {
        var before = Memory.EntitiesBudget.Allocated;
        var world = World.Create("Large"u8);
        var older = WorldCopy.Create(Memory.Allocator);
        var newer = WorldCopy.Create(Memory.Allocator);
        world.Save(older);
        var entities = AddBodies(world, ManyCount);
        world.Save(newer);

        world.Restore(older);
        world.Restore(newer);

        AssertBodies(entities);
        newer.Destroy();
        older.Destroy();
        world.Destroy();
        Assert.Equal(before, Memory.EntitiesBudget.Allocated);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALargeTable_WhenItsWorldIsDestroyed_ThenAllOfItsMemoryIsGivenBack()
    {
        var before = Memory.EntitiesBudget.Allocated;
        var world = World.Create("Large"u8);
        _ = AddBodies(world, ManyCount);

        world.Destroy();

        Assert.Equal(before, Memory.EntitiesBudget.Allocated);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(1 << 16)]
    [InlineData(1 << 20)]
    public void GivenATableWithNoRoomLeft_WhenAnotherEntityJoinsIt_ThenACheckFailsAndTheOthersKeepTheirComponents(int maximumBytes)
    {
        using var memory = TestMemory.Use(new MemoryOptions { MaximumStackBytes = maximumBytes });
        var world = World.Create("Full"u8);
        var entities = AddBodies(world, maximumBytes / TestBody.SizeBytes);
        Assert.Empty(LogMessages.Messages);
        var next = world.CreateEntity();

        _ = next.Set(default(TestBody)).Set(default(TestSpeed));

        Assert.Contains(LogMessages.Messages, static x => x.Contains("would take more than 2 GB or MemoryOptions.MaximumStackBytes", StringComparison.Ordinal));
        AssertBodies(entities);
        world.Destroy();
    }

    [Theory]
    [InlineData(1 << 16)]
    [InlineData(1 << 20)]
    public void GivenATableThatCouldNotGrow_WhenAnEntityLeavesAndAnotherJoins_ThenEachKeepsItsComponents(int maximumBytes)
    {
        using var memory = TestMemory.Use(new MemoryOptions { MaximumStackBytes = maximumBytes });
        var world = World.Create("Full"u8);
        var entities = AddBodies(world, maximumBytes / TestBody.SizeBytes);
        var kind = default(EntityKind).With<TestBody>().With<TestSpeed>();
        _ = world.CreateEntity(kind);
        Assert.NotEmpty(LogMessages.Messages);
        LogMessages.Clear();

        entities[0].Destroy();
        entities[0] = world.CreateEntity(kind).Set(default(TestBody)).Set(default(TestSpeed));

        AssertBodies(entities);
        world.Destroy();
        Assert.Empty(LogMessages.Messages);
    }

    private static Entity[] AddBodies(
        World world,
        int count)
    {
        var kind = default(EntityKind).With<TestBody>().With<TestSpeed>();
        var entities = new Entity[count];
        for (var i = 0; i < count; i++)
        {
            entities[i] = world.CreateEntity(kind).Set(new TestBody { Value = i }).Set(new TestSpeed { Value = -i });
        }

        return entities;
    }

    private static void AssertBodies(Entity[] entities)
    {
        for (var i = 0; i < entities.Length; i++)
        {
            Assert.Equal(i, entities[i].Get<TestBody>().Value);
            Assert.Equal(-i, entities[i].Get<TestSpeed>().Value);
        }
    }
}
