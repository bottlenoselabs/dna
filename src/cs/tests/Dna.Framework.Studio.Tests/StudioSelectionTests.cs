// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class StudioSelectionTests : IDisposable
{
    public StudioSelectionTests()
    {
        TestMemory.InitializeShared();
        StudioSelection.Clear();
    }

    public void Dispose()
    {
        StudioConnection.Shutdown();
        StudioSelection.Clear();
    }

    [Fact]
    public void GivenASelectedEntity_WhenItIsDestroyed_ThenNoneIsSelected()
    {
        var world = World.Create("Selection"u8);
        var entity = world.CreateEntity();
        StudioSelection.Select(world, entity);
        var selected = StudioSelection.Entity;

        entity.Destroy();

        var selectedAfter = StudioSelection.Entity;
        world.Destroy();
        Assert.Equal(entity, selected);
        Assert.True(selectedAfter.IsNone);
    }

    [Fact]
    public void GivenASelectedEntity_WhenItsWorldIsDestroyed_ThenNoneIsSelectedInTheNextOne()
    {
        var world = World.Create("Selection"u8);
        StudioSelection.Select(world, world.CreateEntity());

        world.Destroy();
        var next = World.Create("Selection"u8);
        _ = next.CreateEntity();

        var selected = StudioSelection.Entity;
        next.Destroy();
        Assert.True(selected.IsNone);
    }

    [Fact]
    public void WhenAnEntityOfAnotherWorldIsSelected_ThenNoneIs()
    {
        var world = World.Create("Selection"u8);
        var other = World.Create("Other"u8);

        StudioSelection.Select(world, other.CreateEntity());

        var selected = StudioSelection.Entity;
        other.Destroy();
        world.Destroy();
        Assert.True(selected.IsNone);
    }

    [Fact]
    public void GivenASelectedEntity_WhenTheAnswerIsWritten_ThenItHasItsWorldSlotAndGeneration()
    {
        var world = World.Create("Selection"u8);
        _ = world.CreateEntity();
        world.CreateEntity().Destroy();
        var entity = world.CreateEntity();
        var index = WorldList.Count - 1;
        StudioSelection.Select(world, entity);

        var answer = GetAnswer();

        world.Destroy();
        Assert.NotEqual(entity.Slot, (int)entity.Generation);
        Assert.Equal($"\nent selected\t{index}\t{entity.Slot}\t{entity.Generation}\n", answer);
        Assert.Equal("\nent selected\n", GetAnswer());
    }

    [Fact]
    public void GivenASelectedEntity_WhenStudioIsToldThatItIsGone_ThenItIsToldOnce()
    {
        var world = World.Create("Selection"u8);
        var entity = world.CreateEntity();
        StudioSelection.Select(world, entity);
        var isToldWhileAlive = StudioSelection.ClearIfGone();
        world.Destroy();

        var isTold = StudioSelection.ClearIfGone();

        Assert.Equal((false, true), (isToldWhileAlive, isTold));
        Assert.False(StudioSelection.ClearIfGone());
    }

    [Fact]
    public void GivenASelectedEntityThatIsGone_WhenTheClockIsUpdated_ThenStudioIsTold()
    {
        var clock = new StepClock(60);
        StudioConnection.Initialize(true);
        var world = World.Create("Selection"u8);
        StudioSelection.Select(world, world.CreateEntity());
        world.Destroy();

        StudioConnection.Update(ref clock);

        Assert.False(StudioSelection.ClearIfGone());
    }

    [Fact]
    public void GivenASelectedEntityAndAClick_WhenTheConnectionEnds_ThenTheGameHasNeither()
    {
        StudioConnection.Initialize(true);
        var world = World.Create("Selection"u8);
        StudioSelection.Select(world, world.CreateEntity());
        Assert.True(StudioConnection.TryObeyNow("click 120 45"u8));

        StudioConnection.Shutdown();

        var isSelected = !StudioSelection.Entity.IsNone;
        world.Destroy();
        Assert.Equal((false, false), (isSelected, StudioSelection.TryTakeClick(out _)));
    }

    [Fact]
    public void WhenStudioSendsAClick_ThenTheGameTakesItOnce()
    {
        Assert.True(StudioConnection.TryObeyNow("click 120 45"u8));

        var isTaken = StudioSelection.TryTakeClick(out var position);
        var isTakenAgain = StudioSelection.TryTakeClick(out _);

        Assert.Equal((true, new Vector2(120, 45)), (isTaken, position));
        Assert.False(isTakenAgain);
    }

    [Theory]
    [InlineData("click ")]
    [InlineData("click 120")]
    [InlineData("click 120 ")]
    [InlineData("click 120 45 6")]
    [InlineData("click here now")]
    public void WhenAClickCannotBeRead_ThenThereIsNone(string request)
    {
        Assert.True(StudioConnection.TryObeyNow(Encoding.UTF8.GetBytes(request).AsSpan()));

        Assert.False(StudioSelection.TryTakeClick(out _));
    }

    [Fact]
    public void GivenASelectedEntityAndAPausedGame_WhenStudioAsksToShowIt_ThenTheGameTakesItOnce()
    {
        var clock = new StepClock(60) { IsPaused = true };
        var world = World.Create("Selection"u8);
        var entity = world.CreateEntity();
        StudioSelection.Select(world, entity);

        var isAnswered = StudioConnection.TryObey("show"u8, ref clock);

        var isTaken = StudioSelection.TryTakeShow(out var shown);
        var isTakenAgain = StudioSelection.TryTakeShow(out var shownAgain);
        world.Destroy();
        Assert.False(isAnswered);
        Assert.Equal((true, entity), (isTaken, shown));
        Assert.Equal((false, default), (isTakenAgain, shownAgain));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void GivenAGameThatCannotBeChanged_WhenStudioAsksToShowAnEntity_ThenThereIsNone(
        bool isPaused,
        bool isRecordingOrReplaying,
        bool isClient)
    {
        var clock = new StepClock(60) { IsPaused = isPaused };
        var world = World.Create("Selection"u8);
        StudioSelection.Select(world, world.CreateEntity());
        Multiplayer.IsRecordingOrReplaying = isRecordingOrReplaying;
        Multiplayer.IsClient = isClient;

        var isAnswered = StudioConnection.TryObey("show"u8, ref clock);

        Multiplayer.IsRecordingOrReplaying = false;
        Multiplayer.IsClient = false;
        var isTaken = StudioSelection.TryTakeShow(out _);
        world.Destroy();
        Assert.Equal((false, false), (isAnswered, isTaken));
    }

    [Fact]
    public void GivenAnEntityToShow_WhenItIsDestroyed_ThenThereIsNone()
    {
        var clock = new StepClock(60) { IsPaused = true };
        var world = World.Create("Selection"u8);
        var entity = world.CreateEntity();
        StudioSelection.Select(world, entity);
        _ = StudioConnection.TryObey("show"u8, ref clock);

        entity.Destroy();

        var isTaken = StudioSelection.TryTakeShow(out _);
        world.Destroy();
        Assert.False(isTaken);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenAnEntityToShow_WhenTheClockIsUpdated_ThenItIsKeptOnlyWhilePaused(bool isPaused)
    {
        var clock = new StepClock(60) { IsPaused = true };
        var world = World.Create("Selection"u8);
        StudioSelection.Select(world, world.CreateEntity());
        _ = StudioConnection.TryObey("show"u8, ref clock);
        clock.IsPaused = isPaused;

        StudioSelection.Update(clock);

        var isTaken = StudioSelection.TryTakeShow(out _);
        world.Destroy();
        Assert.Equal(isPaused, isTaken);
    }

    [Fact]
    public void GivenASelectedEntityAndAPausedGame_WhenTheClockIsUpdated_ThenThereIsNoneToShow()
    {
        var clock = new StepClock(60) { IsPaused = true };
        var world = World.Create("Selection"u8);
        StudioSelection.Select(world, world.CreateEntity());

        StudioSelection.Update(clock);

        var isTaken = StudioSelection.TryTakeShow(out _);
        world.Destroy();
        Assert.False(isTaken);
    }

    [Fact]
    public void GivenAShowThatFoundNoEntity_WhenOneIsSelected_ThenItIsNotShown()
    {
        var clock = new StepClock(60) { IsPaused = true };
        var world = World.Create("Selection"u8);
        _ = StudioConnection.TryObey("show"u8, ref clock);
        var isNoneTaken = StudioSelection.TryTakeShow(out _);

        StudioSelection.Select(world, world.CreateEntity());

        var isTaken = StudioSelection.TryTakeShow(out _);
        world.Destroy();
        Assert.Equal((false, false), (isNoneTaken, isTaken));
    }

    private static string GetAnswer()
    {
        var answer = StringBounded.Create(Memory.Allocator, 128);
        StudioSelection.WriteAnswer(answer);
        var text = Utf8Strings.ToString(answer);
        answer.Destroy();
        return text;
    }
}
