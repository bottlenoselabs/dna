// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class PluginLibrary
{
    private const int MaximumFilePathLength = 256;
    public const int FramesBetweenBuildReads = 30;

    private static ReadOnlySpan<byte> Folder => "Plugins/"u8;

    public static ReadOnlySpan<byte> GameName => "Game"u8;

    private static ReadOnlySpan<byte> BuildExtension => ".txt"u8;

    private static ReadOnlySpan<byte> ListExtension => ".plugins"u8;

    public static Result Load(ReadOnlySpan<byte> name, ref PluginState plugin)
    {
        if (!IsNameValid(name))
        {
            return Error.Create(ErrorCode.OutOfRange, "A plugin's library name has 1 to {0} bytes, and '{1}' has {2}."u8, StringInline.MaximumLength, name, name.Length);
        }

        plugin.Name = name;
        _ = TryReadBuild(name, out plugin.Build);
        return LoadBuild(ref plugin);
    }

    public static bool TryReadList(
        ReadOnlySpan<byte> hostName,
        Span<byte> text,
        out int length)
    {
        length = 0;
        Span<byte> filePath = stackalloc byte[MaximumFilePathLength];
        var filePathLength = WriteFilePath(filePath, hostName, default, ListExtension);
        var opened = Files.OpenWithoutLog(FileFolder.Game, filePath[..filePathLength]);
        if (opened.IsError)
        {
            return false;
        }

        var file = opened.Value;
        var read = file.Read(text, 0);
        file.Close();
        length = read.IsError ? 0 : read.Value;
        return !read.IsError;
    }

    public static bool TryReadGameBuild(out StringInline build)
    {
        return TryReadBuild(GameName, out build);
    }

    public static Result LoadGame(
        in StringInline build,
        ArrayBounded<SystemState> systems,
        ArrayBounded<EntityTypeLayout> layouts)
    {
        var load = default(PluginLoadState);
        load.GameSystems = systems;
        load.GameLayouts = layouts;
        return LoadBuild(GameName, build.AsUtf8(), ref load);
    }

    public static void SwapWhenBuilt(ref PluginState plugin)
    {
        if (plugin.Build.IsEmpty || --plugin.FramesUntilBuildRead > 0)
        {
            return;
        }

        plugin.FramesUntilBuildRead = FramesBetweenBuildReads;
        if (!TryReadBuild(plugin.Name.AsUtf8(), out var build) || build == plugin.Build)
        {
            return;
        }

        plugin.Build = build;
        var result = LoadBuild(ref plugin);
        if (result.IsError)
        {
            Log.Error("The new build of the plugin '{0}' couldn't be loaded: {1}"u8, plugin.Name, result.Error);
            return;
        }

        Log.Info("The plugin '{0}' was swapped for its new build"u8, plugin.Name);
    }

    internal static bool TryParseBuild(ReadOnlySpan<byte> text, out StringInline build)
    {
        build = default;
        var length = text.IndexOfAny((byte)'\r', (byte)'\n');
        if (length is <= 0 or > StringInline.MaximumLength)
        {
            return false;
        }

        build = text[..length];
        return true;
    }

    internal static Result GetResult(ReadOnlySpan<byte> name, in PluginLoadState load)
    {
        if (load.LibraryFrameworkHash == 0)
        {
            return Error.Create(ErrorCode.NotSupported, "The plugin '{0}' didn't attach to the game: its '{1}' has to call PluginLoad.Attach."u8, name, Plugin.EntryPointName);
        }

        if (load.LibraryFrameworkHash != load.GameFrameworkHash)
        {
            return Error.Create(ErrorCode.WrongVersion, "The plugin '{0}' was built with another DNA Framework than the game: close the game and build both."u8, name);
        }

        return load.Result.IsError ? load.Result.Error : Result.Success;
    }

    private static bool IsNameValid(ReadOnlySpan<byte> name)
    {
        return !name.IsEmpty && name.Length <= StringInline.MaximumLength;
    }

    private static bool TryReadBuild(ReadOnlySpan<byte> name, out StringInline build)
    {
        build = default;
        Span<byte> filePath = stackalloc byte[MaximumFilePathLength];
        var filePathLength = WriteFilePath(filePath, name, default, BuildExtension);
        var opened = Files.OpenWithoutLog(FileFolder.Game, filePath[..filePathLength]);
        if (opened.IsError)
        {
            return false;
        }

        Span<byte> text = stackalloc byte[StringInline.MaximumLength + 1];
        var file = opened.Value;
        var read = file.Read(text, 0);
        file.Close();
        return !read.IsError && TryParseBuild(text[..read.Value], out build);
    }

    private static Result LoadBuild(ref PluginState plugin)
    {
        var load = default(PluginLoadState);
        unsafe
        {
            fixed (PluginState* pluginPointer = &plugin)
            {
                load.Plugin = pluginPointer;
                return LoadBuild(plugin.Name.AsUtf8(), plugin.Build.AsUtf8(), ref load);
            }
        }
    }

    private static Result LoadBuild(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> build,
        ref PluginLoadState load)
    {
        var found = FindEntryPoint(name, build, out var entryPoint);
        if (found.IsError)
        {
            return found.Error;
        }

        load.GameFrameworkHash = FrameworkBuild.Hash;
        load.SharedRegistry = Memory.SharedRegistryAddress;
        unsafe
        {
            fixed (PluginLoadState* loadPointer = &load)
            {
                ((delegate* unmanaged<PluginLoad, void>)entryPoint)(new PluginLoad(loadPointer));
            }
        }

        return GetResult(name, load);
    }

    private static int WriteFilePath(
        Span<byte> destination,
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> build,
        ReadOnlySpan<byte> extension)
    {
        var length = Append(destination, 0, Folder);
        length = Append(destination, length, name);
        if (!build.IsEmpty)
        {
            length = Append(destination, length, "."u8);
            length = Append(destination, length, build);
        }

        return Append(destination, length, extension);
    }

    private static int Append(
        Span<byte> destination,
        int length,
        ReadOnlySpan<byte> part)
    {
        part.CopyTo(destination[length..]);
        return length + part.Length;
    }
}
