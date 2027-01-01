// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal ref struct BytesReader
{
    private ReadOnlySpan<byte> _bytes;

    public BytesReader(ReadOnlySpan<byte> bytes)
    {
        _bytes = bytes;
    }

    public bool IsPastEnd { get; private set; }

    public readonly ReadOnlySpan<byte> Rest => _bytes;

    public ReadOnlySpan<byte> Read(long length)
    {
        if (length < 0 || length > _bytes.Length)
        {
            IsPastEnd = true;
            _bytes = default;
            return default;
        }

        var read = _bytes[..(int)length];
        _bytes = _bytes[(int)length..];
        return read;
    }

    public ulong ReadNumber()
    {
        var number = 0ul;
        for (var shift = 0; shift < 64; shift += 7)
        {
            var part = Read<byte>();
            number |= (ulong)(part & 0x7F) << shift;
            if (part < 0x80)
            {
                return IsPastEnd ? 0 : number;
            }
        }

        IsPastEnd = true;
        return 0;
    }

    public T Read<T>()
        where T : unmanaged
    {
        unsafe
        {
            var read = Read(sizeof(T));
            return IsPastEnd ? default : MemoryMarshal.Read<T>(read);
        }
    }
}
