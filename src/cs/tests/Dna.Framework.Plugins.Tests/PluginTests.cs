// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
public sealed unsafe class PluginTests
{
    public PluginTests()
    {
        CountedPlugin.Reset();
    }

    [Fact]
    public void WhenAPluginIsLoaded_ThenItIsInitialized()
    {
        var loaded = Plugin.Load<CountedPlugin>();
        var plugin = loaded.Value;
        var isAlive = plugin.IsAlive;
        plugin.Destroy();

        Assert.False(loaded.IsError);
        Assert.True(isAlive);
        Assert.Equal(1, CountedPlugin.InitializeCount);
    }

    [Fact]
    public void GivenAPlugin_WhenAGameGivesItEventsItsClockAndItsWindows_ThenItGetsThem()
    {
        var plugin = Plugin.Load<CountedPlugin>().Value;
        var clock = new StepClock(60);
        var f1 = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };
        var escape = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.Escape
        };

        var isF1Handled = plugin.HandleEvent(f1);
        var isEscapeHandled = plugin.HandleEvent(escape);
        plugin.Show(ref clock);
        var hasWindow = plugin.BeginWindow("Cheats"u8);
        var hasWindowWithAnotherTitle = plugin.BeginWindow("Map"u8);
        plugin.EndWindow();
        plugin.Destroy();

        Assert.True(isF1Handled);
        Assert.False(isEscapeHandled);
        Assert.Equal(2, CountedPlugin.EventCount);
        Assert.True(hasWindow);
        Assert.False(hasWindowWithAnotherTitle);
        Assert.True(clock.IsPaused);
        Assert.Equal(1, CountedPlugin.EndWindowCount);
    }

    [Fact]
    public void GivenAPlugin_WhenAGameAsksForItsCommandsAndReplies_ThenItGetsThem()
    {
        var plugin = Plugin.Load<CountedPlugin>().Value;

        var isSpawnTyped = plugin.Command("spawn"u8, "7"u8, out var arguments);
        var isCountRead = arguments.TryGetInteger(0, out var count);
        var isHealTyped = plugin.Command("heal"u8);
        plugin.CommandReply("Done"u8);
        plugin.CommandReply("Spawned {0}"u8, count);
        plugin.CommandError("Full"u8);
        plugin.CommandError("Only {0}"u8, 64);
        plugin.Destroy();

        Assert.True(isSpawnTyped);
        Assert.True(isCountRead);
        Assert.False(isHealTyped);
        Assert.Equal("Done.Spawned 7.Full!Only 64!", CountedPlugin.Replies);
    }

    [Fact]
    public void GivenAPlugin_WhenItIsDestroyedTwice_ThenItShutsDownOnceAndItsMemoryIsFreed()
    {
        UseTheMemoryOnThisThread();
        var allocatedBefore = Memory.Allocator.AllocatedBytes;
        var plugin = Plugin.Load<CountedPlugin>().Value;

        plugin.Destroy();
        plugin.Destroy();

        Assert.False(plugin.IsAlive);
        Assert.Equal(1, CountedPlugin.ShutdownCount);
        Assert.Equal(allocatedBefore, Memory.Allocator.AllocatedBytes);
    }

    [Fact]
    public void WhenAPluginIsUpdated_ThenItCanChangeTheClock()
    {
        var plugin = Plugin.Load<CountedPlugin>().Value;
        var clock = new StepClock(60);

        plugin.Update(ref clock);

        Assert.True(clock.TryStep());
        plugin.Destroy();
    }

    [Fact]
    public void WhenADefaultPluginIsUsed_ThenItDoesNothing()
    {
        var plugin = default(Plugin);
        var clock = new StepClock(60);

        var isHandled = plugin.HandleEvent(default);
        plugin.Update(ref clock);
        plugin.Show(ref clock);
        var hasWindow = plugin.BeginWindow("Cheats"u8);
        plugin.EndWindow();
        var isCommandTyped = plugin.Command("spawn"u8, "count"u8, out var arguments);
        var argumentCount = arguments.Count;
        plugin.CommandReply("Spawned {0}"u8, 5);
        plugin.CommandError("Full"u8);
        plugin.Destroy();

        Assert.False(isCommandTyped);
        Assert.Equal(0, argumentCount);
        Assert.False(plugin.IsAlive);
        Assert.False(isHandled);
        Assert.False(hasWindow);
        Assert.False(clock.IsPaused);
    }

    [Fact]
    public void GivenAPluginThatCannotStart_WhenItIsLoaded_ThenItGivesItsErrorAndKeepsNoMemory()
    {
        UseTheMemoryOnThisThread();
        var allocatedBefore = Memory.Allocator.AllocatedBytes;

        var loaded = Plugin.Load<FailingPlugin>();

        Assert.Equal(ErrorCode.NotSupported, loaded.Error.Code);
        Assert.Equal(allocatedBefore, Memory.Allocator.AllocatedBytes);
    }

    [Fact]
    public void WhenALibraryIsAttachedTwice_ThenItsPluginStartsOnceInTheGamesState()
    {
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);

        new PluginLoad(&load).Attach<CountedPlugin>();
        new PluginLoad(&load).Attach<CountedPlugin>();
        var isF1Handled = plugin.HandleEvent(new InputEvent { Key = Key.F1 }, false);
        plugin.Shutdown();

        Assert.False(PluginLibrary.GetResult(CountedPlugin.LibraryName, load).IsError);
        Assert.True(isF1Handled);
        Assert.Equal(1, CountedPlugin.InitializeCount);
        Assert.Equal(1, CountedPlugin.ShutdownCount);
    }

    [Fact]
    public void GivenALibraryWithItsOwnNumbers_WhenItIsAttached_ThenItsComponentsGetTheGamesNumbers()
    {
        var marker = EntityComponents.GetIndex<TestMarker>();
        var sleeping = EntityComponents.GetIndex<TestSleeping>();
        var countBefore = EntityComponents.Count;
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        var library = NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
        Memory.AttachSharedRegistry((nint)library);
        EntityComponents.Forget();
        var sleepingInLibrary = EntityComponentIndex<TestSleeping>.Register(1);

        new PluginLoad(&load).Attach<CountedPlugin>();
        NativeMemory.Free(library);
        plugin.Shutdown();
        var world = World.Create("Test"u8);
        world.CreateEntity().Add<TestSleeping>();
        var name = Utf8Strings.ToString(world.GetComponentName(sleeping));
        world.Destroy();

        Assert.NotEqual(sleeping, sleepingInLibrary);
        Assert.Equal(sleeping, EntityComponents.GetIndex<TestSleeping>());
        Assert.Equal(marker, EntityComponents.GetIndex<TestMarker>());
        Assert.Equal(countBefore, EntityComponents.Count);
        Assert.Equal("TestSleeping", name);
    }

    [Fact]
    public void GivenAPluginsLibrary_WhenItIsAttached_ThenItKeepsARegistryOfItsOwnWithTheGamesNumbers()
    {
        const int unused = World.MaximumComponentCount - 1;
        var sleeping = EntityComponents.GetIndex<TestSleeping>();
        var game = (nint)EntityRegistry.Current;
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        var library = NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
        Memory.AttachSharedRegistry((nint)library);
        EntityComponents.Forget();
        EntityRegistry.Forget();
        EntityRegistry.Current->Components[unused].NameHash = 1;

        new PluginLoad(&load).Attach<CountedPlugin>();
        var own = EntityRegistry.Current;
        var name = Utf8Strings.ToString(own->Components[sleeping].Functions.GetName());
        var unusedNameHash = own->Components[unused].NameHash;
        EntityRegistry.Forget();
        var found = (nint)EntityRegistry.Current;
        NativeMemory.Free(library);
        plugin.Shutdown();

        Assert.NotEqual(game, (nint)own);
        Assert.Equal(game, found);
        Assert.Equal("TestSleeping", name);
        Assert.Equal(0UL, unusedNameHash);
    }

    [Fact]
    public void GivenAGameWithALogFile_WhenALibraryIsAttached_ThenItHasTheGamesLogFile()
    {
        const nint gamesFile = 1_000_000;
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        Log.StartFile(gamesFile);
        Process.LogFile = 0;
        var library = NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
        Memory.AttachSharedRegistry((nint)library);

        new PluginLoad(&load).Attach<CountedPlugin>();
        var librarysFile = Process.LogFile;
        Log.StartFile(0);
        NativeMemory.Free(library);
        plugin.Shutdown();

        Assert.Equal(gamesFile, librarysFile);
    }

    [Fact]
    public void GivenAGameWithAFunctionForAfterACrash_WhenALibraryIsAttached_ThenItHasTheSameOne()
    {
        var plugin = default(PluginState);
        delegate*<void> gamesFunction = &DoNothing;
        Process.AfterCrash = gamesFunction;
        var load = CreateLoad(&plugin);
        Process.AfterCrash = null;
        var library = NativeMemory.AllocZeroed((nuint)sizeof(MemorySharedRegistry));
        Memory.AttachSharedRegistry((nint)library);

        new PluginLoad(&load).Attach<CountedPlugin>();
        var isShared = (nint)Process.AfterCrash == (nint)gamesFunction;
        Process.AfterCrash = null;
        NativeMemory.Free(library);
        plugin.Shutdown();

        Assert.True(isShared);
    }

    [Fact]
    public void GivenALibraryBuiltWithAnotherFramework_WhenItIsAttached_ThenItDoesNotStart()
    {
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        load.GameFrameworkHash++;
        load.SharedRegistry = 1;
        load.Plugin = (PluginState*)1;

        new PluginLoad(&load).Attach<CountedPlugin>();
        default(PluginLoad).Attach<CountedPlugin>();

        Assert.Equal(ErrorCode.WrongVersion, PluginLibrary.GetResult(CountedPlugin.LibraryName, load).Error.Code);
        Assert.Equal(0, CountedPlugin.InitializeCount);
        Assert.True(plugin.BeginWindow == null);
    }

    [Fact]
    public void GivenALibraryThatDidNotAttach_WhenItsResultIsRead_ThenItIsAnError()
    {
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);

        Assert.Equal(ErrorCode.NotSupported, PluginLibrary.GetResult(CountedPlugin.LibraryName, load).Error.Code);
    }

    [Fact]
    public void GivenAFileThatIsNotALibrary_WhenItIsLoaded_ThenTheErrorIsNotThatItIsMissing()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Plugins");
        string[] extensions = [".dll", ".dylib", ".so"];
        Directory.CreateDirectory(folder);
        foreach (var extension in extensions)
        {
            System.IO.File.WriteAllText(Path.Combine(folder, "PluginTests.Text" + extension), "text");
        }

        var plugin = default(PluginState);
        var loaded = PluginLibrary.Load("PluginTests.Text"u8, ref plugin);

        foreach (var extension in extensions)
        {
            System.IO.File.Delete(Path.Combine(folder, "PluginTests.Text" + extension));
        }

        Assert.Equal(ErrorCode.NativeLibraryMissing, loaded.Error.Code);
    }

    [Fact]
    public void WhenALibraryThatIsMissingUnnamedOrNamedTooLongIsLoaded_ThenItIsAnError()
    {
        var plugin = default(PluginState);

        var missing = PluginLibrary.Load("PluginTests.Missing"u8, ref plugin);
        var unnamed = PluginLibrary.Load(default, ref plugin);
        var longest = PluginLibrary.Load("PluginTests.MissingWith31Letters"u8[..31], ref plugin);
        var tooLong = PluginLibrary.Load("PluginTests.MissingWith32Letters"u8, ref plugin);

        Assert.Equal(ErrorCode.FileMissing, missing.Error.Code);
        Assert.Contains("Plugins/PluginTests.Missing", Utf8Strings.ToString(missing.Error), StringComparison.Ordinal);
        Assert.Equal(ErrorCode.OutOfRange, unnamed.Error.Code);
        Assert.Equal(ErrorCode.FileMissing, longest.Error.Code);
        Assert.Equal(ErrorCode.OutOfRange, tooLong.Error.Code);
    }

    [Fact]
    public void GivenABuildThatRuns_WhenANewOneIsAttached_ThenTheOldOneShutsDownBeforeItStarts()
    {
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        var secondLoad = CreateLoad(&plugin);

        new PluginLoad(&load).Attach<CountedPlugin>();

        new PluginLoad(&secondLoad).Attach<CountedPlugin>();

        Assert.Equal("Start.Stop.Start.", CountedPlugin.StartsAndStops);
        Assert.True(plugin.IsRunning);
    }

    [Fact]
    public void GivenABuildWithAState_WhenANewOneTakesItsPlace_ThenItTakesTheStateAndDoesNotStartAgain()
    {
        var value = SwapAndDestroy<SecondBuildState>();

        Assert.Equal(7, value);
        Assert.Equal("Start.", KeepingPlugin<FirstBuildState>.StartsAndStops);
        Assert.Equal("Stop.", KeepingPlugin<SecondBuildState>.StartsAndStops);
    }

    [Fact]
    public void GivenABuildWithAState_WhenItIsLoadedAgain_ThenItKeepsItsState()
    {
        var value = SwapAndDestroy<FirstBuildState>();

        Assert.Equal(7, value);
        Assert.Equal("Start.Stop.", KeepingPlugin<FirstBuildState>.StartsAndStops);
    }

    [Fact]
    public void GivenABuildWithAState_WhenANewOnesStateHasAnotherLayout_ThenItStartsAgain()
    {
        var value = SwapAndDestroy<ChangedBuildState>();

        Assert.Equal(0, value);
        Assert.Equal("Start.Stop.", KeepingPlugin<FirstBuildState>.StartsAndStops);
        Assert.Equal("Start.Stop.", KeepingPlugin<ChangedBuildState>.StartsAndStops);
    }

    [Fact]
    public void GivenABuildThatRuns_WhenANewOneCannotStart_ThenThePluginIsStoppedUntilAnotherStarts()
    {
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        var secondLoad = CreateLoad(&plugin);
        var thirdLoad = CreateLoad(&plugin);

        new PluginLoad(&load).Attach<CountedPlugin>();

        new PluginLoad(&secondLoad).Attach<FailingPlugin>();
        var isRunningAfterFailure = plugin.IsRunning;
        new PluginLoad(&thirdLoad).Attach<CountedPlugin>();

        Assert.False(isRunningAfterFailure);
        Assert.True(plugin.IsRunning);
        Assert.Equal(1, CountedPlugin.ShutdownCount);
    }

    [Fact]
    public void GivenAStoppedPlugin_WhenItIsUsed_ThenItIsAliveAndDoesNothing()
    {
        var state = default(PluginState);
        var load = CreateLoad(&state);
        new PluginLoad(&load).Attach<CountedPlugin>();
        state.IsRunning = false;
        var plugin = new Plugin(&state);
        var clock = new StepClock(60);

        var isHandled = plugin.HandleEvent(new InputEvent { Key = Key.F1 });
        plugin.Update(ref clock);
        plugin.Show(ref clock);
        var hasWindow = plugin.BeginWindow("Cheats"u8);
        plugin.EndWindow();
        var isCommandTyped = plugin.Command("spawn"u8);
        plugin.CommandReply("Done"u8);
        plugin.CommandError("Full"u8);
        var isAlive = plugin.IsAlive;
        plugin.Destroy();

        Assert.True(isAlive);
        Assert.False(isHandled);
        Assert.False(hasWindow);
        Assert.False(isCommandTyped);
        Assert.False(clock.IsPaused);
        Assert.Equal(0, CountedPlugin.EndWindowCount);
        Assert.Equal(string.Empty, CountedPlugin.Replies);
        Assert.Equal("Start.", CountedPlugin.StartsAndStops);
    }

    [Fact]
    public void WhenAPluginWhoseNameIsTooLongIsLoaded_ThenItIsAnError()
    {
        var plugin = default(PluginState);
        var name = Encoding.UTF8.GetBytes(new string('a', StringInline.MaximumLength + 1));

        Assert.Equal(ErrorCode.OutOfRange, PluginLibrary.Load(name, ref plugin).Error.Code);
    }

    [Fact]
    public void GivenABuildThatRuns_WhenANewOneIsFromAnotherFramework_ThenTheOldOneKeepsRunning()
    {
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        var secondLoad = CreateLoad(&plugin);
        secondLoad.GameFrameworkHash++;

        new PluginLoad(&load).Attach<CountedPlugin>();

        new PluginLoad(&secondLoad).Attach<CountedPlugin>();

        Assert.Equal(ErrorCode.WrongVersion, PluginLibrary.GetResult(CountedPlugin.LibraryName, secondLoad).Error.Code);
        Assert.True(plugin.IsRunning);
        Assert.Equal(0, CountedPlugin.ShutdownCount);
    }

    [Fact]
    public void GivenABuildThatRuns_WhenANewOneCannotBeLoaded_ThenTheOldOneKeepsRunningAndItIsTriedOnce()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Plugins");
        var file = Path.Combine(folder, "PluginTests.Swapped.txt");
        _ = System.IO.Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(file, "2\n");
        var plugin = default(PluginState);
        var load = CreateLoad(&plugin);
        new PluginLoad(&load).Attach<CountedPlugin>();
        plugin.Name = "PluginTests.Swapped"u8;
        plugin.Build = "1"u8;

        PluginLibrary.SwapWhenBuilt(ref plugin);
        var build = plugin.Build;
        var framesUntilBuildRead = plugin.FramesUntilBuildRead;
        PluginLibrary.SwapWhenBuilt(ref plugin);
        System.IO.File.Delete(file);

        Assert.Equal("2", Encoding.UTF8.GetString(build.AsUtf8()));
        Assert.True(framesUntilBuildRead > 1);
        Assert.Equal(framesUntilBuildRead - 1, plugin.FramesUntilBuildRead);
        Assert.True(plugin.IsRunning);
        Assert.Equal(0, CountedPlugin.ShutdownCount);
    }

    [Fact]
    public void GivenAPluginWithoutABuild_WhenItIsAskedToSwap_ThenItIsNotSwapped()
    {
        var plugin = default(PluginState);

        PluginLibrary.SwapWhenBuilt(ref plugin);

        Assert.Equal(0, plugin.FramesUntilBuildRead);
    }

    [Theory]
    [InlineData("1a2b\n", "1a2b")]
    [InlineData("1a2b\r\n", "1a2b")]
    [InlineData("1a2b", "")]
    [InlineData("\n", "")]
    [InlineData("", "")]
    [InlineData("12345678901234567890123456789012\n", "")]
    public void WhenABuildIsRead_ThenItIsOnlyReadOnceItsLineIsWhole(string text, string expected)
    {
        var isWhole = PluginLibrary.TryParseBuild(Encoding.UTF8.GetBytes(text), out var build);

        Assert.Equal(expected.Length > 0, isWhole);
        Assert.Equal(expected, Encoding.UTF8.GetString(build.AsUtf8()));
    }

    [Fact]
    public void WhenTheEntryPointsNamesAreRead_ThenTheyAreTheSame()
    {
        Assert.Equal(Plugin.EntryPoint, Encoding.UTF8.GetString(Plugin.EntryPointName));
    }

    [Fact]
    public void GivenALibraryThatIsNotAPlugin_WhenItIsLoaded_ThenItIsAnError()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Plugins");
        var library = System.IO.Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*System.IO.Compression.Native.*").Single();
        var file = Path.Combine(folder, "PluginTests.NoPlugin" + Path.GetExtension(library));
        _ = System.IO.Directory.CreateDirectory(folder);
        System.IO.File.Delete(file);
        System.IO.File.Copy(library, file);

        var loaded = Plugin.Load("PluginTests.NoPlugin"u8);

        Assert.Equal(ErrorCode.NotFound, loaded.Error.Code);
    }

    [Fact]
    public void WhenTheProjectIsRead_ThenItsHashIsMadeFromTheSourcesOfAllOfDnaFrameworksProjects()
    {
        var project = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Dna.Framework.Plugins.csproj"));

        Assert.Contains("<AdditionalFiles Include=\"../**/*.cs\" Exclude=\"../Dna.Framework.Generators/**\" />", project, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenALibraryFromAnyBuildReadsTheHashes_ThenTheyAreInTheSamePlace()
    {
        var load = default(PluginLoadState);

        Assert.Equal(0, (byte*)&load.GameFrameworkHash - (byte*)&load);
        Assert.Equal(sizeof(ulong), (byte*)&load.LibraryFrameworkHash - (byte*)&load);
    }

    private static long SwapAndDestroy<TState>()
        where TState : unmanaged, IPluginState, IBuildState
    {
        UseTheMemoryOnThisThread();
        var allocatedBefore = Memory.Allocator.AllocatedBytes;
        KeepingPlugin<FirstBuildState>.Reset();
        KeepingPlugin<TState>.Reset();
        var state = default(PluginState);
        var load = CreateLoad(&state);
        var secondLoad = CreateLoad(&state);
        new PluginLoad(&load).Attach<KeepingPlugin<FirstBuildState>>();
        Plugin.GetState<FirstBuildState>().Value = 7;
        new PluginLoad(&secondLoad).Attach<KeepingPlugin<TState>>();
        var value = Plugin.GetState<TState>().Value;
        var plugin = new Plugin(&state);
        plugin.Destroy();
        Assert.Equal(0, PluginStateAddress<TState>.Value);
        Assert.False(secondLoad.Result.IsError);
        Assert.Equal(allocatedBefore, Memory.Allocator.AllocatedBytes);
        return value;
    }

    private static void DoNothing()
    {
    }

    private static void UseTheMemoryOnThisThread()
    {
        var block = Memory.Allocator.Allocate<byte>(1);
        Memory.Allocator.Free(block);
    }

    private static PluginLoadState CreateLoad(PluginState* plugin)
    {
        PluginLibrary.CreateLoad(out var load);
        load.Plugin = plugin;
        return load;
    }
}
