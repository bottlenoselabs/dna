// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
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
    public void GivenAGameWithASystem_WhenItsLibraryIsAttached_ThenItRegistersItsTypes()
    {
        var world = World.Create("Test"u8);
        world.AddSystem(default(YearlySystem));
        world.Destroy();
        var build = TestEntityRegistry.CreateBuild();
        var load = CreateLoad(build);

        var result = Attach(ref load);

        Assert.False(result.IsError);
        Assert.True(build.State.ComponentCount > 0);
        Assert.True(build.State.FindSystem(SystemDescriber<YearlySystem>.NameHash) >= 0);
        build.Destroy();
    }

    [Fact]
    public void GivenALibraryWithARegistryOfItsOwn_WhenItIsAttached_ThenItUsesTheGames()
    {
        var game = (nint)EntityRegistry.Current;
        var build = TestEntityRegistry.CreateBuild();
        var load = CreateLoad(build);
        var library = NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
        Memory.AttachSharedRegistry((nint)library);
        EntityComponents.Forget();
        EntityRegistry.Forget();
        var own = (nint)EntityRegistry.Current;

        var result = Attach(ref load);
        NativeMemory.Free(library);

        Assert.False(result.IsError);
        Assert.NotEqual(game, own);
        Assert.Equal(game, (nint)EntityRegistry.Current);
        build.Destroy();
    }

    [Fact]
    public void GivenALibraryBuiltWithAnotherFramework_WhenItIsAttached_ThenItRegistersNothing()
    {
        var build = TestEntityRegistry.CreateBuild();
        var load = CreateLoad(build);
        load.GameFrameworkHash++;

        var result = Attach(ref load);

        AssertIsError(result, "another DNA Framework");
        Assert.Equal(0, build.State.ComponentCount);
        Assert.Equal(0, build.State.SystemCount);
        build.Destroy();
    }

    [Fact]
    public void WhenAGamesLibraryAndAPluginAreAttachedAsEachOther_ThenBothAreErrors()
    {
        var plugin = default(PluginState);
        var build = TestEntityRegistry.CreateBuild();
        var gameLoad = CreateLoad(build);
        var pluginLoad = CreateLoad(default);
        pluginLoad.Plugin = &plugin;

        new PluginLoad(&gameLoad).Attach<CountedPlugin>();
        var result = Attach(ref pluginLoad);

        Assert.True(PluginLibrary.GetResult("Game"u8, gameLoad).IsError);
        Assert.True(result.IsError);
        Assert.Equal(0, build.State.SystemCount);
        build.Destroy();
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

    private static PluginLoadState CreateLoad(TestEntityRegistry build)
    {
        PluginLibrary.CreateLoad(out var load);
        load.GameBuild = (EntityRegistryState*)build.Address;
        return load;
    }
}
