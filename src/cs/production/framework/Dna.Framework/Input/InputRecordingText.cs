// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputRecordingText
{
    private long _frame;
    private Vector2 _mousePosition;

    public bool TryWrite(ReadOnlySpan<byte> entries, ArrayDynamic<byte> text)
    {
        Span<byte> line = stackalloc byte[InputText.MaximumMatchLineLength];
        var reader = new BytesReader(entries);
        while (!reader.Rest.IsEmpty)
        {
            var entry = (InputRecordingEntry)reader.Read<byte>();
            if (entry == InputRecordingEntry.Widget)
            {
                AddWidget(ref reader, text);
            }
            else
            {
                var length = WriteLine(entry, ref reader, line);
                if (length < 0 || reader.IsPastEnd)
                {
                    return false;
                }

                _ = text.AddRange(line[..length]);
            }

            if (reader.IsPastEnd)
            {
                return false;
            }
        }

        return true;
    }

    private void AddWidget(ref BytesReader reader, ArrayDynamic<byte> text)
    {
        Span<byte> start = stackalloc byte[InputText.MaximumLineLength];
        var names = reader.Read((long)reader.ReadNumber());
        _ = text.AddRange(start[..InputText.WriteWidgetStart(_frame, start)]);
        _ = text.AddRange(names);
        _ = text.Add((byte)'\n');
        _mousePosition = InputText.UnknownMousePosition;
    }

    private int WriteLine(
        InputRecordingEntry entry,
        ref BytesReader reader,
        scoped Span<byte> line)
    {
        switch (entry)
        {
            case InputRecordingEntry.NextFrame:
                _frame++;
                return 0;
            case InputRecordingEntry.LaterFrame:
                _frame += (long)reader.ReadNumber();
                return 0;
            case InputRecordingEntry.Time:
                return InputText.WriteTime(_frame, TimeSpan.FromTicks((long)reader.ReadNumber()), line);
            case InputRecordingEntry.Size:
                var width = (int)reader.ReadNumber();
                return InputText.WriteSize(
                    _frame,
                    width,
                    (int)reader.ReadNumber(),
                    line);
            case InputRecordingEntry.State:
                return InputText.WriteState(_frame, reader.Read<ulong>(), line);
            case InputRecordingEntry.Event:
                return InputText.WriteEvent(
                    _frame,
                    ReadEvent(ref reader),
                    ref _mousePosition,
                    line);
            case InputRecordingEntry.Host:
                return InputText.WriteHost(_frame, reader.Read<ushort>(), line);
            case InputRecordingEntry.Join:
                return InputText.WriteJoin(_frame, ReadAddress(ref reader), line);
            case InputRecordingEntry.Match:
                return InputText.WriteMatch(_frame, reader.Read(MultiplayerRecording.MatchBytes), line);
            case InputRecordingEntry.Packet:
                return WritePacket(ref reader, line);
            default:
                return -1;
        }
    }

    private readonly int WritePacket(ref BytesReader reader, scoped Span<byte> line)
    {
        var from = ReadAddress(ref reader);
        var packet = reader.Read((long)reader.ReadNumber());
        return packet.Length > UdpSocket.MostPacketBytes
            ? -1
            : InputText.WritePacket(
                _frame,
                from,
                packet,
                line);
    }

    private readonly InputEvent ReadEvent(ref BytesReader reader)
    {
        var type = (InputEventType)reader.Read<byte>();
        var hasPosition = reader.Read<byte>() != 0;
        var inputEvent = new InputEvent
        {
            Type = type,
            MousePosition = hasPosition ? reader.Read<Vector2>() : _mousePosition
        };
        return type switch
        {
            InputEventType.KeyDown or InputEventType.KeyRepeat or InputEventType.KeyUp => inputEvent with { Key = (Key)reader.Read<byte>() },
            InputEventType.MouseButtonDown or InputEventType.MouseButtonUp => inputEvent with { MouseButton = (MouseButton)reader.Read<byte>() },
            InputEventType.MouseMove => inputEvent with { MouseMovement = reader.Read<Vector2>() },
            InputEventType.Text => inputEvent with { Character = (int)reader.ReadNumber() },
            InputEventType.TextCommand => inputEvent with { TextCommand = (InputTextCommand)reader.Read<byte>() },
            _ => inputEvent with { MouseWheel = reader.Read<Vector2>() }
        };
    }

    private static NetworkAddress ReadAddress(ref BytesReader reader)
    {
        var ip = reader.Read<uint>();
        return new NetworkAddress(ip, reader.Read<ushort>());
    }
}
