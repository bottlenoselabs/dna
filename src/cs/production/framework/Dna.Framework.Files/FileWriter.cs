// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct FileWriter
{
    private readonly nint _value;
    private readonly ErrorCode _createError;
    private readonly bool _isOpen;

    internal FileWriter(nint value)
    {
        _value = value;
        _isOpen = true;
    }

    internal FileWriter(ErrorCode createError)
    {
        _createError = createError;
    }

    public bool IsOpen => _isOpen;

    internal nint Value => _value;

    public Result Write(ReadOnlySpan<byte> bytes)
    {
        if (!_isOpen)
        {
            return _createError == ErrorCode.None ? new Error(ErrorCode.Destroyed, "A file was written to, but it isn't open."u8) : new Error(_createError, "A file was written to, but it couldn't be created."u8);
        }

        return Files.WriteOpened(_value, bytes) ? Result.Success : new Error(ErrorCode.FileUnwritable, "A file couldn't be written to."u8);
    }

    internal bool Flush()
    {
        return _isOpen && Files.FlushOpened(_value);
    }

    public void Close()
    {
        if (_isOpen)
        {
            Files.CloseOpened(_value);
        }
    }
}
