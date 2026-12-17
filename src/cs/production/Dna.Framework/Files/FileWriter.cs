// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct FileWriter
{
    private readonly nint _value;
    private readonly bool _isOpen;

    internal FileWriter(nint value)
    {
        _value = value;
        _isOpen = true;
    }

    public bool IsOpen => _isOpen;

    public Result Write(ReadOnlySpan<byte> bytes)
    {
        if (!_isOpen)
        {
            return new Error(ErrorCode.Destroyed, "A file was written to, but it isn't open."u8);
        }

        return Files.WriteOpened(_value, bytes) ? Result.Success : new Error(ErrorCode.FileUnwritable, "A file couldn't be written to."u8);
    }

    public void Close()
    {
        if (_isOpen)
        {
            Files.CloseOpened(_value);
        }
    }
}
