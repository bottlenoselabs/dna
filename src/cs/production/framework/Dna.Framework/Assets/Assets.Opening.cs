// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Assets
{
    public static AssetReader Open(ReadOnlySpan<byte> path)
    {
        var opened = OpenWithoutLog(path);
        if (opened.IsError)
        {
            Log.Error("{0}"u8, opened.Error);
            return new AssetReader(new FileReader(opened.Error.Code));
        }

        return opened.Value;
    }

    public static bool Exists(ReadOnlySpan<byte> path)
    {
        var opened = OpenWithoutLog(path);
        if (opened.IsError)
        {
            return false;
        }

        opened.Value.Close();
        return true;
    }

    public static FileReader OpenRaw(ReadOnlySpan<byte> path)
    {
        Span<byte> systemPath = stackalloc byte[Files.MaximumPathLength];
        var length = WriteRawAssetsPath(path, systemPath, out var error);
        var opened = length < 0 ? new Result<FileReader>(error) : OpenFile(systemPath[..length], path);
        if (opened.IsError)
        {
            Log.Error("{0}"u8, opened.Error);
            return new FileReader(opened.Error.Code);
        }

        return opened.Value;
    }

    public static Result ReplaceRaw(ReadOnlySpan<byte> path, ReadOnlySpan<byte> bytes)
    {
        Span<byte> systemPath = stackalloc byte[Files.MaximumPathLength];
        var length = WriteRawAssetsPath(path, systemPath, out var error);
        if (length < 0)
        {
            return Result.FromError(error);
        }

        var replaced = Files.Replace(FileFolder.System, systemPath[..length], bytes);
        return replaced.IsError && replaced.Error.Code == ErrorCode.FileUnwritable
            ? Error.Create(ErrorCode.FileUnwritable, "The file '{0}' couldn't be replaced."u8, path)
            : replaced;
    }

    internal static Result<AssetReader> OpenWithoutLog(ReadOnlySpan<byte> path)
    {
        if (TryOpenFromBundle(path, out var asset))
        {
            return asset.IsError ? asset.Error : asset.Value;
        }

        Span<byte> systemPath = stackalloc byte[Files.MaximumPathLength];
        var length = WriteAssetsPath(path, systemPath, out var error);
        if (length < 0)
        {
            return new Result<AssetReader>(error);
        }

        var file = OpenFile(systemPath[..length], path);
        return file.IsError ? file.Error : new AssetReader(file.Value);
    }

    private static Result<FileReader> OpenFile(ReadOnlySpan<byte> systemPath, ReadOnlySpan<byte> path)
    {
        var opened = Files.OpenWithoutLog(FileFolder.System, systemPath);
        return opened.IsError
            ? Error.Create(ErrorCode.FileMissing, "The file '{0}' couldn't be opened."u8, path)
            : opened.Value;
    }
}
