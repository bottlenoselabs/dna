// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GameLibrary
{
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

        Log.Info("The game runs {0} systems from its library"u8, result.Value);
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

        Log.Info("The game runs {0} systems from its library's new build"u8, result.Value);
    }

    public static void Unload()
    {
        _build = default;
        _framesUntilBuildRead = 0;
    }

    private static Result<int> LoadBuild()
    {
        var block = Memory.Allocator.Allocate<EntityRegistryState>(1);
        if (block.IsEmpty)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the systems of the game's library."u8);
        }

        ref var registry = ref block.GetRef<EntityRegistryState>(0);
        registry.StartBuild();
        var result = TakeBuild(block);
        var systemCount = registry.SystemCount;
        Memory.Allocator.Free(block);
        if (result.IsError)
        {
            return result.Error;
        }

        return new Result<int>(systemCount);
    }

    private static Result TakeBuild(in MemoryBlock block)
    {
        unsafe
        {
            var registry = (EntityRegistryState*)block.Address;
            var result = PluginLibrary.LoadGame(_build, registry);
            return result.IsError ? result.Error : EntityRegistry.Current->Take(*registry);
        }
    }
}
