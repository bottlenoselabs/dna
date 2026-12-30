// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GameLibrary
{
    private static ArrayBounded<EntityTypeLayout> _layouts;
    private static StringInline _build;
    private static int _framesUntilBuildRead;

    public static void Load()
    {
        if (TargetPlatform.IsBrowser || !PluginLibrary.TryReadGameBuild(out _build))
        {
            return;
        }

        var result = LoadBuild();
        if (result.IsError)
        {
            Log.Error("The game runs its own systems, because its library couldn't be loaded: {0}"u8, result.Error);
            return;
        }

        Log.Info("The game runs {0} systems from its library"u8, SystemLibrary.Count);
    }

    public static void SwapWhenBuilt()
    {
        if (_build.IsEmpty || App.IsRecordingOrReplaying || --_framesUntilBuildRead > 0)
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

        Log.Info("The game runs {0} systems from its library's new build"u8, SystemLibrary.Count);
    }

    public static void Unload()
    {
        SystemLibrary.Clear();
        _layouts.Destroy();
        _layouts = default;
        _build = default;
        _framesUntilBuildRead = 0;
    }

    private static Result LoadBuild()
    {
        if (!_layouts.IsAlive)
        {
            _layouts = ArrayBounded.Create<EntityTypeLayout>(Memory.Allocator, SystemLibrary.MaximumLayoutCount);
            if (!_layouts.IsAlive)
            {
                return SystemLibrary.OutOfMemory;
            }

            var listed = SystemLibrary.List(_layouts);
            if (listed.IsError)
            {
                _layouts.Destroy();
                _layouts = default;
                return listed.Error;
            }
        }

        var systems = ArrayBounded.Create<SystemState>(Memory.Allocator, SystemLibrary.MaximumSystemKindCount);
        if (!systems.IsAlive)
        {
            return SystemLibrary.OutOfMemory;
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

        SystemLibrary.Use(systems);
        return Result.Success;
    }
}
