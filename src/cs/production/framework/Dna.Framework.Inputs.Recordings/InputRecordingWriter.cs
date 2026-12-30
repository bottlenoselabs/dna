// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal ref struct InputRecordingWriter
{
    private readonly Span<byte> _bytes;

    public InputRecordingWriter(Span<byte> bytes, InputRecordingEntry entry)
    {
        _bytes = bytes;
        _bytes[0] = (byte)entry;
        Length = 1;
    }

    public int Length { get; private set; }

    public void Write<T>(T value)
        where T : unmanaged
    {
        unsafe
        {
            MemoryMarshal.Write(_bytes[Length..], in value);
            Length += sizeof(T);
        }
    }

    public void Write(ReadOnlySpan<byte> bytes)
    {
        bytes.CopyTo(_bytes[Length..]);
        Length += bytes.Length;
    }

    public void WriteNumber(ulong number)
    {
        while (number >= 0x80)
        {
            Write((byte)(number | 0x80));
            number >>= 7;
        }

        Write((byte)number);
    }
}
