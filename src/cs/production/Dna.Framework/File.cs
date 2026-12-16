// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class File
{
    public const int MaximumPathLength = 1024;

    private const nint None = -1;

    public static Result<FileWriter> Create(FileFolder folder, ReadOnlySpan<byte> path)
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

    public static Result<FileReader> Open(FileFolder folder, ReadOnlySpan<byte> path)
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

    public static Result<int> Read(
        FileFolder folder,
        ReadOnlySpan<byte> path,
        Span<byte> destination)
    {
        var opened = Open(folder, path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var reader = opened.Value;
        var read = reader.Read(destination, 0);
        reader.Close();
        return read.IsError ? read.Error : new Result<int>(read.Value);
    }

    public static Result ReadAll(
        FileFolder folder,
        ReadOnlySpan<byte> path,
        MemoryAllocator allocator,
        out MemoryBlock block)
    {
        block = default;
        var opened = Open(folder, path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var reader = opened.Value;
        var size = reader.GetSize();
        if (size.IsError || size.Value > int.MaxValue)
        {
            reader.Close();
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' is bigger than {1} bytes, or its size couldn't be read."u8, path, int.MaxValue);
        }

        if (size.Value == 0)
        {
            reader.Close();
            return Result.Success;
        }

        block = allocator.Allocate((int)size.Value);
        if (block.IsEmpty)
        {
            reader.Close();
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of the file '{1}'."u8, size.Value, path);
        }

        var read = reader.Read(block.Bytes, 0);
        reader.Close();
        if (read.IsError || read.Value != block.Length)
        {
            allocator.Free(block);
            block = default;
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' couldn't be read."u8, path);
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
