// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Framework.Tests;
using bottlenoselabs.Dna.Tools;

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
        Assert.Equal(1, _entities.Shown.Worlds.Count);
        Assert.Equal("Game", Encoding.UTF8.GetString(_entities.Shown.GetText(_entities.Shown.Worlds[0].NameOffset, _entities.Shown.Worlds[0].NameLength).AsUtf8()));
        Assert.Equal(2, _entities.Shown.Worlds[0].EntityCount);
        Assert.Equal(1, _entities.Shown.Systems.Count);
        Assert.Equal("MoveSystem", Encoding.UTF8.GetString(_entities.Shown.GetText(_entities.Shown.Systems[0].NameOffset, _entities.Shown.Systems[0].NameLength).AsUtf8()));
        Assert.Equal(1, _entities.Shown.Singletons.Count);
        Assert.Equal("GameClock", Encoding.UTF8.GetString(_entities.Shown.GetText(_entities.Shown.Singletons[0].NameOffset, _entities.Shown.Singletons[0].NameLength).AsUtf8()));
        Assert.Equal(1, _entities.Shown.Tables.Count);
        Assert.Equal("Position, Velocity", Encoding.UTF8.GetString(_entities.Shown.GetText(_entities.Shown.Tables[0].NameOffset, _entities.Shown.Tables[0].NameLength).AsUtf8()));
        Assert.Equal(2, _entities.Shown.Tables[0].Count);
    }

    [Fact]
    public void GivenWorldsThatAreShown_WhenOnlyPartOfTheNextAnswerIsRead_ThenTheyStay()
    {
        Read("ent worlds begin", "ent world\t0\t0\t0\t0\t2\tGame", "ent worlds end");

        Read("ent worlds begin", "ent world\t0\t0\t0\t0\t3\tOther");

        Assert.Equal(1, _entities.Shown.Worlds.Count);
        ref readonly var world = ref _entities.Shown.Worlds[0];
        Assert.Equal((2, "Game"), (world.EntityCount, Encoding.UTF8.GetString(_entities.Shown.GetText(world.NameOffset, world.NameLength).AsUtf8())));
    }

    [Fact]
    public void GivenAPageAndInspectSnapshot_WhenParsed_ThenRowsComponentsAndFieldsAreRead()
    {
        string[] lines =
        [
            "ent page begin\t0\t0\t2\t",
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
    [InlineData("ent page begin\t1\t16\t40\tHungry", true)]
    [InlineData("ent page begin\t1\t0\t10\tHungry", true)]
    [InlineData("ent page begin\t1\t0\t40\tHungry", false)]
    [InlineData("ent page begin\t0\t16\t40\tHungry", false)]
    [InlineData("ent page begin\t1\t16\t40\tHung", false)]
    [InlineData("ent page begin\t1\t16\t40\t", false)]
    public void GivenAPageThatWasAskedFor_WhenAnAnswerIsRead_ThenOnlyItsOwnIsShown(string begin, bool isShown)
    {
        GameEntitiesFunctions.SelectPage(ref _entities, 1);
        _ = _entities.Search.Append("Hungry"u8);
        _entities.FirstEntity = GameEntities.EntitiesPerPage;

        Read(begin, "ent row\t4\t1\t1\t3\t1");

        Assert.Equal(1, _entities.PageWorldIndex);
        Assert.Equal((isShown, isShown), (_entities.HasPage, !_entities.PageEntities.IsEmpty));
    }

    [Fact]
    public void GivenAnEmptyPage_WhenAnotherWorldIsShown_ThenItsPageIsNotReadYet()
    {
        Read("ent page begin\t0\t0\t0\t");

        GameEntitiesFunctions.SelectPage(ref _entities, 1);

        Assert.False(_entities.HasPage);
    }

    [Fact]
    public void GivenAnEmptyPage_WhenAnotherGameStarts_ThenItsPageIsNotReadYet()
    {
        Read("ent page begin\t0\t0\t0\t");

        GameEntitiesFunctions.Reset(ref _entities);

        Assert.False(_entities.HasPage);
    }

    [Fact]
    public void GivenALaterPage_WhenTheSearchChanges_ThenItsFirstPageIsAskedForAtOnce()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sh\n-c\nread a; read b; read c; echo \"$b,$c\""u8, options).Value;
        GameEntitiesFunctions.SelectEntity(ref _entities, 1, 7, 3);
        _entities.IsSelectionUntold = false;
        _entities.FirstEntity = GameEntities.EntitiesPerPage;
        _entities.NextPollTime = DateTime.MaxValue;
        _ = _entities.Search.Append(Encoding.UTF8.GetBytes(new string('x', _entities.Search.Capacity)));

        GameEntitiesFunctions.Search(ref _entities);
        GameEntitiesFunctions.Update(
            ref _entities,
            program,
            true,
            true,
            default);

        var output = ReadAll(program);
        program.Destroy();
        Assert.Equal($"entities\t0\t0\t16\t{new string('x', _entities.Search.Capacity)},entity\t1\t7\t3\n", output);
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

    [Fact]
    public void WhenTheGameSelectsAnEntity_ThenItIsSelectedAndShownOnce()
    {
        Read("ent selected\t1\t7\t3");

        Assert.Equal(GameEntitiesSelectionKind.Entity, _entities.SelectionKind);
        Assert.Equal((1, 7, 3u), (_entities.SelectedWorldIndex, _entities.SelectedSlot, _entities.SelectedGeneration));
        Assert.False(_entities.IsSelectionUntold);
        Assert.True(GameEntitiesFunctions.TryTakeSelectedInGame(ref _entities));
        Assert.False(GameEntitiesFunctions.TryTakeSelectedInGame(ref _entities));
    }

    [Fact]
    public void GivenAnInspectedEntity_WhenTheGameSelectsItAgain_ThenWhatIsShownOfItStays()
    {
        Read("ent selected\t0\t4\t1", "ent inspect begin\t0\tentity\t4\t1\t1", "ent comp\t1\t0\t0\t-1\tPosition");

        Read("ent selected\t0\t4\t1");

        Assert.Equal(1, _entities.InspectedComponents.Count);
    }

    [Theory]
    [InlineData(0, 4, 2)]
    [InlineData(0, 5, 1)]
    [InlineData(1, 4, 1)]
    public void GivenASelectedEntity_WhenTheGameSelectsAnotherLikeIt_ThenThatOneIsSelected(
        int worldIndex,
        int slot,
        uint generation)
    {
        Read("ent selected\t0\t4\t1");

        Read($"ent selected\t{worldIndex}\t{slot}\t{generation}");

        Assert.Equal((worldIndex, slot, generation), (_entities.SelectedWorldIndex, _entities.SelectedSlot, _entities.SelectedGeneration));
    }

    [Fact]
    public void GivenASelection_WhenAnotherGameStarts_ThenItHasNothingToTell()
    {
        Read("ent selected\t0\t4\t1");
        GameEntitiesFunctions.ClearSelection(ref _entities);

        GameEntitiesFunctions.Reset(ref _entities);

        Assert.False(_entities.IsSelectionUntold);
        Assert.False(GameEntitiesFunctions.TryTakeSelectedInGame(ref _entities));
    }

    [Fact]
    public void GivenASelectedEntity_WhenTheGameSelectsNone_ThenNoneIsSelected()
    {
        Read("ent selected\t0\t4\t1");

        Read("ent selected");

        Assert.Equal(GameEntitiesSelectionKind.None, _entities.SelectionKind);
        Assert.False(_entities.IsSelectionUntold);
    }

    [Fact]
    public void GivenASelectedSingleton_WhenTheGameSelectsNone_ThenTheSingletonStays()
    {
        GameEntitiesFunctions.SelectSingleton(ref _entities, 0, 3);
        _entities.IsSelectionUntold = false;

        Read("ent selected");

        Assert.Equal(GameEntitiesSelectionKind.Singleton, _entities.SelectionKind);
    }

    [Fact]
    public void GivenAHiddenPanel_WhenTheSelectionChanges_ThenTheGameIsToldEachOnce()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sh\n-c\nread a; read b; echo \"$a,$b\""u8, options).Value;

        GameEntitiesFunctions.SelectEntity(ref _entities, 1, 7, 3);
        Update(program);
        Update(program);
        GameEntitiesFunctions.ClearSelection(ref _entities);
        Update(program);

        var output = ReadAll(program);
        program.Destroy();
        Assert.Equal("select\t1\t7\t3,select\n", output);
    }

    [Theory]
    [InlineData("ent selected\t0\t4\t1")]
    [InlineData("ent selected")]
    public void GivenAChoiceTheGameWasNotToldOf_WhenAnOlderAnswerIsRead_ThenTheChoiceStays(string answer)
    {
        GameEntitiesFunctions.SelectEntity(ref _entities, 1, 7, 3);

        Read(answer);

        Assert.Equal((GameEntitiesSelectionKind.Entity, 7), (_entities.SelectionKind, _entities.SelectedSlot));
        Assert.True(_entities.IsSelectionUntold);
    }

    [Fact]
    public void GivenAGameThatCannotBeTold_WhenTheSelectionChanges_ThenItIsToldLater()
    {
        GameEntitiesFunctions.SelectEntity(ref _entities, 1, 7, 3);

        Update(default);

        Assert.True(_entities.IsSelectionUntold);
    }

    [Fact]
    public void WhenAnEntityIsToBeShown_ThenTheGameIsToldOnceAfterItsSelection()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sh\n-c\nread a; read b; read c; echo \"$a,$b,$c\""u8, options).Value;

        GameEntitiesFunctions.RequestShow(ref _entities, 1, 7, 3);
        Update(program);
        Update(program);
        GameEntitiesFunctions.ClearSelection(ref _entities);
        Update(program);

        var output = ReadAll(program);
        program.Destroy();
        Assert.Equal("select\t1\t7\t3,show,select\n", output);
    }

    [Fact]
    public void GivenAnInspectedEntity_WhenItIsToBeShown_ThenItStaysInspectedAndTheGameIsToldAgain()
    {
        Read("ent selected\t0\t4\t1", "ent inspect begin\t0\tentity\t4\t1\t1", "ent comp\t1\t0\t0\t-1\tPosition");

        GameEntitiesFunctions.RequestShow(ref _entities, 0, 4, 1);

        Assert.Equal(1, _entities.InspectedComponents.Count);
        Assert.Equal((true, true), (_entities.IsSelectionUntold, _entities.IsShowUntold));
    }

    [Fact]
    public void GivenAnEntityToShowThatTheGameWasNotToldOf_WhenItCanBeTold_ThenItIs()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sh\n-c\nread a; read b; echo \"$a,$b\""u8, options).Value;
        GameEntitiesFunctions.RequestShow(ref _entities, 1, 7, 3);
        Update(default);

        Update(program);

        var output = ReadAll(program);
        program.Destroy();
        Assert.Equal("select\t1\t7\t3,show\n", output);
        Assert.False(_entities.IsShowUntold);
    }

    [Fact]
    public void GivenAnEntityToShow_WhenAnotherIsSelected_ThenThatOneIsNotShown()
    {
        GameEntitiesFunctions.RequestShow(ref _entities, 1, 7, 3);

        GameEntitiesFunctions.SelectEntity(ref _entities, 1, 8, 1);

        Assert.False(_entities.IsShowUntold);
    }

    [Theory]
    [InlineData(4, (int)GameEntitiesSelectionKind.None)]
    [InlineData(5, (int)GameEntitiesSelectionKind.Entity)]
    public void GivenASelectedEntity_WhenOneIsDestroyed_ThenOnlyItsOwnSelectionIsCleared(int destroyedSlot, int kind)
    {
        Read("ent selected\t0\t4\t1");

        GameEntitiesFunctions.RequestDestroy(
            ref _entities,
            default,
            0,
            destroyedSlot,
            1);

        Assert.Equal((GameEntitiesSelectionKind)kind, _entities.SelectionKind);
    }

    private static string ReadAll(ChildProgram program)
    {
        var start = Stopwatch.GetTimestamp();
        var text = string.Empty;
        var bytes = new byte[256];
        while (!text.Contains('\n', StringComparison.Ordinal))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(30));
            var length = program.ReadOutput(bytes, out _);
            text += Encoding.UTF8.GetString(bytes, 0, length);
            System.Threading.Thread.Sleep(1);
        }

        return text;
    }

    private void Update(in ChildProgram program)
    {
        GameEntitiesFunctions.Update(
            ref _entities,
            program,
            true,
            false,
            default);
    }

    private void Read(params string[] lines)
    {
        foreach (var line in lines)
        {
            Assert.True(GameEntitiesFunctions.TryReadLine(ref _entities, Encoding.UTF8.GetBytes(line).AsSpan()));
        }
    }
}
