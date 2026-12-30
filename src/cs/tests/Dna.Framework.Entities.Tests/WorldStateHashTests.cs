// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class WorldStateHashTests : IDisposable
{
    private readonly World _first;
    private readonly World _second;

    public WorldStateHashTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(3).IsError);
        _first = World.Create("First"u8);
        _second = World.Create("Second"u8);
    }

    public void Dispose()
    {
        _second.Destroy();
        _first.Destroy();
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenTwoWorldsAreMadeTheSame_ThenTheirHashesAreTheSame()
    {
        _ = Fill(_first);
        _ = Fill(_second);

        AssertSame();
    }

    [Fact]
    public void GivenComponentsAddedInAnotherOrder_WhenWorldsAreHashed_ThenTheirHashesAreTheSame()
    {
        _ = _first.CreateEntity().Set(new TestSpeed { Value = 1 }).Set(new TestPosition { Y = 2 });

        _ = _second.CreateEntity().Set(new TestPosition { Y = 2 }).Set(new TestSpeed { Value = 1 });

        AssertSame();
    }

    [Fact]
    public void GivenAGapBetweenFields_WhenItsBytesDiffer_ThenTheHashIsTheSame()
    {
        _ = Fill(_first);
        ref var state = ref Fill(_second).Get<TestState>();

        unsafe
        {
            MemoryMarshal.AsBytes(new Span<TestState>(ref state))[1] = 0xFF;
        }

        AssertSame();
    }

    [Fact]
    public void WhenAMarkedFieldDiffers_ThenTheHashIsTheSame()
    {
        _ = Fill(_first);

        Fill(_second).Get<TestState>().Shown = 9;

        AssertSame();
    }

    [Fact]
    public void WhenAMarkedComponentDiffers_ThenTheHashIsTheSame()
    {
        _ = Fill(_first).Set(new TestShown { Count = 1 });

        _ = Fill(_second).Set(new TestShown { Count = 2 });

        AssertSame();
    }

    [Fact]
    public void WhenTheFirstFieldDiffers_ThenTheHashDiffers()
    {
        _ = Fill(_first);

        Fill(_second).Get<TestState>().Kind++;

        AssertDifferent();
    }

    [Fact]
    public void WhenAPrivateFieldAfterAMarkedOneDiffers_ThenTheHashDiffers()
    {
        _ = Fill(_first);

        Fill(_second).Get<TestState>().SetHidden(9);

        AssertDifferent();
    }

    [Fact]
    public void WhenAFieldPointsToAnotherEntity_ThenTheHashDiffers()
    {
        _ = Fill(_first);

        var entity = Fill(_second);
        entity.Get<TestState>().Target = entity;

        AssertDifferent();
    }

    [Fact]
    public void WhenTwoRowsAreSwapped_ThenTheHashDiffers()
    {
        _ = _first.CreateEntity().Set(new TestPosition { X = 1 });
        _ = _first.CreateEntity().Set(new TestPosition { X = 2 });

        _ = _second.CreateEntity().Set(new TestPosition { X = 2 });
        _ = _second.CreateEntity().Set(new TestPosition { X = 1 });

        AssertDifferent();
    }

    [Fact]
    public void WhenOnlyTheHighestBitsOfTwoRowsDiffer_ThenTheHashDiffers()
    {
        var position = new TestPosition { Y = int.MinValue };
        _ = _first.CreateEntity().Set(default(TestPosition));
        _ = _first.CreateEntity().Set(default(TestPosition));

        _ = _second.CreateEntity().Set(position);
        _ = _second.CreateEntity().Set(position);

        AssertDifferent();
    }

    [Fact]
    public void WhenATagIsMissing_ThenTheHashDiffers()
    {
        _ = Fill(_first).Add<TestSleeping>();

        _ = Fill(_second);

        AssertDifferent();
    }

    [Fact]
    public void WhenOnlyTheSecondRowDiffers_ThenTheHashDiffers()
    {
        _ = _first.CreateEntity().Set(default(TestState));
        _ = _first.CreateEntity().Set(new TestState { Count = 1 });

        _ = _second.CreateEntity().Set(default(TestState));
        _ = _second.CreateEntity().Set(new TestState { Count = 2 });

        AssertDifferent();
    }

    [Fact]
    public void WhenAnEntityHasAnotherTag_ThenTheHashDiffers()
    {
        _ = _first.CreateEntity().Add<TestSleeping>();

        _ = _second.CreateEntity().Add<TestMarker>();

        AssertDifferent();
    }

    [Fact]
    public void WhenAMarkedRelationshipHasAnotherTarget_ThenTheHashIsTheSame()
    {
        var first = Fill(_first);
        _ = first.Add<TestLooksAt>(first.Get<TestState>().Target);

        var second = Fill(_second);
        _ = second.Add<TestLooksAt>(second);

        AssertSame();
    }

    [Fact]
    public void WhenARelationshipHasAnotherTarget_ThenTheHashDiffers()
    {
        var first = Fill(_first);
        _ = first.Add<TestFollows>(first.Get<TestState>().Target);

        var second = Fill(_second);
        _ = second.Add<TestFollows>(second);

        AssertDifferent();
    }

    [Fact]
    public void WhenAnEntityWasMadeAgain_ThenTheHashDiffers()
    {
        _ = _first.CreateEntity();

        _second.CreateEntity().Destroy();
        _ = _second.CreateEntity();

        AssertDifferent();
    }

    [Fact]
    public void WhenASingletonDiffers_ThenTheHashDiffers()
    {
        _first.Set(new TestPosition { X = 1 });

        _second.Set(new TestPosition { X = 2 });

        AssertDifferent();
    }

    [Fact]
    public void WhenAFieldOfASystemDiffers_ThenTheHashDiffers()
    {
        _first.AddSystem(new CountingSystem(1));

        _second.AddSystem(new CountingSystem(2));

        AssertDifferent();
    }

    [Fact]
    public void WhenAWorldProgressedMore_ThenTheHashDiffers()
    {
        _first.Progress();

        _second.Progress();
        _second.Progress();

        AssertDifferent();
    }

    private static Entity Fill(World world)
    {
        var target = world.CreateEntity().Set(new TestPosition { X = 3 });
        var state = new TestState
        {
            Kind = 1,
            Count = 2,
            Target = target
        };
        world.Set(new TestSpeed { Value = 4 });
        return world.CreateEntity().Set(state);
    }

    private void AssertSame()
    {
        Assert.Equal(_first.GetStateHash(), _second.GetStateHash());
    }

    private void AssertDifferent()
    {
        Assert.NotEqual(_first.GetStateHash(), _second.GetStateHash());
    }
}
