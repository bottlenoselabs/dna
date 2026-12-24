// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GameLibrary
{
    private static ArrayDynamic<SystemState> _systems;
    private static ArrayDynamic<EntityTypeLayout> _layouts;
    private static StringInline _build;
    private static int _framesUntilBuildRead;
    private static ArrayDynamic<SystemState> _registered;
    private static ArrayDynamic<EntityTypeLayout> _listed;

    public static bool IsRegistering => _registered.IsAlive;

    public static bool IsListing => _listed.IsAlive;

    private static Error OutOfMemory => new(ErrorCode.OutOfMemory, "There's no memory left for the systems of the game's library."u8);

    public static void Load()
    {
        if (Plugin.AreCompiledIntoGame || TargetPlatform.IsBrowser || !PluginLibrary.TryReadGameBuild(out _build))
        {
            return;
        }

        var result = LoadBuild();
        if (result.IsError)
        {
            Log.Error("The game runs its own systems, because its library couldn't be loaded: {0}"u8, result.Error);
            return;
        }

        Log.Info("The game runs {0} systems from its library"u8, _systems.Count);
    }

    public static void SwapWhenBuilt()
    {
        if (_build.IsEmpty || Game.IsRecordingOrReplaying || --_framesUntilBuildRead > 0)
        {
            return;
        }

        _framesUntilBuildRead = PluginLibrary.FramesBetweenBuildReads;
        if (!PluginLibrary.TryReadGameBuild(out var build) || build == _build)
        {
            return;
        }

        _build = build;
        var result = LoadBuild();
        if (result.IsError)
        {
            Log.Error("The game keeps the systems it has, because its library's new build couldn't be loaded: {0}"u8, result.Error);
            return;
        }

        Log.Info("The game runs {0} systems from its library's new build"u8, _systems.Count);
    }

    public static void Use(ArrayDynamic<SystemState> systems)
    {
        _systems.Destroy();
        _systems = systems;
        WorldList.ReplaceSystems();
    }

    public static void Unload()
    {
        _systems.Destroy();
        _systems = default;
        _layouts.Destroy();
        _layouts = default;
        _build = default;
        _framesUntilBuildRead = 0;
    }

    public static void ListGame(ArrayDynamic<EntityTypeLayout> layouts)
    {
        _listed = layouts;
        EntityTypes.RegisterAll(default);
        _listed = default;
    }

    public static Result Register<TLibrary>(ArrayDynamic<SystemState> systems, ArrayDynamic<EntityTypeLayout> gameLayouts)
        where TLibrary : IGameLibrary
    {
        var layouts = ArrayDynamic.Create<EntityTypeLayout>(Memory.Allocator);
        if (!layouts.IsAlive)
        {
            return OutOfMemory;
        }

        _listed = layouts;
        TLibrary.RegisterEntityTypes();
        _listed = default;
        var result = AddNewLayouts(layouts.AsSpan(), gameLayouts);
        layouts.Destroy();
        if (result.IsError)
        {
            return result.Error;
        }

        _registered = systems;
        TLibrary.RegisterEntityTypes();
        _registered = default;
        return Result.Success;
    }

    public static void AddLayout<T, TDescriber>()
        where T : unmanaged
        where TDescriber : unmanaged, IEntityTypeDescriber<T>
    {
        var layout = new EntityTypeLayout
        {
            Key = default(TDescriber).LayoutKey,
            Hash = default(TDescriber).LayoutHash,
            Describer = EntityDescriberFunctions<T, TDescriber>.Create()
        };
        _ = _listed.Add(layout);
    }

    public static void Add(in SystemState system)
    {
        _ = _registered.Add(system);
    }

    public static void Replace(ref SystemState system)
    {
        if (!_systems.IsAlive)
        {
            return;
        }

        foreach (ref readonly var found in _systems.AsSpan())
        {
            if (found.NameHash != system.NameHash)
            {
                continue;
            }

            if (found.ProgressesPerRun < 1)
            {
                Log.Error("The system '{0}' isn't the library's, because that one runs once in fewer than one progress."u8, system.Describer.GetName());
                return;
            }

            system.Run = found.Run;
            system.Destroy = found.Destroy;
            system.Describer = found.Describer;
            system.BudgetShare = found.BudgetShare;
            system.ProgressesPerRun = found.ProgressesPerRun;
            return;
        }
    }

    private static Result LoadBuild()
    {
        if (!_layouts.IsAlive)
        {
            _layouts = ArrayDynamic.Create<EntityTypeLayout>(Memory.Allocator);
            if (!_layouts.IsAlive)
            {
                return OutOfMemory;
            }

            ListGame(_layouts);
        }

        var systems = ArrayDynamic.Create<SystemState>(Memory.Allocator, _layouts.Count);
        if (!systems.IsAlive)
        {
            return OutOfMemory;
        }

        var result = PluginLibrary.LoadGame(
            _build,
            systems,
            _layouts);
        if (result.IsError)
        {
            systems.Destroy();
            return result.Error;
        }

        Use(systems);
        return Result.Success;
    }

    private static Result AddNewLayouts(ReadOnlySpan<EntityTypeLayout> layouts, ArrayDynamic<EntityTypeLayout> gameLayouts)
    {
        foreach (ref readonly var layout in layouts)
        {
            var index = Find(gameLayouts.AsSpan(), layout.Key);
            if (index >= 0 && gameLayouts[index].Hash != layout.Hash)
            {
                return Error.Create(ErrorCode.WrongVersion, "The fields of '{0}', or of something in it, changed: close the game and build all of it."u8, layout.Describer.GetName());
            }
        }

        foreach (ref readonly var layout in layouts)
        {
            if (Find(gameLayouts.AsSpan(), layout.Key) < 0)
            {
                _ = gameLayouts.Add(layout);
            }
        }

        return Result.Success;
    }

    private static int Find(ReadOnlySpan<EntityTypeLayout> layouts, ulong key)
    {
        for (var i = 0; i < layouts.Length; i++)
        {
            if (layouts[i].Key == key)
            {
                return i;
            }
        }

        return -1;
    }
}
