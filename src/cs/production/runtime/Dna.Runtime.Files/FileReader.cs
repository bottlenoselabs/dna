// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
[AllowCopy]
public readonly struct FileReader
{
    private readonly nint _value;
    private readonly long _partStart;
    private readonly long _partBytes;
    private readonly ErrorCode _openError;
    private readonly bool _isOpen;
    private readonly bool _isPart;
    private readonly bool _isInBundle;

    internal FileReader(nint value)
    {
        _value = value;
        _isOpen = true;
    }

    private FileReader(
        in FileReader file,
        long partStart,
        long partBytes)
    {
        _value = file._value;
        _partStart = partStart;
        _partBytes = partBytes;
        _isOpen = true;
        _isPart = true;
        _isInBundle = file._isInBundle;
    }

    private FileReader(int bundleNumber)
    {
        _value = bundleNumber;
        _isOpen = true;
        _isInBundle = true;
    }

    internal FileReader(ErrorCode openError)
    {
        _openError = openError;
    }

    public bool IsOpen => _isOpen;

    public Result<long> GetSize()
    {
        if (!_isOpen)
        {
            return NotOpen("A file's size was asked for, but it isn't open."u8);
        }

        if (_isPart)
        {
            return new Result<long>(_partBytes);
        }

        var size = Files.GetOpenedSize(_value);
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
            return NotOpen("A file was read, but it isn't open."u8);
        }

        if (offset < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "A file can't be read from before its start, at {0}."u8, offset);
        }

        if (_isPart)
        {
            var restBytes = Math.Max(_partBytes - offset, 0);
            destination = destination[..(int)Math.Min(destination.Length, restBytes)];
        }

        if (destination.IsEmpty)
        {
            return new Result<int>(0);
        }

        if (_isInBundle)
        {
            return Assets.ReadLoadedBundle((int)_value, destination, _partStart + offset);
        }

        var length = Files.ReadOpened(_value, destination, _partStart + offset);
        if (length < 0)
        {
            return new Error(ErrorCode.FileUnreadable, "A file couldn't be read."u8);
        }

        return new Result<int>(length);
    }

    public Result ReadAll(MemoryAllocator allocator, out MemoryBlock block)
    {
        block = default;
        var size = GetSize();
        if (size.IsError)
        {
            return size.Error;
        }

        if (size.Value > int.MaxValue)
        {
            return Error.Create(ErrorCode.FileUnreadable, "A file of {0} bytes is bigger than the {1} that can be read at once."u8, size.Value, int.MaxValue);
        }

        if (size.Value == 0)
        {
            return Result.Success;
        }

        block = allocator.Allocate((int)size.Value);
        if (block.IsEmpty)
        {
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of a file."u8, size.Value);
        }

        var read = Read(block.Bytes, 0);
        if (read.IsError || read.Value != block.Length)
        {
            allocator.Free(block);
            block = default;
            return new Error(ErrorCode.FileUnreadable, "A file couldn't be read to its end."u8);
        }

        return Result.Success;
    }

    public void Close()
    {
        if (_isOpen && !_isPart && !_isInBundle)
        {
            Files.CloseOpened(_value);
        }
    }

    internal static FileReader CreateInBundle(int bundleNumber)
    {
        return new FileReader(bundleNumber);
    }

    internal FileReader GetPart(long start, long sizeBytes)
    {
        return new FileReader(this, start, sizeBytes);
    }

    private Error NotOpen(ReadOnlySpan<byte> message)
    {
        return _openError == ErrorCode.None ? new Error(ErrorCode.Destroyed, message) : new Error(_openError, "A file was used, but it couldn't be opened."u8);
    }
}
