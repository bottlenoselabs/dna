// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Files
{
    public const int MaximumPathLength = 1024;

    private const nint None = -1;

    public static FileWriter Create(FileFolder folder, ReadOnlySpan<byte> path)
    {
        var created = CreateWithoutLog(folder, path);
        if (created.IsError)
        {
            Log.Error("{0}"u8, created.Error);
            return new FileWriter(created.Error.Code);
        }

        return created.Value;
    }

    public static FileReader Open(FileFolder folder, ReadOnlySpan<byte> path)
    {
        var opened = OpenWithoutLog(folder, path);
        if (opened.IsError)
        {
            Log.Error("{0}"u8, opened.Error);
            return new FileReader(opened.Error.Code);
        }

        return opened.Value;
    }

    internal static Result<FileWriter> CreateWithoutLog(FileFolder folder, ReadOnlySpan<byte> path)
    {
        Span<byte> systemPath = stackalloc byte[MaximumPathLength];
        var length = WritePath(
            folder,
            path,
            ErrorCode.FileUnwritable,
            systemPath,
            out var error);
        if (length < 0)
        {
            return new Result<FileWriter>(error);
        }

        var value = OperatingSystem.IsWindows() ? CreateOnWindows(systemPath[..length]) : CreateOnUnix(systemPath[..length]);
        if (value == None)
        {
            return Error.Create(ErrorCode.FileUnwritable, "The file '{0}' couldn't be created."u8, path);
        }

        return new FileWriter(value);
    }

    internal static Result<FileReader> OpenWithoutLog(FileFolder folder, ReadOnlySpan<byte> path)
    {
        Span<byte> systemPath = stackalloc byte[MaximumPathLength];
        var length = WritePath(
            folder,
            path,
            ErrorCode.FileUnreadable,
            systemPath,
            out var error);
        if (length < 0)
        {
            return new Result<FileReader>(error);
        }

        var value = OperatingSystem.IsWindows() ? OpenOnWindows(systemPath[..length]) : OpenOnUnix(systemPath[..length]);
        if (value == None)
        {
            return Error.Create(ErrorCode.FileMissing, "The file '{0}' couldn't be opened."u8, path);
        }

        return new FileReader(value);
    }

    public static Result CreateFolder(FileFolder folder, ReadOnlySpan<byte> path)
    {
        Span<byte> systemPath = stackalloc byte[MaximumPathLength];
        var length = WritePath(
            folder,
            path,
            ErrorCode.FileUnwritable,
            systemPath,
            out var error);
        if (length < 0)
        {
            return Result.FromError(error);
        }

        var isThere = OperatingSystem.IsWindows() ? CreateFolderOnWindows(systemPath[..length]) : CreateFolderOnUnix(systemPath[..length]);
        if (!isThere)
        {
            return Error.Create(ErrorCode.FileUnwritable, "The folder '{0}' couldn't be created, and isn't there."u8, path);
        }

        return Result.Success;
    }

    internal static long GetOpenedSize(nint file)
    {
        return OperatingSystem.IsWindows() ? GetSizeOnWindows(file) : GetSizeOnUnix(file);
    }

    internal static int ReadOpened(
        nint file,
        Span<byte> destination,
        long offset)
    {
        return OperatingSystem.IsWindows() ? ReadOnWindows(file, destination, offset) : ReadOnUnix(file, destination, offset);
    }

    internal static bool WriteOpened(nint file, ReadOnlySpan<byte> bytes)
    {
        return OperatingSystem.IsWindows() ? WriteOnWindows(file, bytes) : WriteOnUnix(file, bytes);
    }

    internal static void CloseOpened(nint file)
    {
        if (OperatingSystem.IsWindows())
        {
            CloseOnWindows(file);
        }
        else
        {
            CloseOnUnix(file);
        }
    }

    private static int WritePath(
        FileFolder folder,
        ReadOnlySpan<byte> path,
        ErrorCode invalidCode,
        Span<byte> destination,
        out Error error)
    {
        if (folder == FileFolder.Game)
        {
            return WriteGamePath(path, destination, out error);
        }

        if (folder == FileFolder.Assets)
        {
            return WriteAssetsPath(path, destination, out error);
        }

        error = default;
        if (folder != FileFolder.System)
        {
            error = Error.Create(ErrorCode.OutOfRange, "There's no file folder {0}."u8, (int)folder);
            return -1;
        }

        if (path.IsEmpty || path.Length > MaximumPathLength || path.Contains((byte)0))
        {
            error = Error.Create(invalidCode, "A file's path has to be 1 to {0} bytes, without a 0 byte: '{1}'."u8, MaximumPathLength, path);
            return -1;
        }

        path.CopyTo(destination);
        return path.Length;
    }
}
