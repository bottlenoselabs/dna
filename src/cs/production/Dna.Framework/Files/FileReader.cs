// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct FileReader
{
    private readonly nint _value;
    private readonly bool _isOpen;

    internal FileReader(nint value)
    {
        _value = value;
        _isOpen = true;
    }

    public bool IsOpen => _isOpen;

    public Result<long> GetSize()
    {
        if (!_isOpen)
        {
            return new Error(ErrorCode.Destroyed, "A file's size was asked for, but it isn't open."u8);
        }

        var size = File.GetOpenedSize(_value);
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

        var length = File.ReadOpened(_value, destination, offset);
        if (length < 0)
        {
            return new Error(ErrorCode.FileUnreadable, "A file couldn't be read."u8);
        }

        return new Result<int>(length);
    }

    public void Close()
    {
        if (_isOpen)
        {
            File.CloseOpened(_value);
        }
    }
}
