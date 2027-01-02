// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests.Names;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class WorldTextTests : IDisposable
{
    private readonly World _first;
    private readonly World _second;

    public WorldTextTests()
    {
        LogMessages.Capture();
        TestFieldEditor.Clear();
        _first = World.Create("Same"u8);
        _second = World.Create("Same"u8);
    }

    public void Dispose()
    {
        _second.Destroy();
        _first.Destroy();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAnEntityWithAComponent_WhenItsWorldIsWritten_ThenEachFieldHasALine()
    {
        var position = new TestPosition
        {
            X = 1,
            Y = -2
        };
        _ = _first.CreateEntity().Set(position);

        var lines = Write(_first);

        Assert.Equal("World Same progressed 0 times", lines[0]);
        Assert.Equal("#1 generation 0, row 0 of #1's table", lines[1]);
        Assert.StartsWith("#1 TestPosition ", lines[2], StringComparison.Ordinal);
        Assert.Equal("#1 TestPosition ".Length + 16, lines[2].Length);
        Assert.Equal(["#1 TestPosition.X 1", "#1 TestPosition.Y -2"], lines[3..]);
    }

    [Fact]
    public void GivenATagAndARelationship_WhenTheirWorldIsWritten_ThenTheLinesHaveTheTagAndTheTarget()
    {
        var target = _first.CreateEntity();
        _ = _first.CreateEntity().Add<TestSleeping>().Add<TestFollows>(target);

        var lines = Write(_first);

        Assert.Equal(["#2 TestFollows #1", "#2 TestSleeping"], lines[^2..]);
    }

    [Fact]
    public void GivenASingletonAndASystem_WhenTheirWorldIsWritten_ThenTheirFieldsHaveTheirNames()
    {
        _first.Set(new TestSpeed { Value = 4 });
        _first.AddSystem(new CountingSystem(7));

        var lines = Write(_first);

        Assert.Contains("Singleton TestSpeed.Value 4", lines);
        Assert.Contains(lines, static line => line.StartsWith("System CountingSystem ", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenTwoEntitiesInATable_WhenTheirWorldIsWritten_ThenEachHasItsOwnValues()
    {
        _ = _first.CreateEntity().Set(new TestPosition { X = 1 });
        _ = _first.CreateEntity().Set(new TestPosition { X = 3 });

        var lines = Write(_first);

        Assert.Contains("#1 TestPosition.X 1", lines);
        Assert.Contains("#2 generation 0, row 1 of #1's table", lines);
        Assert.Contains("#2 TestPosition.X 3", lines);
    }

    [Fact]
    public void GivenComponentsThatAreNotNumberedByName_WhenTheirWorldIsWritten_ThenTheyAreSortedByName()
    {
        Assert.True(EntityComponentIndex<TestZone>.Value < EntityComponentIndex<TestPosition>.Value);
        _ = _first.CreateEntity().Set(default(TestZone)).Set(default(TestPosition));

        var lines = Write(_first);

        Assert.StartsWith("#1 TestPosition ", lines[2], StringComparison.Ordinal);
        Assert.Equal("#1 TestZone.Number 0", lines[^1]);
    }

    [Fact]
    public void GivenASystemThatIsNotState_WhenItsWorldIsWritten_ThenItIsLeftOut()
    {
        _first.AddSystem(default(RecordingSystem));

        Assert.Single(Write(_first));
    }

    [Fact]
    public void GivenAFieldOfEachKind_WhenItsWorldIsWritten_ThenItsWholeValueIs()
    {
        var kinds = new TestKinds
        {
            IsOn = true,
            Spot = new Vector2(1, 2.5f),
            Direction = new Vector3(3, 4, 5.25f),
            Phase = SystemPhase.PostUpdate
        };
        _ = _first.CreateEntity().Set(kinds);

        var lines = Write(_first);

        Assert.Equal(["#1 TestKinds.IsOn true", "#1 TestKinds.Spot 1, 2.5", "#1 TestKinds.Direction 3, 4, 5.25", "#1 TestKinds.Phase PostUpdate"], lines[3..]);
    }

    [Fact]
    public void GivenADestroyedEntity_WhenItsWorldIsWritten_ThenItIsLeftOut()
    {
        _first.CreateEntity().Destroy();
        _ = _first.CreateEntity().Set(new TestPosition { X = 1 });
        _first.CreateEntity().Destroy();

        var lines = Write(_first);

        Assert.Equal("#1 generation 1, row 0 of #1's table", lines[1]);
        Assert.DoesNotContain(lines, static line => line.StartsWith("#2", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenOnlyTheLastBitOfANumberDiffers_ThenItsLineDiffers()
    {
        _ = _first.CreateEntity().Set(new TestWeight { Value = 0.1f });
        _ = _second.CreateEntity().Set(new TestWeight { Value = 0.10000001f });

        Assert.Equal("#1 TestWeight.Value 0.1", Write(_first)[^1]);
        Assert.Equal("#1 TestWeight.Value 0.10000001", Write(_second)[^1]);
    }

    [Fact]
    public void WhenAPrivateFieldDiffers_ThenItsComponentsHashDiffers()
    {
        _ = _first.CreateEntity().Set(default(TestState));
        var state = default(TestState);
        state.SetHidden(9);
        _ = _second.CreateEntity().Set(state);

        var first = Write(_first);
        var second = Write(_second);

        Assert.StartsWith("#1 TestState ", first[2], StringComparison.Ordinal);
        Assert.NotEqual(first[2], second[2]);
        Assert.Equal(first[3..], second[3..]);
    }

    [Fact]
    public void WhenAComponentIsNotState_ThenItIsLeftOut()
    {
        _ = _first.CreateEntity().Set(new TestShown { Count = 1 });

        Assert.Equal(2, Write(_first).Length);
    }

    [Fact]
    public void WhenOnlyAMarkedFieldDiffers_ThenTheTextIsTheSame()
    {
        _ = _first.CreateEntity().Set(default(TestState));
        _ = _second.CreateEntity().Set(new TestState { Shown = 9 });

        Assert.Equal(_first.GetStateHash(), _second.GetStateHash());
        Assert.Equal(Write(_first), Write(_second));
    }

    [Fact]
    public void WhenOnlyTheTableOfAnEntityDiffers_ThenTheTextDiffers()
    {
        FillTables(_first, isThirdShown: true);
        FillTables(_second, isThirdShown: false);

        Assert.NotEqual(_first.GetStateHash(), _second.GetStateHash());
        Assert.NotEqual(Write(_first), Write(_second));
    }

    [Fact]
    public void WhenOnlyTheSignOfZeroDiffers_ThenItsLineDiffers()
    {
        _ = _first.CreateEntity().Set(new TestWeight { Value = -0f });

        Assert.Equal("#1 TestWeight.Value -0", Write(_first)[^1]);
    }

    [Theory]
    [InlineData(false, "0.33, 2.00, 3.00, 4.00")]
    [InlineData(true, "0.33333334, 2, 3, 4")]
    public void WhenNumbersAreShown_ThenTheyAreRoundedUnlessOnlyTheStateIs(bool isStateOnly, string expected)
    {
        var text = StringBounded.Create(Memory.Allocator, 256);
        var fields = isStateOnly ? EntityFields.CreateStateOnly<TestFieldEditor>(text) : EntityFields.Create<TestFieldEditor>(text);

        fields.Show("Numbers"u8, new Vector4(1f / 3, 2, 3, 4));

        text.Destroy();
        Assert.Equal(["Numbers: " + expected], TestFieldEditor.ShownFields);
    }

    [Fact]
    public void WhenAMatrixIsShown_ThenItsNumbersAre()
    {
        var text = StringBounded.Create(Memory.Allocator, 256);
        var fields = EntityFields.Create<TestFieldEditor>(text);

        fields.Show("Matrix"u8, Matrix3x2.CreateTranslation(new Vector2(5, 6)));

        text.Destroy();
        Assert.Equal(["Matrix: 1.00, 0.00, 0.00, 1.00, 5.00, 6.00"], TestFieldEditor.ShownFields);
    }

    [Fact]
    public void GivenOnlyTheState_WhenANumberThatCannotChangeIsShown_ThenItIsExact()
    {
        var text = StringBounded.Create(Memory.Allocator, 256);
        var fields = EntityFields.CreateStateOnly<TestFieldEditor>(text);

        fields.Show("Number"u8, 0.10000001f);

        text.Destroy();
        Assert.Equal(["Number: 0.10000001"], TestFieldEditor.ShownFields);
    }

    [Fact]
    public void GivenOnlyTheState_WhenADoubleIsShown_ThenItIsNotCutToAFloat()
    {
        var text = StringBounded.Create(Memory.Allocator, 256);
        var fields = EntityFields.CreateStateOnly<TestFieldEditor>(text);

        fields.Show("Number"u8, 0.123456789012);

        text.Destroy();
        Assert.Equal(["Number: 0.123456789012"], TestFieldEditor.ShownFields);
    }

    private static void FillTables(World world, bool isThirdShown)
    {
        var shown = new TestShown { Count = 1 };
        _ = world.CreateEntity().Set(new TestPosition { X = 1 }).Set(shown);
        _ = world.CreateEntity().Set(new TestPosition { X = 2 });
        var third = world.CreateEntity().Set(new TestPosition { X = 3 });
        if (isThirdShown)
        {
            _ = third.Set(shown);
        }
    }

    private static string[] Write(World world)
    {
        var text = ArrayDynamic.Create<byte>(Memory.Allocator);
        world.WriteText(text);
        var lines = Encoding.UTF8.GetString(text.AsSpan()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        text.Destroy();
        return lines;
    }
}
