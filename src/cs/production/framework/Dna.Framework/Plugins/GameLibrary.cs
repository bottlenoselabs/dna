// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GameLibrary
{
    public const int MaximumSystemKindCount = 256;
    public const int MaximumLayoutCount = 2 * (World.MaximumComponentCount + MaximumSystemKindCount);

    private static ArrayBounded<SystemState> _systems;
    private static ArrayBounded<EntityTypeLayout> _layouts;
    private static StringInline _build;
    private static int _framesUntilBuildRead;
    private static ArrayBounded<SystemState> _registered;
    private static ArrayBounded<EntityTypeLayout> _listed;
    private static bool _isFull;

    public static bool IsRegistering => _registered.IsAlive;

    public static bool IsListing => _listed.IsAlive;

    private static Error OutOfMemory => new(ErrorCode.OutOfMemory, "There's no memory left for the systems of the game's library."u8);

    private static Error TooManyKinds => Error.Create(ErrorCode.OutOfRange, "A game can have at most {0} kinds of components, tags and relationships, and {1} kinds of systems, and it has more."u8, World.MaximumComponentCount, MaximumSystemKindCount);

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

    public static void Use(ArrayBounded<SystemState> systems)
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

    public static Result ListGame(ArrayBounded<EntityTypeLayout> layouts)
    {
        _isFull = false;
        _listed = layouts;
        EntityTypes.RegisterAll(default);
        _listed = default;
        return _isFull ? TooManyKinds : Result.Success;
    }

    public static Result Register<TLibrary>(ArrayBounded<SystemState> systems, ArrayBounded<EntityTypeLayout> gameLayouts)
        where TLibrary : IGameLibrary
    {
        var layouts = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, MaximumLayoutCount);
        if (!layouts.IsAlive)
        {
            return OutOfMemory;
        }

        _isFull = false;
        _listed = layouts;
        _registered = systems;
        TLibrary.RegisterEntityTypes();
        _registered = default;
        _listed = default;
        var result = _isFull ? TooManyKinds : AddNewLayouts(layouts.AsSpan(), gameLayouts);
        layouts.Destroy();
        if (result.IsError)
        {
            systems.Clear();
            return result.Error;
        }

        TLibrary.RegisterEntityTypes();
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
        var index = Find(_listed.AsSpan(), layout.Key);
        if (index >= 0 && _listed[index].Hash == layout.Hash)
        {
            return;
        }

        if (_listed.Count == _listed.Capacity)
        {
            _isFull = true;
            return;
        }

        _ = _listed.Add(layout);
    }

    public static void Add(in SystemState system)
    {
        foreach (ref readonly var registered in _registered.AsSpan())
        {
            if (registered.NameHash == system.NameHash)
            {
                return;
            }
        }

        if (_registered.Count == _registered.Capacity)
        {
            _isFull = true;
            return;
        }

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
            _layouts = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, MaximumLayoutCount);
            if (!_layouts.IsAlive)
            {
                return OutOfMemory;
            }

            var listed = ListGame(_layouts);
            if (listed.IsError)
            {
                _layouts.Destroy();
                _layouts = default;
                return listed.Error;
            }
        }

        var systems = ArrayBounded.Create<SystemState>(Memory.Allocator, MaximumSystemKindCount);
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

    private static Result AddNewLayouts(ReadOnlySpan<EntityTypeLayout> layouts, ArrayBounded<EntityTypeLayout> gameLayouts)
    {
        var newCount = 0;
        foreach (ref readonly var layout in layouts)
        {
            var index = Find(gameLayouts.AsSpan(), layout.Key);
            if (index < 0)
            {
                newCount++;
            }
            else if (gameLayouts[index].Hash != layout.Hash)
            {
                return Error.Create(ErrorCode.WrongVersion, "The fields of '{0}', or of something in it, changed: close the game and build all of it."u8, layout.Describer.GetName());
            }
        }

        if (newCount > gameLayouts.Capacity - gameLayouts.Count)
        {
            return new Error(ErrorCode.OutOfRange, "There's no room left for the components and systems that are new since the game started: close the game and build all of it."u8);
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
