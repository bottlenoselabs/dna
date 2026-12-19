// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityTypeTests : IDisposable
{
    private const int TextCapacity = 256;

    private readonly World _world;
    private readonly StringFixed _text;

    public EntityTypeTests()
    {
        LogMessages.Capture();
        _world = World.Create("Test"u8);
        _text = StringFixed.Create(Memory.Allocator, TextCapacity);
    }

    public void Dispose()
    {
        _text.Destroy();
        _world.Destroy();
        LogMessages.Release();
    }

    [Fact]
    public void TypesUsedInCodeHaveTheirNames()
    {
        Assert.Equal("TestPosition", GetName<TestPosition>());
        Assert.Equal("TestMarker", GetName<TestMarker>());
        Assert.Equal("TestFollows", GetName<TestFollows>());
        Assert.Equal("ChildOf", GetName<ChildOf>());
    }

    [Fact]
    public void TypesUsedInCodeAreNumberedInNameOrder()
    {
        int[] numbers =
        [
            EntityComponentIndex<ChildOf>.Value,
            EntityComponentIndex<TestFollows>.Value,
            EntityComponentIndex<TestMarker>.Value,
            EntityComponentIndex<TestPosition>.Value,
            EntityComponentIndex<TestSpeed>.Value
        ];

        Assert.Equal(numbers.Order(), numbers);
        Assert.Equal(numbers.Length, numbers.Distinct().Count());
    }

    [Fact]
    public void TypesUsedInCodeAreGivenTheirKinds()
    {
        Assert.True(EntityComponents.IsTag(EntityComponentIndex<TestMarker>.Value));
        Assert.True(EntityComponents.IsRelationship(EntityComponentIndex<TestFollows>.Value));
        Assert.True(EntityComponents.DataMask.Has(EntityComponentIndex<TestPosition>.Value));
    }

    [Fact]
    public void AComponentIsDescribedByItsFields()
    {
        var position = new TestPosition
        {
            X = 1,
            Y = 2
        };
        _ = _world.CreateEntity().Set(position);
        var component = EntityComponentIndex<TestPosition>.Value;

        FindTable(component).DescribeComponent(component, 0, new EntityFields(_text));

        Assert.Equal("X  1\nY  2", GetText());
    }

    [Fact]
    public void ARelationshipHasItsTargetInItsTable()
    {
        var target = _world.CreateEntity();
        _ = _world.CreateEntity().Add<TestFollows>(target);
        var component = EntityComponentIndex<TestFollows>.Value;

        var found = FindTable(component).GetTarget(component, 0);

        Assert.Equal(target, found);
    }

    [Fact]
    public void ANumberThatIsNoComponentsShowsNothing()
    {
        var target = _world.CreateEntity();
        _ = _world.CreateEntity().Add<TestFollows>(target);
        var table = FindTable(EntityComponentIndex<TestFollows>.Value);

        table.DescribeComponent(World.MaximumComponentCount, 0, new EntityFields(_text));

        Assert.False(table.HasComponent(-1));
        Assert.False(table.HasComponent(World.MaximumComponentCount));
        Assert.True(table.GetTarget(World.MaximumComponentCount, 0).IsNone);
        Assert.False(EntityComponents.IsTag(World.MaximumComponentCount));
        Assert.False(EntityComponents.IsRelationship(World.MaximumComponentCount));
        Assert.Equal(string.Empty, GetText());
    }

    [Fact]
    public void ASingletonIsDescribedByItsFields()
    {
        var record = new TestRecord
        {
            Order = 3,
            Runs = 2,
            CountDuringRun = 1
        };
        _world.Set(record);
        var component = EntityComponentIndex<TestRecord>.Value;

        _world.DescribeSingleton(component, new EntityFields(_text));

        Assert.True(_world.HasSingleton(component));
        Assert.Equal("Order  3\nRuns  2\nCountDuringRun  1", GetText());
    }

    [Fact]
    public void ASystemHasItsNameAndPhaseAndFields()
    {
        var system = new RecordingSystem
        {
            Number = 7
        };
        _world.AddSystem(system, SystemPhase.PostUpdate);

        _world.DescribeSystem(0, new EntityFields(_text));

        Assert.Equal(1, _world.SystemCount);
        Assert.Equal("RecordingSystem", Encoding.UTF8.GetString(_world.GetSystemName(0)));
        Assert.Equal(SystemPhase.PostUpdate, _world.GetSystemPhase(0));
        Assert.Equal("Number  7\nDestroyCount  int*", GetText());
    }

    [Fact]
    public void FieldsOfEachKindAreWrittenALineEach()
    {
        var fields = new EntityFields(_text);

        fields.Add("Count"u8, 3);
        fields.Add("Fate"u8, "Lives"u8);
        fields.Add("Direction"u8, new Vector3(1, 0, 0.5f));
        fields.Add("Splitting"u8, default(Entity));
        fields.AddTypeName("Heights"u8, "ArrayFixed<float>"u8);

        Assert.Equal("Count  3\nFate  Lives\nDirection  1.00, 0.00, 0.50\nSplitting  none\nHeights  ArrayFixed<float>", GetText());
    }

    [Fact]
    public void AnEntityInAFieldSaysWhetherItWasDestroyed()
    {
        var entity = _world.CreateEntity();
        var fields = new EntityFields(_text);
        fields.Add("Target"u8, entity);
        var alive = GetText();
        _text.Clear();

        entity.Destroy();
        fields.Add("Target"u8, entity);

        Assert.Matches("^Target  #[0-9]+$", alive);
        Assert.Equal(alive + ", destroyed", GetText());
    }

    private string GetName<T>()
        where T : unmanaged
    {
        return Encoding.UTF8.GetString(_world.GetComponentName(EntityComponentIndex<T>.Value));
    }

    private EntityTable FindTable(int component)
    {
        for (var i = 0; i < _world.TableCount; i++)
        {
            var table = _world.GetTable(i);
            if (table.HasComponent(component) && table.Count > 0)
            {
                return table;
            }
        }

        Assert.Fail("No table has the component.");
        return default;
    }

    private string GetText()
    {
        return Encoding.UTF8.GetString(_text.AsUtf8());
    }
}
