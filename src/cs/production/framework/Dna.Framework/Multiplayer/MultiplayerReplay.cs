// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerReplay
{
    private MemoryBlock _text;
    private long _frame;
    private int _position;

    public bool IsAlive { get; private set; }

    public static MultiplayerReplay Create(MemoryBlock text)
    {
        return new MultiplayerReplay
        {
            _text = text,
            _frame = 1,
            IsAlive = true
        };
    }

    public void BeginFrame(long frame)
    {
        _frame = frame;
    }

    public readonly bool TryGetHostPort(out ushort port)
    {
        port = 0;
        var position = 0;
        return TryTakeLine(InputText.HostName, ref position, out var text) && InputText.ReadHost(text, out port);
    }

    public readonly bool TryGetHostToJoin(out NetworkAddress host)
    {
        host = default;
        var position = 0;
        return TryTakeLine(InputText.JoinName, ref position, out var text) && InputText.ReadJoin(text, out host);
    }

    public bool TryReadMatch(Span<byte> destination)
    {
        return TryTakeLine(InputText.MatchName, ref _position, out var text) && InputText.ReadMatch(text, destination);
    }

    public bool TryReadPacket(
        Span<byte> destination,
        out NetworkAddress from,
        out int packetBytes)
    {
        from = default;
        packetBytes = 0;
        return TryTakeLine(InputText.PacketName, ref _position, out var text) && InputText.ReadPacket(text, destination, out from, out packetBytes);
    }

    private readonly bool TryTakeLine(
        ReadOnlySpan<byte> name,
        ref int position,
        out ReadOnlySpan<byte> text)
    {
        text = default;
        var bytes = _text.Bytes;
        while (position < bytes.Length)
        {
            var line = InputReplay.GetLine(bytes, position, out var next);
            var rest = InputText.SplitLine(line, out var frame, out var lineName);
            if (frame > _frame)
            {
                return false;
            }

            if (frame == _frame && lineName.SequenceEqual(name))
            {
                text = rest;
                position = next;
                return true;
            }

            if (frame == _frame && name.SequenceEqual(InputText.PacketName) && lineName.SequenceEqual(InputText.MatchName))
            {
                return false;
            }

            position = next;
        }

        return false;
    }
}
