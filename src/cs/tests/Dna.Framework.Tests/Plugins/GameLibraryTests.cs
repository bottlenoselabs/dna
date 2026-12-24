// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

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
    public void ALibraryRegistersItsSystems()
    {
        var systems = ArrayDynamic.Create<GameLibrarySystem>(Memory.Allocator);
        var load = CreateLoad(&systems);

        new PluginLoad(&load).AttachGame<TestGameLibrary>();
        GameLibrary.Use(systems);

        Assert.False(GameLibrary.IsRegistering);
        Assert.Equal(1, Find(systems, SystemDescriber<ThirdProgressSystem>.NameHash).DataBytes);
        Assert.Equal(3, Find(systems, SystemDescriber<ThirdProgressSystem>.NameHash).System.ProgressesPerRun);
        Assert.Equal(sizeof(ParallelSystemData<MovingSystem>), Find(systems, SystemDescriber<MovingSystem>.NameHash).DataBytes);
    }

    [Fact]
    public void ALibraryBuiltWithAnotherFrameworkRegistersNothing()
    {
        var systems = ArrayDynamic.Create<GameLibrarySystem>(Memory.Allocator);
        var load = CreateLoad(&systems);
        load.GameFrameworkHash++;

        new PluginLoad(&load).AttachGame<TestGameLibrary>();
        GameLibrary.Use(systems);

        Assert.Equal(0, systems.Count);
        Assert.True(PluginLibrary.GetResult("Game"u8, load).IsError);
    }

    [Fact]
    public void ALibraryCanBeAttachedAgain()
    {
        var systems = ArrayDynamic.Create<GameLibrarySystem>(Memory.Allocator);
        for (var i = 0; i <= EntityTypes.MaximumRegistrationCount; i++)
        {
            systems.Clear();
            var load = CreateLoad(&systems);
            new PluginLoad(&load).AttachGame<TestGameLibrary>();
        }

        GameLibrary.Use(systems);

        Assert.True(systems.Count > 0);
    }

    [Fact]
    public void AGamesLibraryIsntAPluginAndAPluginIsntAGamesLibrary()
    {
        var systems = ArrayDynamic.Create<GameLibrarySystem>(Memory.Allocator);
        var plugin = default(PluginState);
        var gameLoad = CreateLoad(&systems);
        var pluginLoad = CreateLoad(null);
        pluginLoad.Plugin = &plugin;

        new PluginLoad(&gameLoad).Attach<CountedPlugin>();
        new PluginLoad(&pluginLoad).AttachGame<TestGameLibrary>();
        GameLibrary.Use(systems);

        Assert.True(PluginLibrary.GetResult("Game"u8, gameLoad).IsError);
        Assert.True(PluginLibrary.GetResult("Counted"u8, pluginLoad).IsError);
        Assert.Equal(0, systems.Count);
    }

    [Fact]
    public void AWorldRunsTheLibrarysSystem()
    {
        Assert.Equal(2, CountRunsInSixProgresses(1));
    }

    [Fact]
    public void AWorldKeepsItsOwnSystemWhenTheFieldsChanged()
    {
        Assert.Equal(0, CountRunsInSixProgresses(8));
    }

    private static int CountRunsInSixProgresses(int dataBytes)
    {
        var systems = ArrayDynamic.Create<GameLibrarySystem>(Memory.Allocator);
        var system = new GameLibrarySystem
        {
            NameHash = SystemDescriber<YearlySystem>.NameHash,
            DataBytes = dataBytes
        };
        SystemFunctions<ThirdProgressSystem>.CreateState(out system.System);
        _ = systems.Add(system);
        GameLibrary.Use(systems);
        var world = World.Create("Test"u8);
        world.Set(default(TestRecord));
        world.AddSystem(default(YearlySystem));
        for (var i = 0; i < 6; i++)
        {
            world.Progress();
        }

        var runs = world.Get<TestRecord>().Runs;
        world.Destroy();
        return runs;
    }

    private static GameLibrarySystem Find(ArrayDynamic<GameLibrarySystem> systems, ulong nameHash)
    {
        foreach (ref readonly var system in systems.AsSpan())
        {
            if (system.NameHash == nameHash)
            {
                return system;
            }
        }

        return default;
    }

    private static PluginLoadState CreateLoad(ArrayDynamic<GameLibrarySystem>* systems)
    {
        var load = default(PluginLoadState);
        load.GameFrameworkHash = FrameworkBuild.Hash;
        load.SharedRegistry = Memory.SharedRegistryAddress;
        load.GameSystems = systems;
        return load;
    }
}
