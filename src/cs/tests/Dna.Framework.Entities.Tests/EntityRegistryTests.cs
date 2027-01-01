// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class EntityRegistryTests : IDisposable
{
    private readonly TestEntityRegistry _saved;

    public EntityRegistryTests()
    {
        LogMessages.Capture();
        _saved = TestEntityRegistry.CreateCopy();
    }

    private static ref EntityRegistryState Game
    {
        get
        {
            unsafe
            {
                return ref *EntityRegistry.Current;
            }
        }
    }

    public void Dispose()
    {
        _saved.Restore();
        LogMessages.Release();
    }

    [Fact]
    public void WhenTheProgramStarts_ThenItsTypesAreRegistered()
    {
        Assert.Equal(3, Game.Systems[FindSystem<ThirdProgressSystem>(Game)].Code.ProgressesPerRun);
        Assert.True(FindSystem<MovingSystem>(Game) >= 0);
        Assert.Equal("TestPosition", GetName(Game.Components[EntityComponentIndex<TestPosition>.Value].Functions));
    }

    [Fact]
    public void WhenABuildRegisters_ThenOnlyItsOwnRegistryHasItsTypes()
    {
        var componentCount = EntityComponents.Count;
        var systemCount = Game.SystemCount;
        SetNumberedLibrary(1, 1);

        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();

        Assert.Equal(1, build.State.ComponentCount);
        Assert.Equal(1, build.State.SystemCount);
        Assert.Equal(componentCount, EntityComponents.Count);
        Assert.Equal(systemCount, Game.SystemCount);
        build.Destroy();
    }

    [Fact]
    public void WhenABuildRegistersAsManyTagsAsFit_ThenTheGamesComponentsKeepTheirKinds()
    {
        SetNumberedLibrary(0, World.MaximumComponentCount);

        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();
        var messages = LogMessages.Messages;

        Assert.Equal(World.MaximumComponentCount, build.State.ComponentCount);
        Assert.False(build.State.IsFull);
        Assert.Empty(messages);
        build.Destroy();
    }

    [Fact]
    public void GivenARegisteredTag_WhenItIsRegisteredByItsNameOnly_ThenItKeepsItsKind()
    {
        var marker = EntityComponentIndex<TestMarker>.Value;

        new EntityRegistry(EntityRegistry.Current).AddName<TestMarker>(EntityComponents.GetNameHash(marker));
        var messages = LogMessages.Messages;

        Assert.Empty(messages);
        Assert.Equal(EntityComponents.TagSize, Game.Components[marker].EncodedSize);
        Assert.Equal("TestMarker", GetName(Game.Components[marker].Functions));
    }

    [Fact]
    public void WhenTheFirstSystemIsUsed_ThenItGetsItsCode()
    {
        var system = default(SystemState);
        system.Code.NameHash = Game.Systems[0].Code.NameHash;

        Game.UseSystem(ref system);

        Assert.Equal(Game.Systems[0].Code.ProgressesPerRun, system.Code.ProgressesPerRun);
    }

    [Fact]
    public void WhenAParallelSystemIsUsed_ThenItHasWhatItReadsAndWrites()
    {
        var system = default(SystemState);
        system.Code.NameHash = Game.Systems[FindSystem<MovingSystem>(Game)].Code.NameHash;

        Game.UseSystem(ref system);

        Assert.False(system.Access.IsAlone);
        Assert.False(system.Access.UsesMemory);
        Assert.True(system.Access.Reads<TestSpeed>());
        Assert.False(system.Access.Writes<TestSpeed>());
        Assert.True(system.Access.Writes<TestPosition>());
        Assert.False(system.Access.Reads<TestWind>());
    }

    [Fact]
    public void WhenASystemIsUsed_ThenItHasWhatItWrites()
    {
        var system = default(SystemState);
        system.Code.NameHash = Game.Systems[FindSystem<ThirdProgressSystem>(Game)].Code.NameHash;

        Game.UseSystem(ref system);

        Assert.False(system.Access.IsAlone);
        Assert.True(system.Access.Writes<TestRecord>());
    }

    [Fact]
    public void GivenASystemThatIsNotRegistered_WhenItIsUsed_ThenItRunsAlone()
    {
        var system = default(SystemState);
        system.Code.NameHash = ulong.MaxValue / 3;

        Game.UseSystem(ref system);

        Assert.True(system.Access.IsAlone);
    }

    [Fact]
    public void GivenABuildWithAnotherAccess_WhenItIsTaken_ThenTheSystemHasTheNewOne()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        build.State.Systems[FindSystem<MovingSystem>(build.State)].Code.AccessFunction = &AddWind;
        var system = default(SystemState);
        system.Code.NameHash = Game.Systems[FindSystem<MovingSystem>(Game)].Code.NameHash;
        Game.UseSystem(ref system);
        system.Access.RunAlone();

        var result = Game.Take(build.State);
        Game.UseSystem(ref system);

        Assert.False(result.IsError);
        Assert.False(system.Access.IsAlone);
        Assert.True(system.Access.UsesMemory);
        Assert.True(system.Access.Writes<TestWind>());
        Assert.False(system.Access.Writes<TestPosition>());
        build.Destroy();
    }

    [Fact]
    public void GivenABuild_WhenItIsTaken_ThenTheGameHasItsSystems()
    {
        SetNumberedLibrary(2, 0);
        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();
        var systemCount = Game.SystemCount;

        var result = Game.Take(build.State);

        Assert.False(result.IsError);
        Assert.Equal(systemCount + 2, Game.SystemCount);
        Assert.True(Game.FindSystem(2) >= 0);
        build.Destroy();
    }

    [Theory]
    [InlineData("TestPosition")]
    [InlineData("TestMarker")]
    [InlineData("TestFollows")]
    public void GivenAChangedComponent_WhenABuildIsTaken_ThenItIsRefused(string name)
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        build.State.Components[FindComponent(build.State, name)].Layouts.Own++;

        AssertIsRefused(build, "The fields of '" + name + "', or of something in it, changed");
    }

    [Fact]
    public void GivenAChangedComponentOfAnotherAssembly_WhenABuildIsTaken_ThenItIsRefused()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        build.State.Components[FindComponent(build.State, "ChildOf")].Layouts.Referenced++;

        AssertIsRefused(build, "The fields of 'ChildOf', or of something in it, changed");
    }

    [Fact]
    public void GivenAChangedSystem_WhenABuildIsTaken_ThenItIsRefused()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        build.State.Systems[FindSystem<ThirdProgressSystem>(build.State)].Layouts.Own++;

        AssertIsRefused(build, "The fields of 'ThirdProgressSystem', or of something in it, changed");
    }

    [Fact]
    public void GivenAChangedParallelSystem_WhenABuildIsTaken_ThenItIsRefused()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        build.State.Systems[FindSystem<MovingSystem>(build.State)].Layouts.Own++;

        AssertIsRefused(build, "The fields of 'MovingSystem', or of something in it, changed");
    }

    [Fact]
    public void GivenANewTypeBeforeAChangedOne_WhenABuildIsTaken_ThenNeitherIsKept()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        build.State.Components[0].NameHash = ulong.MaxValue / 3;
        build.State.Systems[build.State.SystemCount - 1].Layouts.Own++;

        AssertIsRefused(build, "changed: close the game");
    }

    [Fact]
    public void GivenMoreNewComponentsThanThereIsRoomFor_WhenABuildIsTaken_ThenItIsRefused()
    {
        SetNumberedLibrary(0, World.MaximumComponentCount - EntityComponents.Count + 1);
        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();

        AssertIsRefused(build, "no room left");
    }

    [Fact]
    public void GivenAsManyNewComponentsAsThereIsRoomFor_WhenABuildIsTaken_ThenAllAreKept()
    {
        SetNumberedLibrary(0, World.MaximumComponentCount);
        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();
        _ = WorldList.Count;
        var game = Memory.SharedRegistryAddress;
        var emptyGame = Memory.Allocator.Allocate<MemorySharedRegistry>(1);
        emptyGame.Bytes.Clear();
        AttachSharedRegistry((nint)emptyGame.Address);

        var result = Game.Take(build.State);
        var componentCount = EntityComponents.Count;
        AttachSharedRegistry(game);
        Memory.Allocator.Free(emptyGame);

        Assert.False(result.IsError);
        Assert.Equal(World.MaximumComponentCount, componentCount);
        build.Destroy();
    }

    [Fact]
    public void GivenMoreNewSystemsThanThereIsRoomFor_WhenABuildIsTaken_ThenItIsRefused()
    {
        SetNumberedLibrary(EntityRegistryState.MaximumSystemKindCount - Game.SystemCount + 1, 0);
        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();

        AssertIsRefused(build, "no room left");
    }

    [Fact]
    public void GivenAsManyNewSystemsAsThereIsRoomFor_WhenABuildIsTaken_ThenAllAreKept()
    {
        SetNumberedLibrary(EntityRegistryState.MaximumSystemKindCount - Game.SystemCount, 0);
        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();

        var result = Game.Take(build.State);

        Assert.False(result.IsError);
        Assert.Equal(EntityRegistryState.MaximumSystemKindCount, Game.SystemCount);
        build.Destroy();
    }

    [Fact]
    public void GivenABuildWithMoreSystemsThanFit_WhenItIsTaken_ThenItIsRefused()
    {
        SetNumberedLibrary(EntityRegistryState.MaximumSystemKindCount + 1, 0);
        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();

        AssertIsRefused(build, "256 kinds of systems, and it has more");
    }

    [Fact]
    public void GivenABuildWithMoreComponentsThanFit_WhenItIsTaken_ThenItIsRefused()
    {
        SetNumberedLibrary(0, World.MaximumComponentCount + 1);
        var build = TestEntityRegistry.CreateBuild<NumberedGameLibrary<NumberedSystem>>();

        AssertIsRefused(build, "256 kinds of systems, and it has more");
    }

    [Fact]
    public void WhenABuildRepeatsItsTypes_ThenEachIsRegisteredOnce()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();

        var repeatedBuild = TestEntityRegistry.CreateBuild<RepeatingGameLibrary<TestGameLibrary>>();

        Assert.Equal(build.State.ComponentCount, repeatedBuild.State.ComponentCount);
        Assert.Equal(build.State.SystemCount, repeatedBuild.State.SystemCount);
        build.Destroy();
        repeatedBuild.Destroy();
    }

    [Fact]
    public void WhenTheSameBuildIsTakenManyTimes_ThenNothingIsAdded()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        var componentCount = EntityComponents.Count;
        var systemCount = Game.SystemCount;

        for (var i = 0; i < 10; i++)
        {
            Assert.False(Game.Take(build.State).IsError);
        }

        Assert.Equal(componentCount, EntityComponents.Count);
        Assert.Equal(systemCount, Game.SystemCount);
        build.Destroy();
    }

    [Fact]
    public void GivenATypesOwnAssembly_WhenAnotherAssemblyRegistersIt_ThenItKeepsItsOwnFunctions()
    {
        var own = default(EntityRegistryComponent);
        own.Layouts.Own = 1;
        own.Functions = Game.Components[EntityComponentIndex<TestPosition>.Value].Functions;
        var referenced = default(EntityRegistryComponent);
        referenced.Layouts.Referenced = 2;
        referenced.Functions = Game.Components[EntityComponentIndex<TestMarker>.Value].Functions;
        var ownFirst = own;
        var ownLast = referenced;

        ownFirst.Add(referenced);
        ownLast.Add(own);

        Assert.Equal("TestPosition", GetName(ownFirst.Functions));
        Assert.Equal("TestPosition", GetName(ownLast.Functions));
        Assert.Equal(1UL, ownFirst.Layouts.Own);
        Assert.Equal(2UL, ownFirst.Layouts.Referenced);
        Assert.Equal(1UL, ownLast.Layouts.Own);
        Assert.Equal(2UL, ownLast.Layouts.Referenced);
    }

    [Fact]
    public void GivenASystemsOwnAssembly_WhenAnotherAssemblyRegistersIt_ThenItKeepsItsOwnCode()
    {
        var own = default(EntityRegistrySystem);
        own.Layouts.Own = 1;
        own.Code.NameHash = 1;
        own.Code.ProgressesPerRun = 1;
        var referenced = own;
        referenced.Layouts = new EntityRegistryLayouts { Referenced = 2 };
        referenced.Code.ProgressesPerRun = 2;
        var ownFirst = own;
        var ownLast = referenced;

        ownFirst.Add(referenced);
        ownLast.Add(own);

        Assert.Equal(1, ownFirst.Code.ProgressesPerRun);
        Assert.Equal(1, ownLast.Code.ProgressesPerRun);
    }

    [Fact]
    public void GivenATakenSystem_WhenAWorldIsMadeAndRuns_ThenItRunsThatSystem()
    {
        TakeReplacement<ThirdProgressSystem>();
        var world = CreateWorld();

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    [Fact]
    public void GivenATakenParallelSystem_WhenAWorldIsMadeAndRuns_ThenItRunsThatSystem()
    {
        Assert.False(Jobs.Initialize(1).IsError);
        var system = Game.Systems[FindSystem<MovingSystem>(Game)];
        system.Code.ProgressesPerRun = 3;
        var build = TestEntityRegistry.CreateBuild();
        _ = build.State.AddSystem(system);
        Assert.False(Game.Take(build.State).IsError);
        var world = World.Create("Test"u8);
        var entity = world.CreateEntity();
        entity.Set(default(TestPosition));
        entity.Set(new TestSpeed { Value = 1 });
        world.AddSystem(default(MovingSystem), world.Query<TestPosition, TestSpeed>());

        for (var i = 0; i < 6; i++)
        {
            world.Progress();
        }

        var moved = entity.Get<TestPosition>().X;
        world.Destroy();
        Jobs.Shutdown();
        build.Destroy();
        Assert.Equal(2, moved);
    }

    [Fact]
    public void GivenASystemThatOnlyAnotherAssemblyAdds_WhenABuildIsTaken_ThenItRunsTheBuilds()
    {
        TakeReplacement<ThirdProgressSystem>(new EntityRegistryLayouts { Referenced = 1 });
        var world = CreateWorld();

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    [Fact]
    public void GivenAComponentThatOnlyAnotherAssemblyUses_WhenABuildIsTaken_ThenItHasTheBuildsFunctions()
    {
        var position = EntityComponentIndex<TestPosition>.Value;
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        ref var component = ref build.State.Components[FindComponent(build.State, "TestPosition")];
        component.Layouts = new EntityRegistryLayouts { Referenced = 1 };
        component.Functions = Game.Components[EntityComponentIndex<TestMarker>.Value].Functions;

        var result = Game.Take(build.State);

        Assert.False(result.IsError);
        Assert.Equal("TestMarker", GetName(Game.Components[position].Functions));
        build.Destroy();
    }

    [Fact]
    public void GivenABuildWithItsOwnNumbers_WhenItIsTaken_ThenItsComponentsGetTheGamesNumbers()
    {
        var position = EntityComponentIndex<TestPosition>.Value;
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        EntityComponentIndex<TestPosition>.Set(position + 1);

        var result = Game.Take(build.State);
        var taken = EntityComponentIndex<TestPosition>.Value;
        EntityComponentIndex<TestPosition>.Set(position);

        Assert.False(result.IsError);
        Assert.Equal(position, taken);
        build.Destroy();
    }

    [Fact]
    public void GivenATypeThatOnlyAnotherAssemblyUsed_WhenItsOwnAssemblysBuildIsTaken_ThenItIsNotRefused()
    {
        Game.Components[EntityComponentIndex<TestPosition>.Value].Layouts = new EntityRegistryLayouts { Referenced = 1 };
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();

        var result = Game.Take(build.State);

        Assert.False(result.IsError);
        build.Destroy();
    }

    [Fact]
    public void GivenAComponentOfAnotherSizeWithoutAKnownLayout_WhenABuildIsTaken_ThenItIsRefused()
    {
        var build = TestEntityRegistry.CreateBuild<TestGameLibrary>();
        ref var component = ref build.State.Components[FindComponent(build.State, "TestPosition")];
        component.Layouts = default;
        component.EncodedSize++;

        AssertIsRefused(build, "The fields of 'TestPosition', or of something in it, changed");
    }

    [Fact]
    public void GivenTwoWorlds_WhenABuildIsTakenBetweenTwoSteps_ThenBothSwapTheirSystems()
    {
        var first = CreateWorld();
        var second = CreateWorld();
        Assert.Equal(0, CountRuns(first, 6));

        TakeReplacement<ThirdProgressSystem>();

        Assert.Equal(2, CountRuns(first, 6));
        Assert.Equal(2, CountRuns(second, 6));
        first.Destroy();
        second.Destroy();
    }

    [Fact]
    public void GivenAWorldsSystem_WhenANewBuildDoesNotHaveIt_ThenItKeepsItsCode()
    {
        TakeReplacement<ThirdProgressSystem>();
        var world = CreateWorld();
        var build = TestEntityRegistry.CreateBuild();

        var result = Game.Take(build.State);

        Assert.False(result.IsError);
        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
        build.Destroy();
    }

    [Fact]
    public void GivenAWorldsSystem_WhenANewBuildsCouldNeverRun_ThenItIsNotSwapped()
    {
        TakeReplacement<ThirdProgressSystem>();
        var world = CreateWorld();

        TakeReplacement<UnrunnableSystem>();

        Assert.Equal(2, CountRuns(world, 6));
        world.Destroy();
    }

    private static void AttachSharedRegistry(nint address)
    {
        Memory.AttachSharedRegistry(address);
        EntityComponents.Forget();
        EntityRegistry.Forget();
    }

    private static void AssertIsRefused(TestEntityRegistry build, string message)
    {
        var componentCount = EntityComponents.Count;
        var before = TestEntityRegistry.CreateCopy();

        var result = Game.Take(build.State);

        AssertIsError(result, message);
        Assert.Equal(componentCount, EntityComponents.Count);
        Assert.True(before.IsSameAsCurrent());
        before.Destroy();
        build.Destroy();
    }

    private static void AssertIsError(Result result, string message)
    {
        Assert.True(result.IsError);
        Span<byte> text = stackalloc byte[256];
        var length = result.Error.Write(text, default, out _);
        Assert.Contains(message, Encoding.UTF8.GetString(text[..length]), StringComparison.Ordinal);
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

    private static void TakeReplacement<T>()
        where T : unmanaged, ISystem
    {
        TakeReplacement<T>(Game.Systems[FindSystem<YearlySystem>(Game)].Layouts);
    }

    private static void TakeReplacement<T>(in EntityRegistryLayouts layouts)
        where T : unmanaged, ISystem
    {
        var system = default(EntityRegistrySystem);
        system.Layouts = layouts;
        SystemFunctions<T>.CreateCode(out system.Code);
        system.Code.NameHash = SystemDescriber<YearlySystem>.NameHash;
        var build = TestEntityRegistry.CreateBuild();
        build.State.AddSystem(system);

        Assert.False(Game.Take(build.State).IsError);
        build.Destroy();
    }

    private static int FindSystem<T>(in EntityRegistryState registry)
        where T : unmanaged
    {
        return registry.FindSystem(SystemDescriber<T>.NameHash);
    }

    private static int FindComponent(in EntityRegistryState registry, string name)
    {
        for (var i = 0; i < registry.ComponentCount; i++)
        {
            if (GetName(registry.Components[i].Functions) == name)
            {
                return i;
            }
        }

        return -1;
    }

    private static string GetName(in EntityTypeFunctions functions)
    {
        return Encoding.UTF8.GetString(functions.GetName().AsUtf8());
    }

    private static void AddWind(ref SystemAccess access)
    {
        access.Write<TestWind>();
        access.UseMemory();
    }

    private static void SetNumberedLibrary(int systemCount, int tagCount)
    {
        NumberedGameLibrary<NumberedSystem>.SystemCount = systemCount;
        NumberedGameLibrary<NumberedSystem>.TagCount = tagCount;
    }
}
