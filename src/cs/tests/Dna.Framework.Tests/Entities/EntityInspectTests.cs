// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class EntityInspectTests : IDisposable
{
    private const int Size = 512;
    private const int TextCapacity = 256;
    private const int NoComponent = -1;
    private const float RowSpacing = UiSizes.Space1;

    private static readonly UiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(400, 400)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private readonly World _world;
    private readonly StringFixed _text;
    private int _component = NoComponent;
    private int _system = NoComponent;
    private EntityTable _table;
    private bool _isTableInspected;

    public EntityInspectTests()
    {
        LogMessages.Capture();
        _world = World.Create("Test"u8);
        _text = StringFixed.Create(Memory.Allocator, TextCapacity);
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        _text.Destroy();
        _world.Destroy();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAComponentInATable_WhenItsFieldIsEdited_ThenOnlyThatFieldChanges()
    {
        InitializeOrSkip();
        var position = new TestPosition
        {
            X = 1,
            Y = 2
        };
        var entity = _world.CreateEntity().Set(position);
        _component = EntityComponentIndex<TestPosition>.Value;
        _table = FindTable(_component);
        _isTableInspected = true;
        Show();
        FocusWithTheKeys();

        Assert.True(Type('5'));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.Equal(5, entity.Get<TestPosition>().X);
        Assert.Equal(2, entity.Get<TestPosition>().Y);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASingletonWithAFieldThatCannotChange_WhenTheKeysEditAField_ThenThatOneIsSkipped()
    {
        InitializeOrSkip();
        var record = new TestRecord
        {
            Order = 3,
            Runs = 2,
            CountDuringRun = 1
        };
        _world.Set(record);
        _component = EntityComponentIndex<TestRecord>.Value;
        Show();
        FocusWithTheKeys();

        Assert.True(Down(Key.UpArrow));
        Show();

        Assert.True(_world.HasSingleton(_component));
        Assert.Equal(3, _world.Get<TestRecord>().Order);
        Assert.Equal(3, _world.Get<TestRecord>().Runs);
        Assert.Equal(1, _world.Get<TestRecord>().CountDuringRun);
    }

    [Fact]
    public void GivenASystem_WhenItIsInspected_ThenItHasItsNameAndPhaseAndShowsItsFields()
    {
        InitializeOrSkip();
        var system = new RecordingSystem
        {
            Number = 7
        };
        _world.AddSystem(system, SystemPhase.PostUpdate);
        _system = 0;

        Show();

        Assert.Equal(1, _world.SystemCount);
        Assert.Equal("RecordingSystem", Encoding.UTF8.GetString(_world.GetSystemName(0)));
        Assert.Equal(SystemPhase.PostUpdate, _world.GetSystemPhase(0));
        var destroyCount = Ui.State.WindowLayout.LastItem.Rectangle;
        Assert.Equal(Ui.MeasureText("int*"u8, UiTextStyle.Value).X, destroyCount.Size.X);
        Assert.Equal(Ui.State.WindowLayout.ContentTopLeft.Y + UiSizes.RowHeight + RowSpacing, destroyCount.Position.Y);
    }

    [Fact]
    public void GivenANumberThatIsNoComponents_WhenItIsInspected_ThenNothingIsShown()
    {
        InitializeOrSkip();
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
        Assert.False(Ui.State.WindowLayout.LastItem.IsPlaced);
    }

    private void FocusWithTheKeys()
    {
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
    }

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static bool Type(int character)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private void Show()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.BeginForm();
        var fields = EntityFields.Create<EditorFields>(_text);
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

        Ui.EndForm();
        Ui.EndWindow();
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

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
