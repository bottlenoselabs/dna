// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    internal static ReadOnlySpan<byte> CookedAssetsFileName => "CookedAssets.txt"u8;

    private static ReadOnlySpan<byte> RawFolderName => TargetPlatform.IsWindows ? "Raw\\"u8 : "Raw/"u8;

    public static bool HasRawAssets()
    {
        Span<byte> folder = stackalloc byte[MaximumPathLength];
        return ReadCookedAssetsFolder(folder) > 0;
    }

    private static int WriteAssetsPath(
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        Span<byte> folder = stackalloc byte[MaximumPathLength];
        var folderLength = ReadCookedAssetsFolder(folder);
        if (folderLength <= 0)
        {
            return WriteGamePath(path, destination, out error);
        }

        return JoinAssetPath(
            folder[..folderLength],
            path,
            destination,
            out error);
    }

    private static int WriteRawAssetsPath(
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        Span<byte> folder = stackalloc byte[MaximumPathLength + RawFolderName.Length];
        var folderLength = ReadCookedAssetsFolder(folder[..MaximumPathLength]);
        if (folderLength <= 0)
        {
            error = Error.Create(ErrorCode.FileMissing, "The raw asset '{0}' isn't there: only a game that's built has its raw assets, not a published one."u8, path);
            return -1;
        }

        var cookedFolder = GetFolder(folder[..folderLength].TrimEnd("/\\"u8));
        var assetsFolder = GetFolder(cookedFolder.TrimEnd("/\\"u8));
        RawFolderName.CopyTo(folder[assetsFolder.Length..]);
        return JoinAssetPath(
            folder[..(assetsFolder.Length + RawFolderName.Length)],
            path,
            destination,
            out error);
    }

    private static int JoinAssetPath(
        ReadOnlySpan<byte> folder,
        ReadOnlySpan<byte> path,
        Span<byte> destination,
        out Error error)
    {
        error = default;
        if (!IsGamePathValid(path))
        {
            error = Error.Create(ErrorCode.NotParsed, "'{0}' isn't a path of an asset: it has to use / between its parts, without ., .., \\, : or a / at its start or end."u8, path);
            return -1;
        }

        var length = Join(folder, path, TargetPlatform.IsWindows, destination);
        if (length < 0)
        {
            error = Error.Create(ErrorCode.OutOfRange, "The path of the asset '{0}' is longer than {1} bytes."u8, path, MaximumPathLength);
        }

        return length;
    }

    internal static int ReadCookedAssetsFolder(Span<byte> destination)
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
        var folder = text[start..].TrimEnd(" \t\r\n"u8);
        folder.CopyTo(destination);
        return folder.IsEmpty ? -1 : folder.Length;
    }
}
