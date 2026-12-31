// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal ref struct PngBits
{
    private readonly Span<byte> _destination;
    private ulong _waiting;
    private int _waitingCount;
    private int _length;

    public PngBits(Span<byte> destination)
    {
        _destination = destination;
    }

    public void Write(PngCode code)
    {
        _waiting |= (ulong)code.Bits << _waitingCount;
        _waitingCount += code.Count;
        if (_waitingCount >= 32)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(_destination[_length..], (uint)_waiting);
            _length += sizeof(uint);
            _waiting >>= 32;
            _waitingCount -= 32;
        }
    }

    public int Finish()
    {
        while (_waitingCount > 0)
        {
            _destination[_length++] = (byte)_waiting;
            _waiting >>= 8;
            _waitingCount -= 8;
        }

        return _length;
    }
}
