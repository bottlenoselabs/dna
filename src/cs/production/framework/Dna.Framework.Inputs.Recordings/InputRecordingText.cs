// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputRecordingText
{
    public const int MostLineBytes = InputText.MaximumMatchLineLength > MostWidgetLineBytes ? InputText.MaximumMatchLineLength : MostWidgetLineBytes;

    private const int MostWidgetLineBytes = InputText.MaximumLineLength + InputRecording.MostNamesBytes;

    private long _frame;
    private Vector2 _mousePosition;

    public bool TryWriteNext(
        ref BytesReader entries,
        scoped Span<byte> line,
        out int length)
    {
        var entry = (InputRecordingEntry)entries.Read<byte>();
        length = WriteLine(entry, ref entries, line);
        return length >= 0 && !entries.IsPastEnd;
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
            case InputRecordingEntry.Widget:
                return WriteWidget(ref reader, line);
            case InputRecordingEntry.Host:
                return InputText.WriteHost(_frame, reader.Read<ushort>(), line);
            case InputRecordingEntry.Join:
                return InputText.WriteJoin(_frame, ReadAddress(ref reader), line);
            case InputRecordingEntry.Match:
                return InputText.WriteMatch(_frame, reader.Read(InputRecording.MatchBytes), line);
            case InputRecordingEntry.Packet:
                return WritePacket(ref reader, line);
            default:
                return -1;
        }
    }

    private int WriteWidget(ref BytesReader reader, scoped Span<byte> line)
    {
        var names = reader.Read((long)reader.ReadNumber());
        if (names.Length > InputRecording.MostNamesBytes)
        {
            return -1;
        }

        _mousePosition = InputText.UnknownMousePosition;
        return InputText.WriteWidget(_frame, names, line);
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
            InputEventType.GamepadButtonDown or InputEventType.GamepadButtonUp or InputEventType.GamepadStickMove or InputEventType.GamepadRemoved or InputEventType.GamepadAdded => ReadGamepadEvent(ref reader, inputEvent),
            _ => inputEvent with { MouseWheel = reader.Read<Vector2>() }
        };
    }

    private static InputEvent ReadGamepadEvent(ref BytesReader reader, in InputEvent inputEvent)
    {
        var gamepadEvent = inputEvent with { Gamepad = reader.Read<byte>() };
        switch (inputEvent.Type)
        {
            case InputEventType.GamepadRemoved or InputEventType.GamepadAdded:
                return gamepadEvent;
            case InputEventType.GamepadStickMove:
                var stick = (GamepadStick)reader.Read<byte>();
                return gamepadEvent with
                {
                    GamepadStick = stick,
                    StickPosition = reader.Read<Vector2>()
                };
            default:
                return gamepadEvent with { GamepadButton = (GamepadButton)reader.Read<byte>() };
        }
    }

    private static NetworkAddress ReadAddress(ref BytesReader reader)
    {
        var ip = reader.Read<uint>();
        return new NetworkAddress(ip, reader.Read<ushort>());
    }
}
