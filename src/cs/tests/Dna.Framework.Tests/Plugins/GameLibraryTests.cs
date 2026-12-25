// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
public sealed unsafe class GameLibraryTests : IDisposable
{
    private readonly TestMemory _memory = new();

    public void Dispose()
    {
        GameLibrary.Unload();
        _memory.Dispose();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void WhenALibraryIsAttached_ThenItRegistersItsSystems()
    {
        var load = CreateLoad();

        var result = Attach(ref load);
        GameLibrary.Use(load.GameSystems);

        Assert.False(result.IsError);
        Assert.False(GameLibrary.IsRegistering);
        Assert.False(GameLibrary.IsListing);
        Assert.Equal(3, load.GameSystems[Find<ThirdProgressSystem>(load.GameSystems)].ProgressesPerRun);
        Assert.True(Find<MovingSystem>(load.GameSystems) >= 0);
        load.GameLayouts.Destroy();
    }

    [Fact]
    public void GivenALibraryBuiltWithAnotherFramework_WhenItIsAttached_ThenItRegistersNothing()
    {
        var load = CreateLoad();
        load.GameFrameworkHash++;

        AssertIsRefused(ref load, "another DNA Framework");
    }

    [Fact]
    public void GivenAChangedComponent_WhenALibraryIsAttached_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("TestPosition");
    }

    [Fact]
    public void GivenAChangedSystem_WhenALibraryIsAttached_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("ThirdProgressSystem");
    }

    [Fact]
    public void GivenAChangedParallelSystem_WhenALibraryIsAttached_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("MovingSystem");
    }

    [Fact]
    public void GivenAChangedTag_WhenALibraryIsAttached_ThenItIsRefused()
    {
        AssertChangedLayoutIsRefused("TestMarker");
    }

    [Fact]
    public void GivenANewComponent_WhenALibraryIsAttached_ThenItIsKnownFromThenOn()
    {
        var load = CreateLoad();
        var count = load.GameLayouts.Count;
        load.GameLayouts.RemoveAt(FindLayout(load.GameLayouts, "TestPosition"));

        var result = Attach(ref load);
        GameLibrary.Use(load.GameSystems);

        Assert.False(result.IsError);
        Assert.Equal(count, load.GameLayouts.Count);
        Assert.True(FindLayout(load.GameLayouts, "TestPosition") >= 0);
        load.GameLayouts.Destroy();
    }

    [Fact]
    public void WhenALibraryIsAttachedManyTimes_ThenItStillRegistersItsSystems()
    {
        var load = CreateLoad();
        for (var i = 0; i <= EntityTypes.MaximumRegistrationCount; i++)
        {
            load.LibraryFrameworkHash = 0;
            load.GameSystems.Clear();
            Assert.False(Attach(ref load).IsError);
        }

        GameLibrary.Use(load.GameSystems);

        Assert.True(load.GameSystems.Count > 0);
        load.GameLayouts.Destroy();
    }

    [Fact]
    public void WhenAGamesLibraryAndAPluginAreAttachedAsEachOther_ThenBothAreErrors()
    {
        var plugin = default(PluginState);
        var gameLoad = CreateLoad();
        var pluginLoad = CreateLoad();
        pluginLoad.GameSystems.Destroy();
        pluginLoad.GameSystems = default;
        pluginLoad.Plugin = &plugin;

        new PluginLoad(&gameLoad).Attach<CountedPlugin>();
        var result = Attach(ref pluginLoad);
        GameLibrary.Use(gameLoad.GameSystems);

        Assert.True(PluginLibrary.GetResult("Game"u8, gameLoad).IsError);
        Assert.True(result.IsError);
        Assert.Equal(0, gameLoad.GameSystems.Count);
        gameLoad.GameLayouts.Destroy();
        pluginLoad.GameLayouts.Destroy();
    }

    [Fact]
    public void GivenALibrarysSystem_WhenAWorldIsMadeAndRuns_ThenItRunsThatSystem()
    {
        GameLibrary.Use(CreateReplacement<ThirdProgressSystem>());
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

        GameLibrary.Use(CreateReplacement<ThirdProgressSystem>());

        Assert.Equal(2, CountRuns(first, 6));
        Assert.Equal(2, CountRuns(second, 6));
        first.Destroy();
        second.Destroy();
    }

    [Fact]
    public void GivenAWorldsSystem_WhenANewBuildDoesNotHaveIt_ThenItKeepsItsCode()
    {
        GameLibrary.Use(CreateReplacement<ThirdProgressSystem>());
        var world = CreateWorld();

        GameLibrary.Use(ArrayDynamic.Create<SystemState>(Memory.Allocator));

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    [Fact]
    public void GivenAWorldsSystem_WhenANewBuildsCouldNeverRun_ThenItIsNotSwapped()
    {
        GameLibrary.Use(CreateReplacement<ThirdProgressSystem>());
        var world = CreateWorld();

        GameLibrary.Use(CreateReplacement<UnrunnableSystem>());

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    private static void AssertChangedLayoutIsRefused(string name)
    {
        var load = CreateLoad();
        load.GameLayouts[FindLayout(load.GameLayouts, name)].Hash++;

        AssertIsRefused(ref load, "The fields of '" + name + "', or of something in it, changed");
    }

    private static void AssertIsRefused(ref PluginLoadState load, string message)
    {
        var layoutCount = load.GameLayouts.Count;

        var result = Attach(ref load);

        Assert.True(result.IsError);
        Span<byte> text = stackalloc byte[256];
        var length = result.Error.Write(text, default, out _);
        Assert.Contains(message, Encoding.UTF8.GetString(text[..length]), StringComparison.Ordinal);
        Assert.Equal(0, load.GameSystems.Count);
        Assert.Equal(layoutCount, load.GameLayouts.Count);
        load.GameSystems.Destroy();
        load.GameLayouts.Destroy();
    }

    private static Result Attach(ref PluginLoadState load)
    {
        fixed (PluginLoadState* pointer = &load)
        {
            new PluginLoad(pointer).AttachGame<TestGameLibrary>();
        }

        return PluginLibrary.GetResult("Game"u8, load);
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

    private static ArrayDynamic<SystemState> CreateReplacement<T>()
        where T : unmanaged, ISystem
    {
        SystemFunctions<T>.CreateState(out var system);
        system.NameHash = SystemDescriber<YearlySystem>.NameHash;
        var systems = ArrayDynamic.Create<SystemState>(Memory.Allocator);
        _ = systems.Add(system);
        return systems;
    }

    private static int Find<T>(ArrayDynamic<SystemState> systems)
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

    private static int FindLayout(ArrayDynamic<EntityTypeLayout> layouts, string name)
    {
        for (var i = 0; i < layouts.Count; i++)
        {
            if (Encoding.UTF8.GetString(layouts[i].Describer.GetName()) == name)
            {
                return i;
            }
        }

        return -1;
    }

    private static PluginLoadState CreateLoad()
    {
        var load = default(PluginLoadState);
        load.GameFrameworkHash = FrameworkBuild.Hash;
        load.SharedRegistry = Memory.SharedRegistryAddress;
        load.GameSystems = ArrayDynamic.Create<SystemState>(Memory.Allocator);
        load.GameLayouts = ArrayDynamic.Create<EntityTypeLayout>(Memory.Allocator);
        GameLibrary.ListGame(load.GameLayouts);
        return load;
    }
}
