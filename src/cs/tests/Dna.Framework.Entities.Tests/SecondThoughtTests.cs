// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class SecondThoughtTests : IDisposable
{
    private readonly World _world;

    public SecondThoughtTests()
    {
        LogMessages.Capture();
        _world = World.Create("SecondThoughts"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAnEntityWithAComponent_WhenASystemRemovesItThenSetsIt_ThenItHasTheNewValue()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });

        Run(SecondThought.RemoveThenSet, entity);

        Assert.True(entity.Has<TestSpeed>());
        Assert.Equal(3, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenAnEntityWithAComponent_WhenASystemRemovesItThenSetsItThenRemovesIt_ThenItIsGone()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });

        Run(SecondThought.RemoveThenSetThenRemove, entity);

        Assert.False(entity.Has<TestSpeed>());
    }

    [Fact]
    public void GivenAnEntityWithATag_WhenASystemRemovesItThenAddsIt_ThenItHasIt()
    {
        var entity = _world.CreateEntity().Add<TestSleeping>();

        Run(SecondThought.RemoveThenAdd, entity);

        Assert.True(entity.Has<TestSleeping>());
    }

    [Fact]
    public void GivenAnEntityWithoutAComponent_WhenASystemSetsItThenRemovesIt_ThenItIsGone()
    {
        var entity = _world.CreateEntity();

        Run(SecondThought.SetThenRemove, entity);

        Assert.False(entity.Has<TestSpeed>());
    }

    [Fact]
    public void GivenAnEntityWithoutATag_WhenASystemAddsItThenRemovesIt_ThenItIsGone()
    {
        var entity = _world.CreateEntity();

        Run(SecondThought.AddThenRemove, entity);

        Assert.False(entity.Has<TestSleeping>());
    }

    [Fact]
    public void GivenAnEntityWithoutAParent_WhenASystemGivesItOneThenRemovesIt_ThenItHasNone()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity();

        Run(SecondThought.AdoptThenRemove, entity, target);

        Assert.False(entity.Has<ChildOf>());
    }

    [Fact]
    public void GivenAChild_WhenASystemRemovesItsParentThenGivesItAnother_ThenItHasTheOther()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity().Add<ChildOf>(_world.CreateEntity());

        Run(SecondThought.RemoveThenAdopt, entity, target);

        Assert.Equal(target, entity.GetTarget<ChildOf>());
    }

    [Fact]
    public void WhenASystemMakesAnEntityOfAKindThenRemovesAComponent_ThenItIsGone()
    {
        Run(SecondThought.MakeOfAKindThenRemove, default);

        Assert.Equal(1, _world.Query<TestPosition>().Count);
        Assert.Equal(0, _world.Query<TestSpeed>().Count);
    }

    [Fact]
    public void WhenASystemGivesAnEntityAParentThenDestroysTheParent_ThenBothAreGone()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity();

        Run(SecondThought.AdoptThenDestroyTheTarget, entity, target);

        Assert.False(target.IsAlive);
        Assert.False(entity.IsAlive);
    }

    [Fact]
    public void WhenASystemDestroysAParentThenGivesItAChild_ThenBothAreGone()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity();

        Run(SecondThought.DestroyTheTargetThenAdopt, entity, target);

        Assert.False(target.IsAlive);
        Assert.False(entity.IsAlive);
    }

    [Fact]
    public void WhenASystemDestroysATargetThenAddsARelationshipToIt_ThenTheEntityStaysWithoutIt()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity();

        Run(SecondThought.DestroyTheTargetThenLike, entity, target);

        Assert.False(target.IsAlive);
        Assert.True(entity.IsAlive);
        Assert.False(entity.Has<TestLikes>());
    }

    [Fact]
    public void GivenAnEntityThatLikesAnother_WhenASystemDestroysATargetThenAddsItInstead_ThenItLikesNone()
    {
        var target = _world.CreateEntity();
        var entity = _world.CreateEntity().Add<TestLikes>(_world.CreateEntity());

        Run(SecondThought.DestroyTheTargetThenLike, entity, target);

        Assert.True(entity.IsAlive);
        Assert.False(entity.Has<TestLikes>());
    }

    [Fact]
    public void GivenAnEntityWithoutAComponent_WhenASystemSetsItThenRemovesItThenSetsIt_ThenItHasTheLastValue()
    {
        var entity = _world.CreateEntity();

        Run(SecondThought.SetThenRemoveThenSet, entity);

        Assert.Equal(3, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenTwoEntitiesWithAComponent_WhenASystemRemovesItFromOneAndSetsItOnTheOther_ThenOnlyTheOtherHasIt()
    {
        var other = _world.CreateEntity().Set(new TestSpeed { Value = 1 });
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 });

        Run(SecondThought.RemoveThenSetAnother, entity, other);

        Assert.False(entity.Has<TestSpeed>());
        Assert.Equal(2, other.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenAChild_WhenASystemDestroysAnotherParentThenGivesItThatOne_ThenItIsGone()
    {
        var target = _world.CreateEntity();
        var parent = _world.CreateEntity();
        var entity = _world.CreateEntity().Add<ChildOf>(parent);

        Run(SecondThought.DestroyTheTargetThenAdopt, entity, target);

        Assert.False(entity.IsAlive);
        Assert.True(parent.IsAlive);
    }

    [Fact]
    public void GivenAnEntityThatASystemChanged_WhenAParentItDoesNotHaveIsRemoved_ThenItsOtherTargetIsKept()
    {
        var liked = _world.CreateEntity();
        var entity = _world.CreateEntity().Add<TestLikes>(liked);
        Run(SecondThought.SetThenRemoveThenSet, entity);

        _ = entity.Remove<ChildOf>();

        Assert.Equal(liked, entity.GetTarget<TestLikes>());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnEntityWithTwoComponents_WhenASystemRemovesBothThenSetsOne_ThenItHasOnlyThatOne()
    {
        var entity = _world.CreateEntity().Set(new TestSpeed { Value = 1 }).Add<TestSleeping>();

        Run(SecondThought.RemoveTwoThenSetOne, entity);

        Assert.Equal(2, entity.Get<TestSpeed>().Value);
        Assert.False(entity.Has<TestSleeping>());
    }

    private void Run(
        SecondThought secondThought,
        Entity entity,
        Entity target = default)
    {
        var system = new SecondThoughtSystem
        {
            SecondThought = secondThought,
            Entity = entity,
            Target = target
        };
        _world.Run(system);

        Assert.Empty(LogMessages.Messages);
    }
}
