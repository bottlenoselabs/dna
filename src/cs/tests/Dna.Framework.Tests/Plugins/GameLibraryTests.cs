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
        SystemLibrary.Use(load.GameSystems);

        Assert.False(result.IsError);
        Assert.False(SystemLibrary.IsRegistering);
        Assert.False(SystemLibrary.IsListing);
        Assert.True(Find<YearlySystem>(load.GameSystems) >= 0);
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
        var load = CreateLoad();
        load.GameLayouts[FindLayout(load.GameLayouts, "TestPosition")].Hash++;

        AssertIsRefused(ref load, "The fields of 'TestPosition', or of something in it, changed");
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
        SystemLibrary.Use(gameLoad.GameSystems);

        Assert.True(PluginLibrary.GetResult("Game"u8, gameLoad).IsError);
        Assert.True(result.IsError);
        Assert.Equal(0, gameLoad.GameSystems.Count);
        gameLoad.GameLayouts.Destroy();
        pluginLoad.GameLayouts.Destroy();
    }

    private static void AssertIsRefused(ref PluginLoadState load, string message)
    {
        var layoutCount = load.GameLayouts.Count;
        var componentCount = EntityComponents.Count;

        var result = Attach(ref load);

        AssertIsError(result, message);
        Assert.Equal(0, load.GameSystems.Count);
        Assert.Equal(layoutCount, load.GameLayouts.Count);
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

    private static Result Attach(ref PluginLoadState load)
    {
        fixed (PluginLoadState* pointer = &load)
        {
            new PluginLoad(pointer).AttachGame<TestGameLibrary>();
        }

        return PluginLibrary.GetResult("Game"u8, load);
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

    private static PluginLoadState CreateLoad()
    {
        var load = default(PluginLoadState);
        load.GameFrameworkHash = FrameworkBuild.Hash;
        load.SharedRegistry = Memory.SharedRegistryAddress;
        load.GameSystems = ArrayBounded.Create<SystemState>(Memory.Allocator, SystemLibrary.MaximumSystemKindCount);
        load.GameLayouts = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, SystemLibrary.MaximumLayoutCount);
        Assert.False(SystemLibrary.List(load.GameLayouts).IsError);
        return load;
    }

    private static void DestroyLoad(in PluginLoadState load)
    {
        load.GameSystems.Destroy();
        load.GameLayouts.Destroy();
    }
}
