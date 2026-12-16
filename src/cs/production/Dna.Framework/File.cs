// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly partial struct File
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
        if (size is < 0 or > int.MaxValue)
        {
            file.Close();
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' is bigger than {1} bytes, or its size couldn't be read."u8, path, int.MaxValue);
        }

        if (size == 0)
        {
            file.Close();
            return Result.Success;
        }

        block = allocator.Allocate((int)size);
        if (block.IsEmpty)
        {
            file.Close();
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of the file '{1}'."u8, size, path);
        }

        var isRead = file.Read(block.Bytes);
        file.Close();
        if (!isRead)
        {
            allocator.Free(block);
            block = default;
            return Error.Create(ErrorCode.FileUnreadable, "The file '{0}' couldn't be read."u8, path);
        }

        return Result.Success;
    }

    public long GetSize()
    {
        if (!_isOpen)
        {
            return -1;
        }

        return OperatingSystem.IsWindows() ? GetSizeOnWindows(_value) : GetSizeOnUnix(_value);
    }

    public bool Read(Span<byte> destination)
    {
        return _isOpen && (OperatingSystem.IsWindows() ? ReadOnWindows(_value, destination) : ReadOnUnix(_value, destination));
    }

    public bool Write(ReadOnlySpan<byte> bytes)
    {
        return _isOpen && (OperatingSystem.IsWindows() ? WriteOnWindows(_value, bytes) : WriteOnUnix(_value, bytes));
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
