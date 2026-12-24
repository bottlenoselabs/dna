// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GameLibrary
{
    private static ArrayDynamic<GameLibrarySystem> _systems;
    private static ArrayDynamic<GameLibrarySystem>* _registered;

    public static bool IsRegistering
    {
        get
        {
            unsafe
            {
                return _registered != null;
            }
        }
    }

    public static void Load()
    {
        if (Plugin.AreCompiledIntoGame || TargetPlatform.IsBrowser)
        {
            return;
        }

        var systems = ArrayDynamic.Create<GameLibrarySystem>(Memory.Allocator);
        if (!systems.IsAlive)
        {
            return;
        }

        Result result;
        unsafe
        {
            result = PluginLibrary.LoadGame(&systems);
        }

        if (result.IsError)
        {
            Log.Error("The game runs its own systems, because its library couldn't be loaded: {0}"u8, result.Error);
        }

        Use(systems);
        if (_systems.Count > 0)
        {
            Log.Info("The game runs {0} systems from its library"u8, _systems.Count);
        }
    }

    public static void Use(ArrayDynamic<GameLibrarySystem> systems)
    {
        _systems = systems;
    }

    public static void Unload()
    {
        _systems.Destroy();
        _systems = default;
    }

    public static void Register<TLibrary>(ArrayDynamic<GameLibrarySystem>* systems)
        where TLibrary : IGameLibrary
    {
        unsafe
        {
            _registered = systems;
            TLibrary.RegisterEntityTypes();
            _registered = null;
        }
    }

    public static void Add(in GameLibrarySystem system)
    {
        unsafe
        {
            _ = _registered->Add(system);
        }
    }

    public static void Replace(ulong nameHash, ref SystemState system)
    {
        if (!_systems.IsAlive)
        {
            return;
        }

        foreach (ref readonly var found in _systems.AsSpan())
        {
            if (found.NameHash != nameHash)
            {
                continue;
            }

            if (found.DataBytes != system.Data.Length)
            {
                Log.Error("The system '{0}' isn't the library's, because its fields changed: build the whole game."u8, system.Describer.GetName());
                return;
            }

            system.Run = found.System.Run;
            system.Destroy = found.System.Destroy;
            system.Describer = found.System.Describer;
            system.BudgetShare = found.System.BudgetShare;
            system.ProgressesPerRun = found.System.ProgressesPerRun;
            return;
        }
    }
}
