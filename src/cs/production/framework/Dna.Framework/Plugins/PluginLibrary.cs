// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class PluginLibrary
{
    private const int MaximumFilePathLength = 256;

    private static ReadOnlySpan<byte> Folder => "Plugins/"u8;

    public static Result Load(ReadOnlySpan<byte> name, ref PluginState plugin)
    {
        var extension = GetExtension();
        var filePathLength = Folder.Length + name.Length + extension.Length;
        if (name.IsEmpty || filePathLength > MaximumFilePathLength)
        {
            return Error.Create(ErrorCode.OutOfRange, "A plugin's library name has 1 to {0} bytes, and '{1}' has {2}."u8, MaximumFilePathLength - Folder.Length - extension.Length, name, name.Length);
        }

        Span<byte> filePath = stackalloc byte[MaximumFilePathLength];
        Folder.CopyTo(filePath);
        name.CopyTo(filePath[Folder.Length..]);
        extension.CopyTo(filePath[(Folder.Length + name.Length)..]);
        filePath = filePath[..filePathLength];
        Span<byte> path = stackalloc byte[Files.MaximumPathLength];
        var pathLength = Files.WriteGamePath(filePath, path, out var pathError);
        if (pathLength < 0)
        {
            return Result.FromError(pathError);
        }

        var library = Open(path[..pathLength]);
        if (library == 0)
        {
            return Error.Create(ErrorCode.NativeLibraryMissing, "The plugin '{0}' couldn't be loaded: '{1}' isn't in the game's folder, or isn't a library for this computer."u8, name, filePath);
        }

        var entryPoint = FindFunction(library, Plugin.EntryPointName);
        if (entryPoint == 0)
        {
            return Error.Create(ErrorCode.NotFound, "The library '{0}' isn't a plugin: it has no function '{1}'."u8, filePath, Plugin.EntryPointName);
        }

        var load = default(PluginLoadState);
        load.PluginRegistry = Memory.PluginRegistryAddress;
        unsafe
        {
            load.PluginRegistrySizeBytes = sizeof(MemoryPluginRegistry);
            load.PluginStateSizeBytes = sizeof(PluginState);
            fixed (PluginState* pluginPointer = &plugin)
            {
                load.Plugin = pluginPointer;
                ((delegate* unmanaged<PluginLoad, void>)entryPoint)(new PluginLoad(&load));
            }
        }

        if (!load.IsAttached)
        {
            return Error.Create(ErrorCode.NotSupported, "The plugin '{0}' didn't attach to the game: its '{1}' has to call PluginLoad.Attach."u8, name, Plugin.EntryPointName);
        }

        if (load.Result.IsError)
        {
            return load.Result.Error;
        }

        return Result.Success;
    }

    private static ReadOnlySpan<byte> GetExtension()
    {
        if (TargetPlatform.IsWindows)
        {
            return ".dll"u8;
        }

        if (TargetPlatform.IsMacOS)
        {
            return ".dylib"u8;
        }

        return TargetPlatform.IsLinux ? ".so"u8 : default;
    }

    private static nint Open(ReadOnlySpan<byte> path)
    {
        if (TargetPlatform.IsWindows)
        {
            return OpenOnWindows(path);
        }

        return TargetPlatform.IsMacOS || TargetPlatform.IsLinux ? Unix.OpenLibrary(path) : 0;
    }

    private static nint FindFunction(nint library, ReadOnlySpan<byte> name)
    {
        if (TargetPlatform.IsWindows)
        {
            return FindFunctionOnWindows(library, name);
        }

        return TargetPlatform.IsMacOS || TargetPlatform.IsLinux ? Unix.FindFunction(library, name) : 0;
    }
}
