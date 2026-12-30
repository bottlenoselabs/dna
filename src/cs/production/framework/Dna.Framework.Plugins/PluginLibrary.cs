// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class PluginLibrary
{
    private const int MaximumFilePathLength = 256;
    public const int FramesBetweenBuildReads = 30;

    private static StringSpan Folder => "Plugins/"u8;

    public static StringSpan GameName => "Game"u8;

    private static StringSpan BuildExtension => ".txt"u8;

    private static StringSpan ListExtension => ".plugins"u8;

    public static Result Load(StringSpan name, ref PluginState plugin)
    {
        if (!IsNameValid(name))
        {
            return Error.Create(ErrorCode.OutOfRange, "A plugin's library name has 1 to {0} bytes, and '{1}' has {2}."u8, StringInline.MaximumLength, name, name.Length);
        }

        plugin.Name = new StringInline(name);
        _ = TryReadBuild(name, out plugin.Build);
        return LoadBuild(ref plugin);
    }

    public static bool TryReadList(
        StringSpan hostName,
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

    public static Result LoadGame(in StringInline build, EntityRegistryState* registry)
    {
        CreateLoad(out var load);
        unsafe
        {
            load.GameBuild = registry;
        }

        return LoadBuild(GameName, build, ref load);
    }

    public static void SwapWhenBuilt(ref PluginState plugin)
    {
        if (plugin.Build.IsEmpty || --plugin.FramesUntilBuildRead > 0)
        {
            return;
        }

        plugin.FramesUntilBuildRead = FramesBetweenBuildReads;
        if (!TryReadBuild(plugin.Name, out var build) || build == plugin.Build)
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

    internal static void CreateLoad(out PluginLoadState load)
    {
        load = default;
        load.GameFrameworkHash = FrameworkBuild.Hash;
        load.SharedRegistry = Memory.SharedRegistryAddress;
        unsafe
        {
            load.AfterCrash = Process.AfterCrash;
        }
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

    internal static Result GetResult(StringSpan name, in PluginLoadState load)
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

    private static bool IsNameValid(StringSpan name)
    {
        return !name.IsEmpty && name.Length <= StringInline.MaximumLength;
    }

    private static bool TryReadBuild(StringSpan name, out StringInline build)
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
        CreateLoad(out var load);
        unsafe
        {
            fixed (PluginState* pluginPointer = &plugin)
            {
                load.Plugin = pluginPointer;
                return LoadBuild(plugin.Name, plugin.Build, ref load);
            }
        }
    }

    private static Result LoadBuild(
        StringSpan name,
        StringSpan build,
        ref PluginLoadState load)
    {
        var found = FindEntryPoint(name, build, out var entryPoint);
        if (found.IsError)
        {
            return found.Error;
        }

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
        StringSpan name,
        StringSpan build,
        StringSpan extension)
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
        StringSpan part)
    {
        part.AsUtf8().CopyTo(destination[length..]);
        return length + part.Length;
    }
}
