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

    private static string GetAnswer()
    {
        var answer = StringBounded.Create(Memory.Allocator, 128);
        StudioSelection.WriteAnswer(answer);
        var text = Utf8Strings.ToString(answer);
        answer.Destroy();
        return text;
    }
}
