// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class PluginLibrary
{
    private static ReadOnlySpan<byte> PathExtension => ".path"u8;

    private static bool HasLibrary(ReadOnlySpan<byte> name)
    {
        Span<byte> filePath = stackalloc byte[MaximumFilePathLength];
        var filePathLength = WriteFilePath(filePath, name, default, PathExtension);
        return Files.Exists(FileFolder.Game, filePath[..filePathLength]);
    }

    private static Result FindEntryPoint(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> build,
        out nint entryPoint)
    {
        entryPoint = 0;
        Span<byte> filePath = stackalloc byte[MaximumFilePathLength];
        filePath = filePath[..WriteFilePath(filePath, name, build, PathExtension)];
        var opened = Files.OpenWithoutLog(FileFolder.Game, filePath);
        if (opened.IsError)
        {
            return Error.Create(ErrorCode.NativeLibraryMissing, "The plugin '{0}' couldn't be loaded: '{1}' isn't in the game's folder."u8, name, filePath);
        }

        Span<byte> path = stackalloc byte[Files.MaximumPathLength];
        var file = opened.Value;
        var read = file.Read(path, 0);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        if (!PluginAssembly.TryLoad(path[..read.Value], out var assembly))
        {
            return Error.Create(ErrorCode.NativeLibraryMissing, "The plugin '{0}' couldn't be loaded, because its assembly is gone: build the game again."u8, name);
        }

        entryPoint = PluginAssembly.FindFunction(assembly, Plugin.EntryPointName);
        return entryPoint == 0
            ? Error.Create(ErrorCode.NotFound, "The assembly of '{0}' isn't a plugin: it has no function '{1}'."u8, name, Plugin.EntryPointName)
            : Result.Success;
    }
}
