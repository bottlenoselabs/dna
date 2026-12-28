// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class PluginLibrary
{
    private static bool HasLibrary(ReadOnlySpan<byte> name)
    {
        Span<byte> filePath = stackalloc byte[MaximumFilePathLength];
        var filePathLength = WriteFilePath(filePath, name, default, GetExtension());
        return Files.Exists(FileFolder.Game, filePath[..filePathLength]);
    }

    private static Result FindEntryPoint(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> build,
        out nint entryPoint)
    {
        entryPoint = 0;
        Span<byte> filePath = stackalloc byte[MaximumFilePathLength];
        filePath = filePath[..WriteFilePath(filePath, name, build, GetExtension())];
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

        entryPoint = FindFunction(library, Plugin.EntryPointName);
        return entryPoint == 0
            ? Error.Create(ErrorCode.NotFound, "The library '{0}' isn't a plugin: it has no function '{1}'."u8, filePath, Plugin.EntryPointName)
            : Result.Success;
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
