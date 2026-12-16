// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly partial struct File
{
    public const int MaximumPathLength = 1024;

    private const nint None = -1;

    private readonly nint _value;
    private readonly bool _isOpen;

    private File(nint value)
    {
        _value = value;
        _isOpen = true;
    }

    public bool IsOpen => _isOpen;

    public static Result<File> Create(ReadOnlySpan<byte> path)
    {
        if (!IsPathValid(path))
        {
            return Error.Create(ErrorCode.FileUnwritable, "A file's path has to be 1 to {0} bytes, without a 0 byte: '{1}'."u8, MaximumPathLength, path);
        }

        var value = OperatingSystem.IsWindows() ? CreateOnWindows(path) : CreateOnUnix(path);
        if (value == None)
        {
            return Error.Create(ErrorCode.FileUnwritable, "The file '{0}' couldn't be created."u8, path);
        }

        return new File(value);
    }

    public static Result<File> Open(ReadOnlySpan<byte> path)
    {
        if (!IsPathValid(path))
        {
            return Error.Create(ErrorCode.FileUnreadable, "A file's path has to be 1 to {0} bytes, without a 0 byte: '{1}'."u8, MaximumPathLength, path);
        }

        var value = OperatingSystem.IsWindows() ? OpenOnWindows(path) : OpenOnUnix(path);
        if (value == None)
        {
            return Error.Create(ErrorCode.FileMissing, "The file '{0}' couldn't be opened."u8, path);
        }

        return new File(value);
    }

    public static Result CreateFolder(ReadOnlySpan<byte> path)
    {
        if (!IsPathValid(path))
        {
            return Error.Create(ErrorCode.FileUnwritable, "A folder's path has to be 1 to {0} bytes, without a 0 byte: '{1}'."u8, MaximumPathLength, path);
        }

        var isThere = OperatingSystem.IsWindows() ? CreateFolderOnWindows(path) : CreateFolderOnUnix(path);
        if (!isThere)
        {
            return Error.Create(ErrorCode.FileUnwritable, "The folder '{0}' couldn't be created, and isn't there."u8, path);
        }

        return Result.Success;
    }

    public static Result<int> Read(ReadOnlySpan<byte> path, Span<byte> destination)
    {
        var opened = Open(path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var file = opened.Value;
        var read = file.Read(destination, 0);
        file.Close();
        return read.IsError ? read.Error : new Result<int>(read.Value);
    }

    public static Result ReadAll(
        ReadOnlySpan<byte> path,
        MemoryAllocator allocator,
        out MemoryBlock block)
    {
        block = default;
        var opened = Open(path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var file = opened.Value;
        var size = file.GetSize();
        if (size.IsError || size.Value > int.MaxValue)
        {
            file.Close();
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' is bigger than {1} bytes, or its size couldn't be read."u8, path, int.MaxValue);
        }

        if (size.Value == 0)
        {
            file.Close();
            return Result.Success;
        }

        block = allocator.Allocate((int)size.Value);
        if (block.IsEmpty)
        {
            file.Close();
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of the file '{1}'."u8, size.Value, path);
        }

        var read = file.Read(block.Bytes, 0);
        file.Close();
        if (read.IsError || read.Value != block.Length)
        {
            allocator.Free(block);
            block = default;
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' couldn't be read."u8, path);
        }

        return Result.Success;
    }

    public Result<long> GetSize()
    {
        if (!_isOpen)
        {
            return new Error(ErrorCode.Destroyed, "A file's size was asked for, but it isn't open."u8);
        }

        var size = OperatingSystem.IsWindows() ? GetSizeOnWindows(_value) : GetSizeOnUnix(_value);
        if (size < 0)
        {
            return new Error(ErrorCode.FileUnreadable, "A file's size couldn't be read."u8);
        }

        return new Result<long>(size);
    }

    public Result<int> Read(Span<byte> destination, long offset)
    {
        if (!_isOpen)
        {
            return new Error(ErrorCode.Destroyed, "A file was read, but it isn't open."u8);
        }

        if (offset < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "A file can't be read from before its start, at {0}."u8, offset);
        }

        var length = OperatingSystem.IsWindows() ? ReadOnWindows(_value, destination, offset) : ReadOnUnix(_value, destination, offset);
        if (length < 0)
        {
            return new Error(ErrorCode.FileUnreadable, "A file couldn't be read."u8);
        }

        return new Result<int>(length);
    }

    public Result Write(ReadOnlySpan<byte> bytes)
    {
        if (!_isOpen)
        {
            return new Error(ErrorCode.Destroyed, "A file was written to, but it isn't open."u8);
        }

        var isWritten = OperatingSystem.IsWindows() ? WriteOnWindows(_value, bytes) : WriteOnUnix(_value, bytes);
        return isWritten ? Result.Success : new Error(ErrorCode.FileUnwritable, "A file couldn't be written to."u8);
    }

    public void Close()
    {
        if (!_isOpen)
        {
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            CloseOnWindows(_value);
        }
        else
        {
            CloseOnUnix(_value);
        }
    }

    private static bool IsPathValid(ReadOnlySpan<byte> path)
    {
        return !path.IsEmpty && path.Length <= MaximumPathLength && !path.Contains((byte)0);
    }
}
