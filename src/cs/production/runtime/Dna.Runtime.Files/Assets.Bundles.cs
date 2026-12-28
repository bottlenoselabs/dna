// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

public static partial class Assets
{
    public const int MaximumLoadedBundleCount = 64;

    private static AssetBundleFile _mainBundle;
    private static ArrayBounded<LoadedAssetBundle> _loadedBundles;
    private static int _lastBundleNumber;

    internal static ReadOnlySpan<byte> MainBundleFileName => "assets.bundle"u8;

    internal static ReadOnlySpan<byte> BundlesDirectoryName => "assets/"u8;

    private static ReadOnlySpan<byte> BundleExtension => ".bundle"u8;

    internal static Result OpenMainBundle()
    {
        if (HasRaw())
        {
            return Result.Success;
        }

        return OpenMainBundle(FileFolder.Game, MainBundleFileName);
    }

    internal static Result OpenMainBundle(FileFolder folder, ReadOnlySpan<byte> path)
    {
        if (_mainBundle.IsOpen)
        {
            Checks.Fail("The bundle of the game's assets is already open."u8);
            return Result.Success;
        }

        var file = Files.OpenWithoutLog(folder, path);
        if (file.IsError)
        {
            return file.Error.Code == ErrorCode.FileMissing ? Result.Success : file.Error;
        }

        var opened = _mainBundle.Open(file.Value);
        if (opened.IsError)
        {
            file.Value.Close();
            return opened.Error;
        }

        return Result.Success;
    }

    internal static void CloseMainBundle()
    {
        _mainBundle.Close();
    }

    public static Result<AssetBundle> LoadBundle(ReadOnlySpan<byte> path)
    {
        Span<byte> nameBytes = stackalloc byte[Files.MaximumPathLength];
        var nameLength = Files.WriteAssetName(path, nameBytes, out var error);
        if (nameLength < 0)
        {
            return new Result<AssetBundle>(error);
        }

        ReadOnlySpan<byte> name = nameBytes[..nameLength];
        if (!name.EndsWith(BundleExtension) || !GetBundlePath(name).IsEmpty)
        {
            return Error.Create(ErrorCode.NotParsed, "'{0}' isn't the path of a bundle: its last part has to end with .bundle, and no other part."u8, path);
        }

        if (FindLoadedBundle(name) >= 0)
        {
            return Error.Create(ErrorCode.NotSupported, "The bundle '{0}' is already loaded."u8, path);
        }

        if (_loadedBundles.IsAlive && _loadedBundles.Count == MaximumLoadedBundleCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} loaded bundles at most, so '{1}' wasn't loaded."u8, MaximumLoadedBundleCount, path);
        }

        var bundle = new LoadedAssetBundle { Number = _lastBundleNumber + 1 };
        var read = ReadBundle(path, name, ref bundle);
        if (read.IsError)
        {
            return read.Error;
        }

        bundle.Path = Memory.Allocator.Allocate(name.Length);
        name.CopyTo(bundle.Path.Bytes);
        if (!_loadedBundles.IsAlive)
        {
            _loadedBundles = ArrayBounded.Create<LoadedAssetBundle>(Memory.Allocator, MaximumLoadedBundleCount);
        }

        _ = _loadedBundles.Add(bundle);
        _lastBundleNumber = bundle.Number;
        return new AssetBundle(bundle.Number);
    }

    internal static bool IsBundleLoaded(int number)
    {
        return FindLoadedBundle(number) >= 0;
    }

    internal static void UnloadBundle(int number)
    {
        var index = FindLoadedBundle(number);
        if (index < 0)
        {
            return;
        }

        _loadedBundles[index].File.Close();
        Memory.Allocator.Free(_loadedBundles[index].Path);
        _loadedBundles.RemoveAt(index);
        if (_loadedBundles.IsEmpty)
        {
            _loadedBundles.Destroy();
            _loadedBundles = default;
        }
    }

    internal static Result<int> ReadLoadedBundle(
        int number,
        Span<byte> destination,
        long offset)
    {
        var index = FindLoadedBundle(number);
        if (index < 0)
        {
            return new Error(ErrorCode.Destroyed, "An asset was read, but its bundle was destroyed."u8);
        }

        return new Result<int>(_loadedBundles[index].File.ReadLoaded(destination, offset));
    }

    private static Result ReadBundle(
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> name,
        ref LoadedAssetBundle bundle)
    {
        Span<byte> systemPath = stackalloc byte[Files.MaximumPathLength];
        Span<byte> cookedDirectory = stackalloc byte[Files.MaximumPathLength];
        var cookedDirectoryLength = Files.ReadCookedAssetsDirectory(cookedDirectory);
        if (cookedDirectoryLength > 0)
        {
            var length = Files.JoinAssetPath(
                cookedDirectory[..cookedDirectoryLength],
                name,
                systemPath,
                out var error);
            if (length < 0)
            {
                return Result.FromError(error);
            }

            return Files.IsDirectory(systemPath[..length])
                ? Result.Success
                : Error.Create(ErrorCode.FileMissing, "The bundle '{0}' isn't there. It's a folder in assets/raw, which Assetyard cooks."u8, path);
        }

        var pathLength = Files.Join(BundlesDirectoryName, name, isWindows: false, systemPath);
        if (pathLength < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "The path of the bundle '{0}' is longer than {1} bytes."u8, path, Files.MaximumPathLength);
        }

        var file = Files.OpenWithoutLog(FileFolder.Game, systemPath[..pathLength]);
        if (file.IsError)
        {
            return file.Error;
        }

        var loaded = bundle.File.Load(file.Value, bundle.Number);
        file.Value.Close();
        return loaded.IsError ? loaded.Error : Result.Success;
    }

    internal static bool TryOpenFromBundle(ReadOnlySpan<byte> path, out Result<FileReader> opened)
    {
        Span<byte> nameBytes = stackalloc byte[Files.MaximumPathLength];
        var nameLength = Files.WriteAssetName(path, nameBytes, out var error);
        if (nameLength < 0)
        {
            opened = new Result<FileReader>(error);
            return true;
        }

        ReadOnlySpan<byte> name = nameBytes[..nameLength];
        var bundlePath = GetBundlePath(name);
        if (bundlePath.IsEmpty)
        {
            opened = default;
            return _mainBundle.IsOpen && Open(_mainBundle, path, name, out opened);
        }

        var index = FindLoadedBundle(bundlePath);
        if (index < 0)
        {
            opened = Error.Create(ErrorCode.FileMissing, "The asset '{0}' is in a bundle that isn't loaded: load it with Assets.LoadBundle first."u8, path);
            return true;
        }

        opened = default;
        ref readonly var file = ref _loadedBundles[index].File;
        return file.IsOpen && Open(file, path, name, out opened);
    }

    private static bool Open(
        in AssetBundleFile bundle,
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> name,
        out Result<FileReader> opened)
    {
        opened = bundle.TryFind(name, out var asset)
            ? new Result<FileReader>(asset)
            : Error.Create(ErrorCode.FileMissing, "The asset '{0}' isn't in its bundle."u8, path);
        return true;
    }

    private static ReadOnlySpan<byte> GetBundlePath(ReadOnlySpan<byte> name)
    {
        var end = name.IndexOf(".bundle/"u8);
        return end < 0 ? default : name[..(end + BundleExtension.Length)];
    }

    private static int FindLoadedBundle(ReadOnlySpan<byte> name)
    {
        var count = _loadedBundles.IsAlive ? _loadedBundles.Count : 0;
        for (var i = 0; i < count; i++)
        {
            if (_loadedBundles[i].Path.Bytes.SequenceEqual(name))
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindLoadedBundle(int number)
    {
        var count = _loadedBundles.IsAlive ? _loadedBundles.Count : 0;
        for (var i = 0; i < count; i++)
        {
            if (_loadedBundles[i].Number == number)
            {
                return i;
            }
        }

        return -1;
    }
}
