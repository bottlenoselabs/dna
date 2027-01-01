// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityMoveTests : IDisposable
{
    private const int ComponentCount = 4;
    private const int EntityCount = 48;
    private const int MoveComponentCount = 8;

    private readonly World _world;

    public EntityMoveTests()
    {
        LogMessages.Capture();
        _world = World.Create("Moves"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
        Assert.Empty(LogMessages.Messages);
        LogMessages.Release();
    }

    [Fact]
    public void WhenComponentsAreGivenAndTakenInEveryOrder_ThenEntitiesKeepTheirOtherValues()
    {
        var entities = new Entity[EntityCount];
        for (var i = 0; i < EntityCount; i++)
        {
            entities[i] = _world.CreateEntity();
        }

        for (var step = 0; step < ComponentCount; step++)
        {
            for (var i = 0; i < EntityCount; i++)
            {
                var component = GetOrder(i)[step];
                Give(entities[i], component, GetValue(i, component));
            }

            CheckEntities(entities, 0, step);
        }

        for (var step = 0; step < ComponentCount; step++)
        {
            for (var i = 0; i < EntityCount; i++)
            {
                Take(entities[i], GetOrder(i)[step]);
            }

            CheckEntities(entities, step + 1, ComponentCount - 1);
        }
    }

    [Fact]
    public void GivenEntitiesWithAComponent_WhenTheyAreGivenAPartOfIt_ThenTheyHaveItsValue()
    {
        var entities = new Entity[EntityCount];
        for (var i = 0; i < EntityCount; i++)
        {
            entities[i] = _world.CreateEntity().Set(new TestGust { Wind = new TestWind { Value = i } });
        }

        for (var i = 0; i < EntityCount; i++)
        {
            _ = entities[i].Set(entities[i].Get<TestGust>().Wind);
            Assert.Equal(i, entities[i].Get<TestWind>().Value);
        }
    }

    [Fact]
    public void GivenAValueInATableThatGrows_WhenEntitiesAreGivenIt_ThenTheyHaveIt()
    {
        var first = _world.CreateEntity().Set(new TestWind { Value = 1 });

        for (var i = 1; i < EntityCount; i++)
        {
            var added = _world.CreateEntity().Set(first.Get<TestWind>());
            Assert.Equal(1, added.Get<TestWind>().Value);
        }
    }

    [Fact]
    public void WhenAnEntityIsChangedThroughItsRow_ThenThatEntityIsReturned()
    {
        var first = _world.CreateEntity();
        var last = _world.CreateEntity();

        Assert.Equal(first, GetInTable(first).Set(new TestWind { Value = 1 }));
        _ = last.Set(new TestWind { Value = 2 });
        Assert.Equal(first, GetInTable(first).Add<TestSleeping>());
        _ = last.Add<TestSleeping>();
        Assert.Equal(first, GetInTable(first).Add<TestLikes>(last));
        _ = last.Add<TestLikes>(first);
        Assert.Equal(first, GetInTable(first).Remove<TestSleeping>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenARowThatHadARelationship_WhenANewOneTakesIt_ThenItTakesNoTargetFromTheOldOne(bool isLastComponent)
    {
        var kind = isLastComponent ? default : default(EntityKind).With<TestSpeed>();
        var other = _world.CreateEntity();
        var liked = _world.CreateEntity();
        var first = _world.CreateEntity(kind).Add<TestLikes>(other);
        var last = _world.CreateEntity(kind).Add<TestLikes>(liked);

        _ = first.Remove<TestLikes>().Add<TestLikes>(other);
        liked.Destroy();

        Assert.Equal(other, first.GetTarget<TestLikes>());
        Assert.False(last.Has<TestLikes>());
    }

    [Fact]
    public void GivenAGrownTableOfEntitiesWithOnlyATag_WhenOneLosesIt_ThenTheOthersKeepIt()
    {
        var entities = new Entity[EntityCount];
        for (var i = 0; i < EntityCount; i++)
        {
            entities[i] = _world.CreateEntity().Add<TestSleeping>();
        }

        _ = entities[0].Remove<TestSleeping>();

        Assert.Equal(EntityCount - 1, _world.Query<TestSleeping>().Count);
        Assert.False(entities[0].Has<TestSleeping>());
        Assert.All(entities[1..], entity =>
        {
            Assert.True(entity.Has<TestSleeping>());
            Assert.True(_world.TryGetRow(entity, out var table, out var row));
            Assert.Equal(entity, table.GetEntities()[row]);
        });
    }

    [Fact]
    public void WhenEntitiesMoveInMoreWaysThanTheirWorldRemembers_ThenEachHasItsComponents()
    {
        for (var number = 0; number < 1 << MoveComponentCount; number++)
        {
            var entity = _world.CreateEntity();
            var isGiven = GetGiven(number);
            for (var component = 0; component < MoveComponentCount; component++)
            {
                if (isGiven[component])
                {
                    GiveAny(entity, component);
                }
            }

            Assert.Equal(isGiven, GetGiven(entity));

            for (var component = 0; component < MoveComponentCount; component++)
            {
                if (isGiven[component])
                {
                    TakeAny(entity, component);
                    isGiven[component] = false;
                    Assert.Equal(isGiven, GetGiven(entity));
                }
            }
        }
    }

    private ref readonly Entity GetInTable(Entity entity)
    {
        Assert.True(_world.TryGetRow(entity, out var table, out var row));
        return ref table.GetEntities()[row];
    }

    private static void CheckEntities(
        Entity[] entities,
        int firstStep,
        int lastStep)
    {
        for (var i = 0; i < entities.Length; i++)
        {
            var order = GetOrder(i);
            for (var step = 0; step < ComponentCount; step++)
            {
                var component = order[step];
                var isGiven = step >= firstStep && step <= lastStep;
                CheckComponent(
                    entities[i],
                    component,
                    isGiven,
                    GetValue(i, component));
            }
        }
    }

    private static void CheckComponent(
        Entity entity,
        int component,
        bool isGiven,
        byte value)
    {
        switch (component)
        {
            case 0:
                Check<TestPosition>(entity, isGiven, value);
                break;
            case 1:
                Check<TestRecord>(entity, isGiven, value);
                break;
            case 2:
                Check<TestSpeed>(entity, isGiven, value);
                break;
            default:
                Check<TestWind>(entity, isGiven, value);
                break;
        }
    }

    private static void Check<T>(
        Entity entity,
        bool isGiven,
        byte value)
        where T : unmanaged
    {
        Assert.Equal(isGiven, entity.Has<T>());
        if (isGiven)
        {
            Assert.Equal(Fill<T>(value), entity.Get<T>());
        }
    }

    private static void Give(
        Entity entity,
        int component,
        byte value)
    {
        _ = component switch
        {
            0 => entity.Set(Fill<TestPosition>(value)),
            1 => entity.Set(Fill<TestRecord>(value)),
            2 => entity.Set(Fill<TestSpeed>(value)),
            _ => entity.Set(Fill<TestWind>(value))
        };
    }

    private static void Take(Entity entity, int component)
    {
        _ = component switch
        {
            0 => entity.Remove<TestPosition>(),
            1 => entity.Remove<TestRecord>(),
            2 => entity.Remove<TestSpeed>(),
            _ => entity.Remove<TestWind>()
        };
    }

    private static bool[] GetGiven(int number)
    {
        var isGiven = new bool[MoveComponentCount];
        for (var component = 0; component < MoveComponentCount; component++)
        {
            isGiven[component] = number % 2 == 1;
            number /= 2;
        }

        return isGiven;
    }

    private static bool[] GetGiven(Entity entity)
    {
        return
        [
            entity.Has<TestPosition>(),
            entity.Has<TestRecord>(),
            entity.Has<TestSpeed>(),
            entity.Has<TestWind>(),
            entity.Has<TestGust>(),
            entity.Has<TestTarget>(),
            entity.Has<TestMarker>(),
            entity.Has<TestSleeping>()
        ];
    }

    private static void GiveAny(Entity entity, int component)
    {
        _ = component switch
        {
            0 => entity.Set(default(TestPosition)),
            1 => entity.Set(default(TestRecord)),
            2 => entity.Set(default(TestSpeed)),
            3 => entity.Set(default(TestWind)),
            4 => entity.Set(default(TestGust)),
            5 => entity.Set(default(TestTarget)),
            6 => entity.Add<TestMarker>(),
            _ => entity.Add<TestSleeping>()
        };
    }

    private static void TakeAny(Entity entity, int component)
    {
        _ = component switch
        {
            0 => entity.Remove<TestPosition>(),
            1 => entity.Remove<TestRecord>(),
            2 => entity.Remove<TestSpeed>(),
            3 => entity.Remove<TestWind>(),
            4 => entity.Remove<TestGust>(),
            5 => entity.Remove<TestTarget>(),
            6 => entity.Remove<TestMarker>(),
            _ => entity.Remove<TestSleeping>()
        };
    }

    private static T Fill<T>(byte value)
        where T : unmanaged
    {
        var filled = default(T);
        unsafe
        {
            MemoryMarshal.AsBytes(new Span<T>(ref filled)).Fill(value);
        }

        return filled;
    }

    private static byte GetValue(int entity, int component)
    {
        return (byte)((entity * ComponentCount) + component);
    }

    private static int[] GetOrder(int number)
    {
        var left = new List<int> { 0, 1, 2, 3 };
        var order = new int[ComponentCount];
        for (var step = 0; step < ComponentCount; step++)
        {
            var picked = number % left.Count;
            number /= left.Count;
            order[step] = left[picked];
            left.RemoveAt(picked);
        }

        return order;
    }
}
