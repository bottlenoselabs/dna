// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class SystemLibraryTests : IDisposable
{
    public SystemLibraryTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        SystemLibrary.Clear();
        LogMessages.Release();
    }

    [Fact]
    public void WhenALibraryIsRegistered_ThenItRegistersItsSystems()
    {
        var load = CreateLoad();

        var result = Register(load);
        SystemLibrary.Use(load.Systems);

        Assert.False(result.IsError);
        Assert.False(SystemLibrary.IsRegistering);
        Assert.False(SystemLibrary.IsListing);
        Assert.Equal(3, load.Systems[Find<ThirdProgressSystem>(load.Systems)].ProgressesPerRun);
        Assert.True(Find<MovingSystem>(load.Systems) >= 0);
        load.Layouts.Destroy();
    }

    [Fact]
    public void GivenAChangedComponent_WhenALibraryIsRegistered_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("TestPosition");
    }

    [Fact]
    public void GivenAChangedSystem_WhenALibraryIsRegistered_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("ThirdProgressSystem");
    }

    [Fact]
    public void GivenAChangedParallelSystem_WhenALibraryIsRegistered_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("MovingSystem");
    }

    [Fact]
    public void GivenAChangedTag_WhenALibraryIsRegistered_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("TestMarker");
    }

    [Fact]
    public void GivenANewComponent_WhenALibraryIsRegistered_ThenItIsKnownFromThenOn()
    {
        var load = CreateLoad();
        var count = load.Layouts.Count;
        load.Layouts.RemoveAt(FindLayout(load.Layouts, "TestPosition"));

        var result = Register(load);
        SystemLibrary.Use(load.Systems);

        Assert.False(result.IsError);
        Assert.Equal(count, load.Layouts.Count);
        Assert.True(FindLayout(load.Layouts, "TestPosition") >= 0);
        load.Layouts.Destroy();
    }

    [Fact]
    public void GivenANewTypeBeforeAChangedOne_WhenALibraryIsRegistered_ThenNeitherIsKept()
    {
        var load = CreateLoad();
        load.Layouts.RemoveAt(0);
        load.Layouts[load.Layouts.Count - 1].Hash++;

        AssertIsRefused(load, "changed: close the game");
    }

    [Fact]
    public void GivenNoRoomForANewComponent_WhenALibraryIsRegistered_ThenItIsRefused()
    {
        var load = CreateLoad();
        load.Layouts.RemoveAt(FindLayout(load.Layouts, "TestPosition"));
        while (load.Layouts.Count < SystemLibrary.MaximumLayoutCount)
        {
            Assert.True(load.Layouts.Add(default));
        }

        AssertIsRefused(load, "no room left");
    }

    [Fact]
    public void GivenARepeatedNewComponent_WhenALibraryIsRegistered_ThenItNeedsRoomForOne()
    {
        var load = CreateLoad();
        load.Layouts.RemoveAt(FindLayout(load.Layouts, "TestPosition"));
        while (load.Layouts.Count < SystemLibrary.MaximumLayoutCount - 1)
        {
            Assert.True(load.Layouts.Add(default));
        }

        var result = Register<RepeatingGameLibrary<TestGameLibrary>>(load);

        Assert.False(result.IsError);
        Assert.Equal(SystemLibrary.MaximumLayoutCount, load.Layouts.Count);
        DestroyLoad(load);
    }

    [Fact]
    public void GivenALibraryThatRepeatsItsSystems_WhenItIsRegistered_ThenEachIsRegisteredOnce()
    {
        var load = CreateLoad();
        var repeatedLoad = CreateLoad();
        Assert.False(Register(load).IsError);

        var result = Register<RepeatingGameLibrary<TestGameLibrary>>(repeatedLoad);

        Assert.False(result.IsError);
        Assert.Equal(load.Systems.Count, repeatedLoad.Systems.Count);
        DestroyLoad(load);
        DestroyLoad(repeatedLoad);
    }

    [Fact]
    public void GivenALibraryWithAsManySystemsAsFit_WhenItIsRegistered_ThenAllAreRegistered()
    {
        var load = CreateLoad();
        SetNumberedLibrary(SystemLibrary.MaximumSystemKindCount, 1);

        var result = Register<NumberedGameLibrary<NumberedSystem>>(load);

        Assert.False(result.IsError);
        Assert.Equal(SystemLibrary.MaximumSystemKindCount, load.Systems.Count);
        DestroyLoad(load);
    }

    [Fact]
    public void GivenALibraryThatListsAsManySystemsAsFitTwice_WhenItIsRegistered_ThenAllAreRegistered()
    {
        var load = CreateLoad();
        load.Layouts.Clear();
        SetNumberedLibrary(SystemLibrary.MaximumSystemKindCount, 2);

        var result = Register<NumberedGameLibrary<NumberedSystem>>(load);

        Assert.False(result.IsError);
        Assert.Equal(SystemLibrary.MaximumSystemKindCount, load.Systems.Count);
        DestroyLoad(load);
    }

    [Fact]
    public void GivenALibraryWithOneSystemTooMany_WhenItIsRegistered_ThenItIsRefused()
    {
        var load = CreateLoad();
        SetNumberedLibrary(SystemLibrary.MaximumSystemKindCount + 1, 1);

        AssertIsRefused<NumberedGameLibrary<NumberedSystem>>(load, "256 kinds of systems, and it has more");
    }

    [Fact]
    public void GivenALibraryWithMoreLayoutsThanFit_WhenItIsRegistered_ThenItIsRefused()
    {
        var load = CreateLoad();
        load.Systems.Destroy();
        load.Systems = ArrayBounded.Create<SystemState>(Memory.Allocator, SystemLibrary.MaximumLayoutCount + 1);
        SetNumberedLibrary(SystemLibrary.MaximumLayoutCount + 1, 1);

        AssertIsRefused<NumberedGameLibrary<NumberedSystem>>(load, "256 kinds of systems, and it has more");
    }

    [Fact]
    public void GivenARefusedLibrary_WhenTheNextBuildFits_ThenItRegistersItsSystems()
    {
        var load = CreateLoad();
        SetNumberedLibrary(SystemLibrary.MaximumSystemKindCount + 1, 1);
        Assert.True(Register<NumberedGameLibrary<NumberedSystem>>(load).IsError);

        var result = Register(load);

        Assert.False(result.IsError);
        Assert.True(Find<MovingSystem>(load.Systems) >= 0);
        DestroyLoad(load);
    }

    [Fact]
    public void GivenAGameWithMoreLayoutsThanFit_WhenItIsListed_ThenItIsAnError()
    {
        var layouts = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, 1);

        var result = SystemLibrary.List(layouts);

        AssertIsError(result, "and it has more");
        Assert.False(SystemLibrary.IsListing);
        layouts.Destroy();
    }

    [Fact]
    public void GivenAGameThatDidNotFit_WhenItIsListedWithRoom_ThenItIsNotAnError()
    {
        var small = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, 1);
        var layouts = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, SystemLibrary.MaximumLayoutCount);
        Assert.True(SystemLibrary.List(small).IsError);

        var result = SystemLibrary.List(layouts);

        Assert.False(result.IsError);
        Assert.True(layouts.Count > 1);
        small.Destroy();
        layouts.Destroy();
    }

    [Fact]
    public void WhenALibraryIsRegisteredManyTimes_ThenItStillRegistersItsSystems()
    {
        var load = CreateLoad();
        for (var i = 0; i <= EntityTypes.MaximumRegistrationCount; i++)
        {
            load.Systems.Clear();
            Assert.False(Register(load).IsError);
        }

        SystemLibrary.Use(load.Systems);

        Assert.True(load.Systems.Count > 0);
        load.Layouts.Destroy();
    }

    [Fact]
    public void GivenALibrarysSystem_WhenAWorldIsMadeAndRuns_ThenItRunsThatSystem()
    {
        SystemLibrary.Use(CreateReplacement<ThirdProgressSystem>());
        var world = CreateWorld();

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    [Fact]
    public void GivenTwoWorlds_WhenALibraryIsUsedBetweenTwoSteps_ThenBothSwapTheirSystems()
    {
        var first = CreateWorld();
        var second = CreateWorld();
        Assert.Equal(0, CountRuns(first, 6));

        SystemLibrary.Use(CreateReplacement<ThirdProgressSystem>());

        Assert.Equal(2, CountRuns(first, 6));
        Assert.Equal(2, CountRuns(second, 6));
        first.Destroy();
        second.Destroy();
    }

    [Fact]
    public void GivenAWorldsSystem_WhenANewBuildDoesNotHaveIt_ThenItKeepsItsCode()
    {
        SystemLibrary.Use(CreateReplacement<ThirdProgressSystem>());
        var world = CreateWorld();

        SystemLibrary.Use(ArrayBounded.Create<SystemState>(Memory.Allocator, SystemLibrary.MaximumSystemKindCount));

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    [Fact]
    public void GivenAWorldsSystem_WhenANewBuildsCouldNeverRun_ThenItIsNotSwapped()
    {
        SystemLibrary.Use(CreateReplacement<ThirdProgressSystem>());
        var world = CreateWorld();

        SystemLibrary.Use(CreateReplacement<UnrunnableSystem>());

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    private static void AssertChangedLayoutIsRefused(string name)
    {
        var load = CreateLoad();
        load.Layouts[FindLayout(load.Layouts, name)].Hash++;

        AssertIsRefused(load, "The fields of '" + name + "', or of something in it, changed");
    }

    private static void AssertIsRefused(in SystemLibraryLoad load, string message)
    {
        AssertIsRefused<TestGameLibrary>(load, message);
    }

    private static void AssertIsRefused<TLibrary>(in SystemLibraryLoad load, string message)
        where TLibrary : IGameLibrary
    {
        var layoutCount = load.Layouts.Count;
        var componentCount = EntityComponents.Count;

        var result = Register<TLibrary>(load);

        AssertIsError(result, message);
        Assert.Equal(0, load.Systems.Count);
        Assert.Equal(layoutCount, load.Layouts.Count);
        Assert.Equal(componentCount, EntityComponents.Count);
        DestroyLoad(load);
    }

    private static void AssertIsError(Result result, string message)
    {
        Assert.True(result.IsError);
        Span<byte> text = stackalloc byte[256];
        var length = result.Error.Write(text, default, out _);
        Assert.Contains(message, Encoding.UTF8.GetString(text[..length]), StringComparison.Ordinal);
    }

    private static Result Register(in SystemLibraryLoad load)
    {
        return Register<TestGameLibrary>(load);
    }

    private static Result Register<TLibrary>(in SystemLibraryLoad load)
        where TLibrary : IGameLibrary
    {
        return SystemLibrary.Register<TLibrary>(load.Systems, load.Layouts);
    }

    private static World CreateWorld()
    {
        var world = World.Create("Test"u8);
        world.Set(default(TestRecord));
        world.AddSystem(default(YearlySystem));
        return world;
    }

    private static int CountRuns(World world, int progressCount)
    {
        for (var i = 0; i < progressCount; i++)
        {
            world.Progress();
        }

        return world.Get<TestRecord>().Runs;
    }

    private static ArrayBounded<SystemState> CreateReplacement<T>()
        where T : unmanaged, ISystem
    {
        SystemFunctions<T>.CreateState(out var system);
        system.NameHash = SystemDescriber<YearlySystem>.NameHash;
        var systems = ArrayBounded.Create<SystemState>(Memory.Allocator, SystemLibrary.MaximumSystemKindCount);
        _ = systems.Add(system);
        return systems;
    }

    private static int Find<T>(ArrayBounded<SystemState> systems)
        where T : unmanaged
    {
        for (var i = 0; i < systems.Count; i++)
        {
            if (systems[i].NameHash == SystemDescriber<T>.NameHash)
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindLayout(ArrayBounded<EntityTypeLayout> layouts, string name)
    {
        for (var i = 0; i < layouts.Count; i++)
        {
            if (Encoding.UTF8.GetString(layouts[i].Describer.GetName().AsUtf8()) == name)
            {
                return i;
            }
        }

        return -1;
    }

    private static SystemLibraryLoad CreateLoad()
    {
        var load = default(SystemLibraryLoad);
        load.Systems = ArrayBounded.Create<SystemState>(Memory.Allocator, SystemLibrary.MaximumSystemKindCount);
        load.Layouts = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, SystemLibrary.MaximumLayoutCount);
        Assert.False(SystemLibrary.List(load.Layouts).IsError);
        return load;
    }

    private static void SetNumberedLibrary(int systemCount, int keysPerSystem)
    {
        NumberedGameLibrary<NumberedSystem>.SystemCount = systemCount;
        NumberedGameLibrary<NumberedSystem>.KeysPerSystem = keysPerSystem;
    }

    private static void DestroyLoad(in SystemLibraryLoad load)
    {
        load.Systems.Destroy();
        load.Layouts.Destroy();
    }
}
