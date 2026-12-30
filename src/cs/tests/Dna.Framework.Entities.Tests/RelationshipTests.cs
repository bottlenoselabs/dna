// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class RelationshipTests : IDisposable
{
    private readonly World _world;

    public RelationshipTests()
    {
        LogMessages.Capture();
        _world = World.Create("Relationships"u8);
    }

    public void Dispose()
    {
        _world.Destroy();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAnEntityIsGivenARelationship_ThenItHasItsTarget()
    {
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity().Add<ChildOf>(parent);

        Assert.True(child.Has<ChildOf>());
        Assert.Equal(parent, child.GetTarget<ChildOf>());
        Assert.True(parent.GetTarget<ChildOf>().IsNone);
    }

    [Fact]
    public void WhenAnEntityIsGivenTwoRelationships_ThenItHasTheTargetOfEach()
    {
        var parent = _world.CreateEntity();
        var liked = _world.CreateEntity();

        var child = _world.CreateEntity().Add<ChildOf>(parent).Add<TestLikes>(liked);

        Assert.Equal(parent, child.GetTarget<ChildOf>());
        Assert.Equal(liked, child.GetTarget<TestLikes>());
    }

    [Fact]
    public void GivenAChildWhoseParentWasReplaced_WhenTheFirstIsDestroyed_ThenTheChildStaysWithTheSecond()
    {
        var first = _world.CreateEntity();
        var second = _world.CreateEntity();
        var child = _world.CreateEntity().Add<ChildOf>(first).Add<ChildOf>(second);

        first.Destroy();

        Assert.True(child.IsAlive);
        Assert.Equal(second, child.GetTarget<ChildOf>());
    }

    [Fact]
    public void GivenAChildWhoseRelationshipWasRemoved_WhenItsParentIsDestroyed_ThenItStaysWithoutATarget()
    {
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity().Add<ChildOf>(parent).Remove<ChildOf>();

        parent.Destroy();

        Assert.True(child.IsAlive);
        Assert.False(child.Has<ChildOf>());
        Assert.True(child.GetTarget<ChildOf>().IsNone);
    }

    [Fact]
    public void GivenAParentWithChildrenAndTheirs_WhenItIsDestroyed_ThenTheyAreToo()
    {
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity().Set(new TestSpeed { Value = 1 }).Add<ChildOf>(parent);
        var grandchild = _world.CreateEntity().Add<ChildOf>(child);
        var other = _world.CreateEntity().Set(new TestSpeed { Value = 2 });

        parent.Destroy();

        Assert.False(child.IsAlive);
        Assert.False(grandchild.IsAlive);
        Assert.True(other.IsAlive);
        Assert.Equal(1, _world.Count);
    }

    [Fact]
    public void GivenAnArrayOnTheThreadsStack_WhenAParentIsDestroyed_ThenItKeepsItsItemsAndIsStillOnTop()
    {
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity().Add<ChildOf>(parent);
        var items = Memory.LocalStack.CreateArrayBounded<long>(2);
        _ = items.Add(1);

        parent.Destroy();

        _ = items.Add(2);
        Assert.False(child.IsAlive);
        Assert.Equal([1, 2], items.AsSpan());
        items.Destroy();
        Assert.False(items.IsAlive);
    }

    [Fact]
    public void GivenAParentWithALargeFamily_WhenItIsDestroyed_ThenTheWholeFamilyIsToo()
    {
        var parent = _world.CreateEntity();
        var other = _world.CreateEntity();
        var family = new List<Entity>();
        for (var i = 0; i < 5; i++)
        {
            var child = _world.CreateEntity().Add<ChildOf>(parent);
            family.Add(child);
            for (var j = 0; j < 5; j++)
            {
                family.Add(_world.CreateEntity().Add<ChildOf>(child));
                family.Add(_world.CreateEntity().Add<TestLikes>(other).Add<ChildOf>(family[^1]));
            }
        }

        parent.Destroy();

        Assert.DoesNotContain(family, static entity => entity.IsAlive);
        Assert.True(other.IsAlive);
        Assert.Equal(1, _world.Count);
    }

    [Fact]
    public void GivenAChildThatAlsoLikesItsParent_WhenTheParentIsDestroyed_ThenTheChildIsToo()
    {
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity().Add<ChildOf>(parent).Add<TestLikes>(parent);

        parent.Destroy();

        Assert.False(child.IsAlive);
        Assert.Equal(0, _world.Count);
    }

    [Fact]
    public void GivenAParentWithManyChildren_WhenItIsDestroyed_ThenWhatThatNeedsIsTheWorldsMemory()
    {
        const int childCount = 10_000;
        var parent = _world.CreateEntity();
        for (var i = 0; i < childCount; i++)
        {
            _ = _world.CreateEntity().Add<ChildOf>(parent);
        }

        var before = GetAllocatedBytes();

        parent.Destroy();

        var firstPageBytes = Environment.SystemPageSize;
        Assert.Equal(0, _world.Count);
        Assert.InRange(GetAllocatedBytes() - before, (childCount * sizeof(EntityCommand)) - firstPageBytes, long.MaxValue);
    }

    [Fact]
    public void GivenAParentThatWasDestroyed_WhenManyMoreAre_ThenTheWorldsMemoryDoesNotGrow()
    {
        DestroyAParent();
        var before = GetAllocatedBytes();

        for (var i = 0; i < 1_000; i++)
        {
            DestroyAParent();
        }

        Assert.Equal(before, GetAllocatedBytes());
    }

    [Fact]
    public void GivenARelationshipThatIsNotToAParent_WhenItsTargetIsDestroyed_ThenOnlyTheRelationshipIsRemoved()
    {
        var liked = _world.CreateEntity();
        var liking = _world.CreateEntity().Add<TestLikes>(liked);

        liked.Destroy();

        Assert.True(liking.IsAlive);
        Assert.False(liking.Has<TestLikes>());
    }

    [Fact]
    public void GivenEntitiesThatAreChildrenOfEachOther_WhenOneIsDestroyed_ThenBothAre()
    {
        var first = _world.CreateEntity();
        var second = _world.CreateEntity().Add<ChildOf>(first);
        _ = first.Add<ChildOf>(second);

        first.Destroy();

        Assert.False(first.IsAlive);
        Assert.False(second.IsAlive);
        Assert.Equal(0, _world.Count);
    }

    [Fact]
    public void GivenEntitiesWithTargets_WhenTheirTablesAreRead_ThenTheyGiveTheTargetsOfTheirRows()
    {
        var first = _world.CreateEntity();
        var second = _world.CreateEntity();
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 1 }).Add<ChildOf>(first);
        _ = _world.CreateEntity().Set(new TestSpeed { Value = 2 }).Add<ChildOf>(second);
        var targets = new List<Entity>();

        var childTables = _world.Query<TestSpeed>().With<ChildOf>();
        foreach (var table in childTables)
        {
            foreach (var target in table.GetTargets<ChildOf>())
            {
                targets.Add(target);
            }
        }

        Assert.Equal([first, second], targets);
    }

    [Fact]
    public void GivenASystemThatAddsARelationship_WhenItRuns_ThenTheRelationshipIsAddedAfterIt()
    {
        _world.Set(default(TestRecord));
        var parent = _world.CreateEntity();
        var child = _world.CreateEntity();
        var adoptingSystem = new AdoptingSystem
        {
            Parent = parent,
            Child = child
        };
        _world.AddSystem(adoptingSystem);

        _world.Progress();

        Assert.Equal(0, _world.Get<TestRecord>().CountDuringRun);
        Assert.Equal(parent, child.GetTarget<ChildOf>());
        parent.Destroy();
        Assert.False(child.IsAlive);
    }

    [Fact]
    public void WhenAnEntityIsGivenItselfAsTarget_ThenItIsAProblem()
    {
        var entity = _world.CreateEntity();

        _ = entity.Add<ChildOf>(entity);

        Assert.False(entity.Has<ChildOf>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("the entity itself", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenARelationshipIsAddedWithoutATarget_ThenItIsAProblem()
    {
        var target = _world.CreateEntity();
        _ = _world.CreateEntity().Add<TestFollows>(target);
        var entity = _world.CreateEntity();

        AddAsTag<TestFollows>(entity);

        Assert.False(entity.Has<TestFollows>());
        Assert.Contains(LogMessages.Messages, static message => message.Contains("without a value or a target", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenRelationshipsThatWereUsed_WhenEntitiesWithThemAreMadeAndDestroyed_ThenNoGarbageIsMade()
    {
        var parent = _world.CreateEntity();
        _ = _world.CreateEntity().Add<ChildOf>(parent);
        parent.Destroy();

        var before = GC.GetAllocatedBytesForCurrentThread();
        parent = _world.CreateEntity();
        var child = _world.CreateEntity().Add<ChildOf>(parent);
        _ = _world.CreateEntity().Add<ChildOf>(child);
        parent.Destroy();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static long GetAllocatedBytes()
    {
        var statistics = new MemoryAllocatorStatistics[Memory.AllocatorCount];
        var count = Memory.GetStatistics(statistics);
        return statistics.Take(count).Single(static allocator => allocator.Name == new StringInline("Relationships"u8)).AllocatedBytes;
    }

    private void DestroyAParent()
    {
        var parent = _world.CreateEntity();
        _ = _world.CreateEntity().Add<ChildOf>(parent);
        parent.Destroy();
    }

    private static void AddAsTag<T>(Entity entity)
        where T : unmanaged
    {
        _ = entity.Add<T>();
    }
}
