// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static partial class Files
{
    public const int MaximumPathLength = 1024;

    private const nint None = -1;

    private static ReadOnlySpan<byte> WritingExtension => ".writing"u8;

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

    public static Result Replace(
        FileFolder folder,
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> bytes)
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

        Span<byte> writingPath = stackalloc byte[MaximumPathLength];
        var writingLength = length + WritingExtension.Length;
        if (writingLength > MaximumPathLength)
        {
            return Error.Create(ErrorCode.OutOfRange, "The path of the file '{0}' is too long to replace it."u8, path);
        }

        if (folder == FileFolder.PlayerData)
        {
            CreateDirectoryOf(systemPath[..length]);
        }

        systemPath[..length].CopyTo(writingPath);
        WritingExtension.CopyTo(writingPath[length..]);
        var created = CreateWithoutLog(FileFolder.System, writingPath[..writingLength]);
        if (created.IsError)
        {
            return created.Error;
        }

        var isWritten = !created.Value.Write(bytes).IsError && created.Value.Flush();
        created.Value.Close();
        if (isWritten && Move(writingPath[..writingLength], systemPath[..length]))
        {
            return Result.Success;
        }

        _ = Delete(writingPath[..writingLength]);
        return Error.Create(ErrorCode.FileUnwritable, "The file '{0}' couldn't be replaced."u8, path);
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

    public static bool Exists(FileFolder folder, ReadOnlySpan<byte> path)
    {
        var opened = OpenWithoutLog(folder, path);
        if (opened.IsError)
        {
            return false;
        }

        opened.Value.Close();
        return true;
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

        if (folder == FileFolder.PlayerData)
        {
            CreateDirectoryOf(systemPath[..length]);
        }

        var value = None;
        if (TargetPlatform.IsWindows)
        {
            value = CreateOnWindows(systemPath[..length]);
        }
        else if (TargetPlatform.IsUnix)
        {
            value = CreateOnUnix(systemPath[..length]);
        }
        else if (TargetPlatform.IsBrowser)
        {
            value = CreateInBrowser(systemPath[..length]);
        }

        if (value == None)
        {
            return Error.Create(ErrorCode.FileUnwritable, "The file '{0}' couldn't be created."u8, path);
        }

        return new FileWriter(value);
    }

    internal static Result<FileReader> OpenWithoutLog(FileFolder folder, ReadOnlySpan<byte> path)
    {
        if (folder == FileFolder.Assets && Assets.TryOpenFromBundle(path, out var asset))
        {
            return asset.IsError ? asset.Error : asset.Value;
        }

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

        var value = None;
        if (TargetPlatform.IsWindows)
        {
            value = OpenOnWindows(systemPath[..length]);
        }
        else if (TargetPlatform.IsUnix)
        {
            value = OpenOnUnix(systemPath[..length]);
        }
        else if (TargetPlatform.IsBrowser)
        {
            value = OpenInBrowser(systemPath[..length]);
        }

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

        if (folder == FileFolder.PlayerData)
        {
            CreateDirectoryOf(systemPath[..length]);
        }

        if (!CreateDirectory(systemPath[..length]))
        {
            return Error.Create(ErrorCode.FileUnwritable, "The folder '{0}' couldn't be created, and isn't there."u8, path);
        }

        return Result.Success;
    }

    private static bool CreateDirectory(ReadOnlySpan<byte> systemPath)
    {
        if (TargetPlatform.IsWindows)
        {
            return CreateDirectoryOnWindows(systemPath);
        }

        if (TargetPlatform.IsUnix)
        {
            return CreateDirectoryOnUnix(systemPath);
        }

        return TargetPlatform.IsBrowser && CreateDirectoryInBrowser(systemPath);
    }

    internal static void OpenNames(
        FileFolder folder,
        ReadOnlySpan<byte> path,
        out DirectoryNames names)
    {
        Span<byte> systemPath = stackalloc byte[MaximumPathLength];
        var length = WritePath(
            folder,
            path,
            ErrorCode.FileUnreadable,
            systemPath,
            out _);
        names = default;
        if (length >= 0)
        {
            DirectoryNames.Open(systemPath[..length], out names);
        }
    }

    internal static bool Delete(FileFolder folder, ReadOnlySpan<byte> path)
    {
        Span<byte> systemPath = stackalloc byte[MaximumPathLength];
        var length = WritePath(
            folder,
            path,
            ErrorCode.FileUnwritable,
            systemPath,
            out _);
        return length >= 0 && Delete(systemPath[..length]);
    }

    internal static bool DeleteEmptyFolder(FileFolder folder, ReadOnlySpan<byte> path)
    {
        Span<byte> systemPath = stackalloc byte[MaximumPathLength];
        var length = WritePath(
            folder,
            path,
            ErrorCode.FileUnwritable,
            systemPath,
            out _);
        if (length < 0)
        {
            return false;
        }

        if (TargetPlatform.IsWindows)
        {
            return DeleteDirectoryOnWindows(systemPath[..length]);
        }

        return TargetPlatform.IsUnix && DeleteDirectoryOnUnix(systemPath[..length]);
    }

    internal static bool IsDirectory(ReadOnlySpan<byte> systemPath)
    {
        if (TargetPlatform.IsWindows)
        {
            return IsDirectoryOnWindows(systemPath);
        }

        return TargetPlatform.IsUnix && IsDirectoryOnUnix(systemPath);
    }

    internal static long GetOpenedSize(nint file)
    {
        if (TargetPlatform.IsWindows)
        {
            return GetSizeOnWindows(file);
        }

        if (TargetPlatform.IsUnix)
        {
            return GetSizeOnUnix(file);
        }

        return TargetPlatform.IsBrowser ? GetSizeInBrowser(file) : -1;
    }

    internal static int ReadOpened(
        nint file,
        Span<byte> destination,
        long offset)
    {
        if (TargetPlatform.IsWindows)
        {
            return ReadOnWindows(file, destination, offset);
        }

        if (TargetPlatform.IsUnix)
        {
            return ReadOnUnix(file, destination, offset);
        }

        return TargetPlatform.IsBrowser ? ReadInBrowser(file, destination, offset) : -1;
    }

    internal static bool WriteOpened(nint file, ReadOnlySpan<byte> bytes)
    {
        if (TargetPlatform.IsWindows)
        {
            return WriteOnWindows(file, bytes);
        }

        if (TargetPlatform.IsUnix)
        {
            return WriteOnUnix(file, bytes);
        }

        return TargetPlatform.IsBrowser && WriteInBrowser(file, bytes);
    }

    internal static bool FlushOpened(nint file)
    {
        if (TargetPlatform.IsWindows)
        {
            return FlushOnWindows(file);
        }

        if (TargetPlatform.IsUnix)
        {
            return FlushOnUnix(file);
        }

        return TargetPlatform.IsBrowser && FlushInBrowser(file);
    }

    internal static void CloseOpened(nint file)
    {
        if (TargetPlatform.IsWindows)
        {
            CloseOnWindows(file);
        }
        else if (TargetPlatform.IsUnix)
        {
            CloseOnUnix(file);
        }
        else if (TargetPlatform.IsBrowser)
        {
            CloseInBrowser(file);
        }
    }

    private static bool Move(ReadOnlySpan<byte> systemPath, ReadOnlySpan<byte> newSystemPath)
    {
        if (TargetPlatform.IsWindows)
        {
            return MoveOnWindows(systemPath, newSystemPath);
        }

        if (TargetPlatform.IsUnix)
        {
            return MoveOnUnix(systemPath, newSystemPath);
        }

        return TargetPlatform.IsBrowser && MoveInBrowser(systemPath, newSystemPath);
    }

    private static bool Delete(ReadOnlySpan<byte> systemPath)
    {
        if (TargetPlatform.IsWindows)
        {
            return DeleteOnWindows(systemPath);
        }

        if (TargetPlatform.IsUnix)
        {
            return DeleteOnUnix(systemPath);
        }

        return TargetPlatform.IsBrowser && DeleteInBrowser(systemPath);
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

        if (folder == FileFolder.RawAssets)
        {
            return WriteRawAssetsPath(path, destination, out error);
        }

        if (folder == FileFolder.PlayerData)
        {
            return WritePlayerDataPath(path, destination, out error);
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
