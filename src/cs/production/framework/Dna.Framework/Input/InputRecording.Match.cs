// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct InputRecording
{
    private readonly long MatchFrame => Math.Max(_frame, 1);

    public bool WriteHost(ushort port)
    {
        if (!MakeRoom())
        {
            return false;
        }

        _length += InputText.WriteHost(MatchFrame, port, _buffer.Bytes[_length..]);
        return true;
    }

    public bool WriteJoin(NetworkAddress host)
    {
        if (!MakeRoom())
        {
            return false;
        }

        _length += InputText.WriteJoin(MatchFrame, host, _buffer.Bytes[_length..]);
        return true;
    }

    public bool WriteMatch(ReadOnlySpan<byte> bytes)
    {
        if (!MakeRoom())
        {
            return false;
        }

        _length += InputText.WriteMatch(MatchFrame, bytes, _buffer.Bytes[_length..]);
        return true;
    }

    public bool WritePacket(NetworkAddress from, ReadOnlySpan<byte> packet)
    {
        if (!MakeRoom())
        {
            return false;
        }

        _length += InputText.WritePacket(
            MatchFrame,
            from,
            packet,
            _buffer.Bytes[_length..]);
        return true;
    }

    private bool MakeRoom()
    {
        return BufferLength - _length >= InputText.MaximumMatchLineLength + InputText.MaximumLineLength || Flush();
    }
}
