// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Files
{
    public const nint None = -1;
    public const int MaximumPathLength = 1024;

    public static Result Create(ReadOnlySpan<byte> path, out nint file)
    {
        file = None;
        if (!IsPathValid(path))
        {
            return Error.Create(ErrorCode.FileUnwritable, "A file's path has to be 1 to {0} bytes, without a 0 byte: '{1}'."u8, MaximumPathLength, path);
        }

        file = OperatingSystem.IsWindows() ? CreateOnWindows(path) : CreateOnUnix(path);
        if (file == None)
        {
            return Error.Create(ErrorCode.FileUnwritable, "The file '{0}' couldn't be created."u8, path);
        }

        return Result.Success;
    }

    public static bool Write(nint file, ReadOnlySpan<byte> bytes)
    {
        return OperatingSystem.IsWindows() ? WriteOnWindows(file, bytes) : WriteOnUnix(file, bytes);
    }

    public static void Close(nint file)
    {
        if (file == None)
        {
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            CloseOnWindows(file);
        }
        else
        {
            CloseOnUnix(file);
        }
    }

    public static Result ReadAll(
        ReadOnlySpan<byte> path,
        MemoryAllocator allocator,
        out MemoryBlock block)
    {
        block = default;
        if (!IsPathValid(path))
        {
            return Error.Create(ErrorCode.FileUnreadable, "A file's path has to be 1 to {0} bytes, without a 0 byte: '{1}'."u8, MaximumPathLength, path);
        }

        var file = OperatingSystem.IsWindows() ? OpenOnWindows(path) : OpenOnUnix(path);
        if (file == None)
        {
            return Error.Create(ErrorCode.FileMissing, "The file '{0}' couldn't be opened."u8, path);
        }

        var size = OperatingSystem.IsWindows() ? GetSizeOnWindows(file) : GetSizeOnUnix(file);
        if (size is < 0 or > int.MaxValue)
        {
            Close(file);
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' is bigger than {1} bytes, or its size couldn't be read."u8, path, int.MaxValue);
        }

        if (size == 0)
        {
            Close(file);
            return Result.Success;
        }

        block = allocator.Allocate((int)size);
        if (block.IsEmpty)
        {
            Close(file);
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of the file '{1}'."u8, size, path);
        }

        var isRead = OperatingSystem.IsWindows() ? ReadOnWindows(file, block.Bytes) : ReadOnUnix(file, block.Bytes);
        Close(file);
        if (!isRead)
        {
            allocator.Free(block);
            block = default;
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' couldn't be read."u8, path);
        }

        return Result.Success;
    }

    private static bool IsPathValid(ReadOnlySpan<byte> path)
    {
        return !path.IsEmpty && path.Length <= MaximumPathLength && !path.Contains((byte)0);
    }
}
