// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal ref struct WorldCopyReader
{
    private ReadOnlySpan<byte> _bytes;

    public WorldCopyReader(ReadOnlySpan<byte> bytes)
    {
        _bytes = bytes;
    }

    public ReadOnlySpan<byte> Read(int length)
    {
        var read = _bytes[..length];
        _bytes = _bytes[length..];
        return read;
    }

    public T Read<T>()
        where T : unmanaged
    {
        unsafe
        {
            return MemoryMarshal.Read<T>(Read(sizeof(T)));
        }
    }
}
