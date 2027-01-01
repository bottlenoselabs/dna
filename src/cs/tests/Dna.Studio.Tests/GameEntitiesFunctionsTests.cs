// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class GameEntitiesFunctionsTests : IDisposable
{
    private GameEntities _entities;

    public GameEntitiesFunctionsTests()
    {
        TestMemory.InitializeShared();
        _entities = GameEntities.Create();
    }

    public void Dispose()
    {
        _entities.Destroy();
    }

    [Fact]
    public void GivenAWorldsSnapshot_WhenParsed_ThenWorldsSystemsSingletonsAndTablesAreRead()
    {
        string[] lines =
        [
            "ent worlds begin",
            "ent world\t0\t1\t1\t1\t2\tGame",
            "ent sys\t0\t0\tMoveSystem",
            "ent sing\t0\t3\tGameClock",
            "ent table\t0\t0\t2\tPosition, Velocity",
            "ent worlds end"
        ];

        Read(lines);

        Assert.True(_entities.HasWorlds);
        Assert.False(_entities.IsWaiting);
        Assert.Equal(1, _entities.Worlds.Count);
        Assert.Equal("Game", Encoding.UTF8.GetString(GameEntitiesFunctions.GetWorldText(_entities, _entities.Worlds[0].NameOffset, _entities.Worlds[0].NameLength).AsUtf8()));
        Assert.Equal(2, _entities.Worlds[0].EntityCount);
        Assert.Equal(1, _entities.Systems.Count);
        Assert.Equal("MoveSystem", Encoding.UTF8.GetString(GameEntitiesFunctions.GetWorldText(_entities, _entities.Systems[0].NameOffset, _entities.Systems[0].NameLength).AsUtf8()));
        Assert.Equal(1, _entities.Singletons.Count);
        Assert.Equal("GameClock", Encoding.UTF8.GetString(GameEntitiesFunctions.GetWorldText(_entities, _entities.Singletons[0].NameOffset, _entities.Singletons[0].NameLength).AsUtf8()));
        Assert.Equal(1, _entities.Tables.Count);
        Assert.Equal("Position, Velocity", Encoding.UTF8.GetString(GameEntitiesFunctions.GetWorldText(_entities, _entities.Tables[0].NameOffset, _entities.Tables[0].NameLength).AsUtf8()));
        Assert.Equal(2, _entities.Tables[0].Count);
    }

    [Fact]
    public void GivenAPageAndInspectSnapshot_WhenParsed_ThenRowsComponentsAndFieldsAreRead()
    {
        string[] lines =
        [
            "ent page begin\t0\t0\t2",
            "ent row\t4\t1\t1\t3\t1",
            "ent row\t5\t2\t0\t1\t0",
            "ent page end",
            "ent inspect begin\t0\tentity\t4\t1\t1",
            "ent comp\t1\t0\t0\t-1\tPosition",
            "ent field\tX\t12.50",
            "ent field\tY\t-4.00",
            "ent comp\t2\t1\t0\t-1\tPlayerTag",
            "ent comp\t3\t0\t1\t9\tChildOf",
            "ent inspect end"
        ];

        GameEntitiesFunctions.SelectEntity(
            ref _entities,
            0,
            4,
            1);
        Read(lines);

        Assert.Equal(2, _entities.TotalEntities);
        Assert.Equal(2, _entities.PageEntities.Count);
        Assert.Equal(4, _entities.PageEntities[0].Slot);
        Assert.True(_entities.PageEntities[0].IsAlive);
        Assert.False(_entities.PageEntities[1].IsAlive);
        Assert.True(_entities.PageEntities[0].CanDestroy);
        Assert.False(_entities.PageEntities[1].CanDestroy);
        Assert.True(_entities.CanDestroySelection);

        Assert.Equal(3, _entities.InspectedComponents.Count);
        Assert.Equal(2, _entities.InspectedComponents[0].FieldCount);
        Assert.True(_entities.InspectedComponents[1].IsTag);
        Assert.True(_entities.InspectedComponents[2].IsRelationship);
        Assert.Equal(9, _entities.InspectedComponents[2].TargetSlot);

        Assert.Equal("X", Encoding.UTF8.GetString(GameEntitiesFunctions.GetInspectText(_entities, _entities.InspectedFields[0].NameOffset, _entities.InspectedFields[0].NameLength).AsUtf8()));
        Assert.Equal("12.50", Encoding.UTF8.GetString(GameEntitiesFunctions.GetInspectText(_entities, _entities.InspectedFields[0].ValueOffset, _entities.InspectedFields[0].ValueLength).AsUtf8()));
    }

    [Fact]
    public void GivenAnInspectedEntity_WhenAnotherIsSelected_ThenTheLateAnswerIsIgnored()
    {
        GameEntitiesFunctions.SelectEntity(
            ref _entities,
            0,
            4,
            1);
        Read("ent inspect begin\t0\tentity\t4\t1\t1", "ent comp\t1\t0\t0\t-1\tPosition", "ent field\tX\t12.50");

        GameEntitiesFunctions.SelectEntity(
            ref _entities,
            0,
            5,
            1);
        Read("ent inspect begin\t0\tentity\t4\t1\t1", "ent comp\t1\t0\t0\t-1\tPosition", "ent field\tX\t12.50");
        Read("ent inspect begin\t0\tmissing\t4\t1");

        Assert.False(_entities.CanDestroySelection);
        Assert.False(_entities.IsMissingSelection);
        Assert.True(_entities.InspectedComponents.IsEmpty);
        Assert.True(_entities.InspectedFields.IsEmpty);
    }

    [Theory]
    [InlineData("ent inspect begin\t0\tsingleton\t3\t0", true)]
    [InlineData("ent inspect begin\t1\tsingleton\t3\t0", false)]
    [InlineData("ent inspect begin\t0\tsingleton\t4\t0", false)]
    [InlineData("ent inspect begin\t0\tentity\t3\t0\t1", false)]
    public void GivenASelectedSingleton_WhenAnAnswerIsRead_ThenOnlyItsOwnIsShown(string begin, bool isShown)
    {
        GameEntitiesFunctions.SelectSingleton(
            ref _entities,
            0,
            3);

        Read(begin, "ent comp\t3\t0\t0\t-1\tClimate");

        Assert.Equal(isShown, !_entities.InspectedComponents.IsEmpty);
    }

    [Fact]
    public void GivenTwoOpenWorlds_WhenTheyAreShown_ThenTheFirstKeepsItsPageUntilTheOtherIsChosen()
    {
        for (var frame = 0; frame < 3; frame++)
        {
            GameEntitiesFunctions.BeginShow(ref _entities);
            Assert.True(GameEntitiesFunctions.TryShowPage(ref _entities, 0));
            Assert.False(GameEntitiesFunctions.TryShowPage(ref _entities, 1));
        }

        GameEntitiesFunctions.SelectPage(ref _entities, 1);
        GameEntitiesFunctions.BeginShow(ref _entities);

        Assert.False(GameEntitiesFunctions.TryShowPage(ref _entities, 0));
        Assert.True(GameEntitiesFunctions.TryShowPage(ref _entities, 1));
    }

    [Fact]
    public void GivenAWorldThatIsClosed_WhenAnotherIsOpen_ThenItTakesThePage()
    {
        GameEntitiesFunctions.BeginShow(ref _entities);
        Assert.True(GameEntitiesFunctions.TryShowPage(ref _entities, 0));
        Read("ent page begin\t0\t0\t1", "ent row\t4\t1\t1\t3\t1");

        GameEntitiesFunctions.BeginShow(ref _entities);
        GameEntitiesFunctions.BeginShow(ref _entities);

        Assert.True(GameEntitiesFunctions.TryShowPage(ref _entities, 1));
        Assert.True(_entities.PageEntities.IsEmpty);
    }

    [Theory]
    [InlineData("ent page begin\t1\t16\t40", true)]
    [InlineData("ent page begin\t1\t9\t10", true)]
    [InlineData("ent page begin\t1\t0\t40", false)]
    [InlineData("ent page begin\t0\t16\t40", false)]
    public void GivenAPageThatWasAskedFor_WhenAnAnswerIsRead_ThenOnlyItsOwnIsShown(string begin, bool isShown)
    {
        GameEntitiesFunctions.SelectPage(ref _entities, 1);
        _entities.FirstEntity = GameEntities.EntitiesPerPage;

        Read(begin, "ent row\t4\t1\t1\t3\t1");

        Assert.Equal(1, _entities.PageWorldIndex);
        Assert.Equal(isShown, !_entities.PageEntities.IsEmpty);
    }

    [Fact]
    public void GivenAnUnrelatedLine_WhenParsed_ThenItIsIgnored()
    {
        Assert.False(GameEntitiesFunctions.TryReadLine(ref _entities, "perf end"u8));
        Assert.False(_entities.HasWorlds);
    }

    [Fact]
    public void GivenASelection_WhenClearedOrMissing_ThenStateIsReset()
    {
        GameEntitiesFunctions.SelectEntity(
            ref _entities,
            0,
            4,
            1);
        Assert.Equal(GameEntitiesSelectionKind.Entity, _entities.SelectionKind);

        Assert.True(GameEntitiesFunctions.TryReadLine(ref _entities, "ent inspect begin\t0\tmissing\t4\t1"u8));
        Assert.True(_entities.IsMissingSelection);

        GameEntitiesFunctions.ClearSelection(ref _entities);
        Assert.Equal(GameEntitiesSelectionKind.None, _entities.SelectionKind);
        Assert.False(_entities.IsMissingSelection);
    }

    private void Read(params string[] lines)
    {
        foreach (var line in lines)
        {
            Assert.True(GameEntitiesFunctions.TryReadLine(ref _entities, Encoding.UTF8.GetBytes(line).AsSpan()));
        }
    }
}
