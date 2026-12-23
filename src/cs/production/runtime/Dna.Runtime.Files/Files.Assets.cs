// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

public static partial class Files
{
    internal static ReadOnlySpan<byte> CookedAssetsFileName => "CookedAssets.txt"u8;

    private static ReadOnlySpan<byte> RawDirectoryName => TargetPlatform.IsWindows ? "Raw\\"u8 : "Raw/"u8;

    public static bool HasRawAssets()
    {
        Span<byte> directory = stackalloc byte[MaximumPathLength];
        return ReadCookedAssetsDirectory(directory) > 0;
    }

    private static int WriteAssetsPath(
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        Span<byte> name = stackalloc byte[MaximumPathLength];
        var nameLength = WriteAssetName(path, name, out error);
        if (nameLength < 0)
        {
            return -1;
        }

        Span<byte> directory = stackalloc byte[MaximumPathLength];
        var directoryLength = ReadCookedAssetsDirectory(directory);
        if (directoryLength <= 0)
        {
            error = Error.Create(ErrorCode.FileMissing, "The asset '{0}' isn't there: the game's bundle, Assets.bundle, isn't open."u8, path);
            return -1;
        }

        return JoinAssetPath(
            directory[..directoryLength],
            name[..nameLength],
            destination,
            out error);
    }

    internal static int WriteAssetName(
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        if (!CheckAssetPath(path, out error))
        {
            return -1;
        }

        for (var i = 0; i < path.Length; i++)
        {
            destination[i] = ToLowerCase(path[i]);
        }

        return path.Length;
    }

    private static int WriteRawAssetsPath(
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        if (!CheckAssetPath(path, out error))
        {
            return -1;
        }

        Span<byte> directory = stackalloc byte[MaximumPathLength + RawDirectoryName.Length];
        var directoryLength = ReadCookedAssetsDirectory(directory[..MaximumPathLength]);
        if (directoryLength <= 0)
        {
            error = Error.Create(ErrorCode.FileMissing, "The raw asset '{0}' isn't there: only a game that's built has its raw assets, not a published one."u8, path);
            return -1;
        }

        var cookedDirectory = GetDirectory(directory[..directoryLength].TrimEnd("/\\"u8));
        var assetsDirectory = GetDirectory(cookedDirectory.TrimEnd("/\\"u8));
        RawDirectoryName.CopyTo(directory[assetsDirectory.Length..]);
        return JoinAssetPath(
            directory[..(assetsDirectory.Length + RawDirectoryName.Length)],
            path,
            destination,
            out error);
    }

    private static bool CheckAssetPath(ReadOnlySpan<byte> path, out Error error)
    {
        error = default;
        if (IsGamePathValid(path))
        {
            return true;
        }

        error = Error.Create(ErrorCode.NotParsed, "'{0}' isn't a path of an asset: it has to use / between its parts, without ., .., \\, : or a / at its start or end."u8, path);
        return false;
    }

    private static int JoinAssetPath(
        ReadOnlySpan<byte> directory,
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        error = default;
        var length = Join(directory, path, TargetPlatform.IsWindows, destination);
        if (length < 0)
        {
            error = Error.Create(ErrorCode.OutOfRange, "The path of the asset '{0}' is longer than {1} bytes."u8, path, MaximumPathLength);
        }

        return length;
    }

    internal static int ReadCookedAssetsDirectory(Span<byte> destination)
    {
        if (TargetPlatform.IsBrowser)
        {
            return -1;
        }

        var opened = OpenWithoutLog(FileFolder.Game, CookedAssetsFileName);
        if (opened.IsError)
        {
            return -1;
        }

        var reader = opened.Value;
        var read = reader.Read(destination, 0);
        reader.Close();
        if (read.IsError)
        {
            return -1;
        }

        var text = destination[..read.Value];
        var start = text.Length - text.TrimStart(" \t\r\n"u8).Length;
        var directory = text[start..].TrimEnd(" \t\r\n"u8);
        directory.CopyTo(destination);
        return directory.IsEmpty ? -1 : directory.Length;
    }
}
