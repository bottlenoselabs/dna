// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityTypeTests : IDisposable
{
    private const int TextCapacity = 256;

    private readonly World _world;
    private readonly StringBounded _text;

    public EntityTypeTests()
    {
        LogMessages.Capture();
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
    public void GivenTypesUsedInCode_WhenTheirNamesAreRead_ThenTheyAreAsInTheCode()
    {
        Assert.Equal("TestPosition", GetName<TestPosition>());
        Assert.Equal("TestMarker", GetName<TestMarker>());
        Assert.Equal("TestFollows", GetName<TestFollows>());
        Assert.Equal("ChildOf", GetName<ChildOf>());
    }

    [Fact]
    public void GivenTypesUsedInCode_WhenTheirNumbersAreRead_ThenTheyAreInNameOrder()
    {
        int[] numbers =
        [
            EntityComponentIndex<ChildOf>.Value,
            EntityComponentIndex<TestFollows>.Value,
            EntityComponentIndex<TestMarker>.Value,
            EntityComponentIndex<TestPosition>.Value,
            EntityComponentIndex<TestSpeed>.Value
        ];

        for (var i = 1; i < numbers.Length; i++)
        {
            Assert.True(numbers[i - 1] < numbers[i]);
        }
    }

    [Fact]
    public void GivenATypeThatWasUsed_WhenItIsNamed_ThenItKeepsItsNumber()
    {
        const ulong nameHash = 7;
        var used = EntityComponentIndex<UnnamedComponent>.Value;

        var registered = EntityComponentIndex<UnnamedComponent>.Register(nameHash);

        Assert.Equal(used, registered);
        Assert.Equal(used, EntityComponentIndex<UnnamedComponent>.Value);
        Assert.Equal(used, EntityComponentIndex<UnnamedComponent>.Register(nameHash));
    }

    [Fact]
    public void GivenAWorld_WhenATypeIsRegistered_ThenTheWorldKnowsItsName()
    {
        NumberedDescriber<LateTag>.Number = 8;

        unsafe
        {
            new EntityRegistry(EntityRegistry.Current).AddTag<LateTag, NumberedDescriber<LateTag>>();
        }

        Assert.Equal("Numbered", GetName<LateTag>());
    }

    [Fact]
    public void GivenTypesUsedInCode_WhenTheirKindsAreRead_ThenEachHasItsOwn()
    {
        Assert.True(EntityComponents.IsTag(EntityComponentIndex<TestMarker>.Value));
        Assert.True(EntityComponents.IsRelationship(EntityComponentIndex<TestFollows>.Value));
        Assert.True(EntityComponents.DataMask.Has(EntityComponentIndex<TestPosition>.Value));
    }

    [Fact]
    public void GivenARelationship_WhenItsTargetIsReadFromItsTable_ThenItIsFound()
    {
        var target = _world.CreateEntity();
        _ = _world.CreateEntity().Add<TestFollows>(target);
        var component = EntityComponentIndex<TestFollows>.Value;

        var found = FindTable(component).GetTarget(component, 0);

        Assert.Equal(target, found);
    }

    [Fact]
    public void GivenAnEntityThatWasWritten_WhenItIsDestroyedAndWritten_ThenItsTextSaysSo()
    {
        var entity = _world.CreateEntity();
        EntityFields.Write(_text, entity);
        var alive = GetText();
        _text.Clear();

        entity.Destroy();
        EntityFields.Write(_text, entity);

        Assert.Equal('#', alive[0]);
        Assert.True(int.TryParse(alive.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out _));
        Assert.Equal(alive + ", destroyed", GetText());
    }

    [Fact]
    public void WhenNoEntityIsWritten_ThenItsTextIsNone()
    {
        EntityFields.Write(_text, default);

        Assert.Equal("none", GetText());
    }

    private string GetName<T>()
        where T : unmanaged
    {
        return Encoding.UTF8.GetString(_world.GetComponentName(EntityComponentIndex<T>.Value).AsUtf8());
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
