// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityInspectTests : IDisposable
{
    private const int TextCapacity = 256;
    private const int NoComponent = -1;

    private readonly World _world;
    private readonly StringBounded _text;
    private int _component = NoComponent;
    private int _system = NoComponent;
    private EntityTable _table;
    private bool _isTableInspected;

    public EntityInspectTests()
    {
        LogMessages.Capture();
        TestFieldEditor.Clear();
        _world = World.Create("Test"u8);
        _text = StringBounded.Create(Memory.Allocator, TextCapacity);
    }

    public void Dispose()
    {
        _text.Destroy();
        _world.Destroy();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAComponentInATable_WhenItsFieldIsEdited_ThenOnlyThatFieldChanges()
    {
        var position = new TestPosition
        {
            X = 1,
            Y = 2
        };
        var entity = _world.CreateEntity().Set(position);
        _component = EntityComponentIndex<TestPosition>.Value;
        _table = FindTable(_component);
        _isTableInspected = true;
        TestFieldEditor.FieldToChange = "X";
        TestFieldEditor.Number = 5;

        Show();

        Assert.Equal(5, entity.Get<TestPosition>().X);
        Assert.Equal(2, entity.Get<TestPosition>().Y);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASingletonWithAFieldThatCannotChange_WhenAnotherIsEdited_ThenThatOneIsOnlyShown()
    {
        var record = new TestRecord
        {
            Order = 3,
            Runs = 2,
            CountDuringRun = 1
        };
        _world.Set(record);
        _component = EntityComponentIndex<TestRecord>.Value;
        TestFieldEditor.FieldToChange = "Runs";
        TestFieldEditor.Number = 3;

        Show();

        Assert.True(_world.HasSingleton(_component));
        Assert.Equal(["Order: 3"], TestFieldEditor.ShownFields);
        Assert.Equal(3, _world.Get<TestRecord>().Order);
        Assert.Equal(3, _world.Get<TestRecord>().Runs);
        Assert.Equal(1, _world.Get<TestRecord>().CountDuringRun);
    }

    [Fact]
    public void GivenAnEnum_WhenAnotherOptionIsChosen_ThenItsCurrentOneIsShownAndTheOtherIsKept()
    {
        var phased = new TestPhased
        {
            Phase = SystemPhase.PreUpdate
        };
        _world.Set(phased);
        _component = EntityComponentIndex<TestPhased>.Value;
        TestFieldEditor.FieldToChange = "Phase";
        TestFieldEditor.OptionToChoose = "PostUpdate";

        Show();

        Assert.Equal(["Phase: PreUpdate"], TestFieldEditor.ShownFields);
        Assert.Equal(SystemPhase.PostUpdate, _world.Get<TestPhased>().Phase);
    }

    [Fact]
    public void GivenASystem_WhenItIsInspected_ThenItHasItsNameAndPhaseAndShowsItsFields()
    {
        var system = new RecordingSystem
        {
            Number = 7
        };
        _world.AddSystem(system, SystemPhase.PostUpdate);
        _system = 0;

        Show();

        Assert.Equal(1, _world.SystemCount);
        Assert.Equal("RecordingSystem", Encoding.UTF8.GetString(_world.GetSystemName(0).AsUtf8()));
        Assert.Equal(SystemPhase.PostUpdate, _world.GetSystemPhase(0));
        Assert.Empty(TestFieldEditor.EditedFields);
        Assert.Contains("DestroyCount: int*", TestFieldEditor.ShownFields);
    }

    [Fact]
    public void GivenANumberThatIsNoComponents_WhenItIsInspected_ThenNothingIsShown()
    {
        var target = _world.CreateEntity();
        _ = _world.CreateEntity().Add<TestFollows>(target);
        _table = FindTable(EntityComponentIndex<TestFollows>.Value);
        _isTableInspected = true;
        _component = World.MaximumComponentCount;

        Show();

        Assert.False(_world.HasSingleton(World.MaximumComponentCount));
        Assert.False(_table.HasComponent(-1));
        Assert.False(_table.HasComponent(World.MaximumComponentCount));
        Assert.True(_table.GetTarget(World.MaximumComponentCount, 0).IsNone);
        Assert.False(EntityComponents.IsTag(World.MaximumComponentCount));
        Assert.False(EntityComponents.IsRelationship(World.MaximumComponentCount));
        Assert.Empty(TestFieldEditor.EditedFields);
        Assert.Empty(TestFieldEditor.ShownFields);
    }

    private void Show()
    {
        var fields = EntityFields.Create<TestFieldEditor>(_text);
        if (_system != NoComponent)
        {
            _world.InspectSystem(_system, fields);
        }
        else if (_isTableInspected)
        {
            _table.InspectComponent(
                _component,
                0,
                fields);
        }
        else
        {
            _world.InspectSingleton(_component, fields);
        }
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
}
