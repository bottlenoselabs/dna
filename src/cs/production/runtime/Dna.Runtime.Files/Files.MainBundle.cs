// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

public static partial class Files
{
    private static AssetBundle _mainBundle;

    internal static ReadOnlySpan<byte> MainBundleFileName => "Assets.bundle"u8;

    internal static Result OpenMainBundle()
    {
        Span<byte> directory = stackalloc byte[MaximumPathLength];
        if (ReadCookedAssetsDirectory(directory) > 0)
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

        var file = OpenWithoutLog(folder, path);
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

    private static Result<FileReader> OpenFromMainBundle(ReadOnlySpan<byte> path)
    {
        Span<byte> name = stackalloc byte[MaximumPathLength];
        var nameLength = WriteAssetName(path, name, out var error);
        if (nameLength < 0)
        {
            return new Result<FileReader>(error);
        }

        if (!_mainBundle.TryFind(name[..nameLength], out var asset))
        {
            return Error.Create(ErrorCode.FileMissing, "The asset '{0}' isn't in the game's bundle."u8, path);
        }

        return new Result<FileReader>(asset);
    }
}
