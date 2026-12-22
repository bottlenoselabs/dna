// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class InputText
{
    public const int MaximumLineLength = 160;

    private static ReadOnlySpan<byte> TypeNames => "None KeyDown KeyRepeat KeyUp MouseButtonDown MouseButtonUp MouseMove MouseWheel Text TextCommand FocusLost"u8;

    private static ReadOnlySpan<byte> MouseButtonNames => "None Left Right Middle Back Forward"u8;

    private static ReadOnlySpan<byte> TextCommandNames => "None SelectAll Copy Cut"u8;

    private static ReadOnlySpan<byte> KeyNames => "None A B C D E F G H I J K L M N O P Q R S T U V W X Y Z Digit0 Digit1 Digit2 Digit3 Digit4 Digit5 Digit6 Digit7 Digit8 Digit9 F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 Escape Tab CapsLock Space Enter Backspace Insert Delete Home End PageUp PageDown LeftArrow RightArrow UpArrow DownArrow Minus Equal LeftBracket RightBracket Backslash Semicolon Apostrophe Grave Comma Period Slash IsoBackslash LeftShift RightShift LeftControl RightControl LeftAlt RightAlt LeftSuper RightSuper Keypad0 Keypad1 Keypad2 Keypad3 Keypad4 Keypad5 Keypad6 Keypad7 Keypad8 Keypad9 KeypadDecimal KeypadAdd KeypadSubtract KeypadMultiply KeypadDivide KeypadEnter KeypadEqual NumLock Menu"u8;

    private static ReadOnlySpan<byte> TimeName => "Time"u8;

    private static ReadOnlySpan<byte> StateName => "State"u8;

    private static ReadOnlySpan<byte> MouseMoveToName => "MouseMoveTo"u8;

    public static ReadOnlySpan<byte> GetName(InputEventType type)
    {
        return GetWord(TypeNames, (int)type);
    }

    public static ReadOnlySpan<byte> GetName(MouseButton button)
    {
        return GetWord(MouseButtonNames, (int)button);
    }

    public static ReadOnlySpan<byte> GetName(InputTextCommand command)
    {
        return GetWord(TextCommandNames, (int)command);
    }

    public static ReadOnlySpan<byte> GetName(Key key)
    {
        return GetWord(KeyNames, (int)key);
    }

    public static int WriteTime(
        long frame,
        TimeSpan elapsedTime,
        Span<byte> destination)
    {
        var length = WriteFrame(frame, TimeName, destination);
        destination[length++] = (byte)' ';
        length += StringUtf8.WriteSeconds(elapsedTime, destination[length..], out _);
        destination[length++] = (byte)'\n';
        return length;
    }

    public static int WriteState(
        long frame,
        ulong stateHash,
        Span<byte> destination)
    {
        var length = WriteFrame(frame, StateName, destination);
        length += StringUtf8.Format(destination[length..], " {0:x16}\n"u8, 1, stateHash, default, default, default, out _);
        return length;
    }

    public static int WriteEvent(
        long frame,
        in InputEvent inputEvent,
        ref Vector2 mousePosition,
        Span<byte> destination)
    {
        var length = WriteFrame(frame, GetName(inputEvent.Type), destination);
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown or InputEventType.KeyRepeat or InputEventType.KeyUp:
                length += WriteWord(GetName(inputEvent.Key), destination[length..]);
                break;
            case InputEventType.MouseButtonDown or InputEventType.MouseButtonUp:
                length += WriteWord(GetName(inputEvent.MouseButton), destination[length..]);
                break;
            case InputEventType.MouseMove:
                length += WriteVector(inputEvent.MousePosition, destination[length..]);
                length += WriteVector(inputEvent.MouseMovement, destination[length..]);
                mousePosition = inputEvent.MousePosition;
                break;
            case InputEventType.Text:
                destination[length++] = (byte)' ';
                length += StringUtf8.Format(destination[length..], "{0}"u8, 1, inputEvent.Character, default, default, default, out _);
                break;
            case InputEventType.TextCommand:
                length += WriteWord(GetName(inputEvent.TextCommand), destination[length..]);
                break;
            case InputEventType.FocusLost:
                break;
            default:
                length += WriteVector(inputEvent.MouseWheel, destination[length..]);
                break;
        }

        if (inputEvent.MousePosition != mousePosition)
        {
            length += WriteVector(inputEvent.MousePosition, destination[length..]);
            mousePosition = inputEvent.MousePosition;
        }

        destination[length++] = (byte)'\n';
        return length;
    }

    public static InputTextLine ReadLine(
        ReadOnlySpan<byte> line,
        ref Vector2 mousePosition,
        out long frame,
        out TimeSpan elapsedTime,
        out ulong stateHash,
        out InputEvent inputEvent)
    {
        frame = 0;
        elapsedTime = default;
        stateHash = 0;
        inputEvent = default;
        var trimmed = line.TrimEnd((byte)'\r').Trim((byte)' ');
        if (trimmed.IsEmpty || trimmed[0] == (byte)'#')
        {
            return InputTextLine.Empty;
        }

        var frameWord = TakeWord(ref trimmed);
        if (StringUtf8.ReadInteger(frameWord, out frame) != frameWord.Length || frame < 1)
        {
            return InputTextLine.Damaged;
        }

        var name = TakeWord(ref trimmed);
        if (name.SequenceEqual(TimeName))
        {
            var seconds = TakeWord(ref trimmed);
            return trimmed.IsEmpty && StringUtf8.ReadSeconds(seconds, out elapsedTime) ? InputTextLine.Time : InputTextLine.Damaged;
        }

        if (name.SequenceEqual(StateName))
        {
            var hash = TakeWord(ref trimmed);
            return trimmed.IsEmpty && ReadHash(hash, out stateHash) ? InputTextLine.State : InputTextLine.Damaged;
        }

        if (name.SequenceEqual(MouseMoveToName))
        {
            return Ui.TryGetNamedId(trimmed, out _) ? InputTextLine.Widget : InputTextLine.Damaged;
        }

        var type = (InputEventType)FindWord(TypeNames, name);
        var isRead = type switch
        {
            InputEventType.KeyDown or InputEventType.KeyRepeat or InputEventType.KeyUp => ReadKey(type, ref trimmed, out inputEvent),
            InputEventType.MouseButtonDown or InputEventType.MouseButtonUp => ReadMouseButton(type, ref trimmed, out inputEvent),
            InputEventType.MouseMove => ReadMouseMove(ref trimmed, out inputEvent),
            InputEventType.MouseWheel => ReadMouseWheel(ref trimmed, out inputEvent),
            InputEventType.Text => ReadText(ref trimmed, out inputEvent),
            InputEventType.TextCommand => ReadTextCommand(ref trimmed, out inputEvent),
            InputEventType.FocusLost => ReadFocusLost(out inputEvent),
            _ => false
        };
        if (!isRead)
        {
            return InputTextLine.Damaged;
        }

        var position = type == InputEventType.MouseMove ? inputEvent.MousePosition : mousePosition;
        if (type != InputEventType.MouseMove && !trimmed.IsEmpty && !ReadVector(ref trimmed, out position))
        {
            return InputTextLine.Damaged;
        }

        if (!trimmed.IsEmpty)
        {
            return InputTextLine.Damaged;
        }

        mousePosition = position;
        inputEvent = inputEvent with { MousePosition = position };
        return InputTextLine.Event;
    }

    public static ReadOnlySpan<byte> GetWidgetNames(ReadOnlySpan<byte> line)
    {
        var names = line.TrimEnd((byte)'\r').Trim((byte)' ');
        _ = TakeWord(ref names);
        _ = TakeWord(ref names);
        return names;
    }

    private static bool ReadHash(ReadOnlySpan<byte> text, out ulong hash)
    {
        hash = 0;
        if (text.Length != 16)
        {
            return false;
        }

        for (var i = 0; i < text.Length; i++)
        {
            var digit = text[i] switch
            {
                >= (byte)'0' and <= (byte)'9' => text[i] - '0',
                >= (byte)'a' and <= (byte)'f' => text[i] - 'a' + 10,
                _ => -1
            };
            if (digit < 0)
            {
                return false;
            }

            hash = (hash << 4) | (uint)digit;
        }

        return true;
    }

    private static bool ReadKey(
        InputEventType type,
        ref ReadOnlySpan<byte> text,
        out InputEvent inputEvent)
    {
        var key = (Key)FindWord(KeyNames, TakeWord(ref text));
        inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        return key != Key.None;
    }

    private static bool ReadMouseButton(
        InputEventType type,
        ref ReadOnlySpan<byte> text,
        out InputEvent inputEvent)
    {
        var button = (MouseButton)FindWord(MouseButtonNames, TakeWord(ref text));
        inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button
        };
        return button != MouseButton.None;
    }

    private static bool ReadMouseMove(ref ReadOnlySpan<byte> text, out InputEvent inputEvent)
    {
        var isRead = ReadVector(ref text, out var position) & ReadVector(ref text, out var movement);
        inputEvent = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position,
            MouseMovement = movement
        };
        return isRead;
    }

    private static bool ReadMouseWheel(ref ReadOnlySpan<byte> text, out InputEvent inputEvent)
    {
        var isRead = ReadVector(ref text, out var wheel);
        inputEvent = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = wheel
        };
        return isRead;
    }

    private static bool ReadText(ref ReadOnlySpan<byte> text, out InputEvent inputEvent)
    {
        var word = TakeWord(ref text);
        var readLength = StringUtf8.ReadInteger(word, out int character);
        var isRead = !word.IsEmpty && readLength == word.Length;
        inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character
        };
        return isRead && Input.IsTypedCharacter(character);
    }

    private static bool ReadTextCommand(ref ReadOnlySpan<byte> text, out InputEvent inputEvent)
    {
        var command = (InputTextCommand)FindWord(TextCommandNames, TakeWord(ref text));
        inputEvent = new InputEvent
        {
            Type = InputEventType.TextCommand,
            TextCommand = command
        };
        return command != InputTextCommand.None;
    }

    private static bool ReadFocusLost(out InputEvent inputEvent)
    {
        inputEvent = new InputEvent { Type = InputEventType.FocusLost };
        return true;
    }

    private static bool ReadVector(ref ReadOnlySpan<byte> text, out Vector2 vector)
    {
        var isRead = StringUtf8.ReadFloat(TakeWord(ref text), out var x) & StringUtf8.ReadFloat(TakeWord(ref text), out var y);
        vector = new Vector2(x, y);
        return isRead;
    }

    private static ReadOnlySpan<byte> TakeWord(ref ReadOnlySpan<byte> text)
    {
        var end = text.IndexOf((byte)' ');
        var word = end < 0 ? text : text[..end];
        text = end < 0 ? default : text[(end + 1)..].TrimStart((byte)' ');
        return word;
    }

    private static int FindWord(ReadOnlySpan<byte> words, ReadOnlySpan<byte> word)
    {
        var index = 0;
        while (!words.IsEmpty)
        {
            if (TakeWord(ref words).SequenceEqual(word))
            {
                return index;
            }

            index++;
        }

        return 0;
    }

    private static ReadOnlySpan<byte> GetWord(ReadOnlySpan<byte> words, int index)
    {
        for (var i = 0; i < index && !words.IsEmpty; i++)
        {
            _ = TakeWord(ref words);
        }

        var end = words.IndexOf((byte)' ');
        return end < 0 ? words : words[..end];
    }

    private static int WriteFrame(
        long frame,
        ReadOnlySpan<byte> name,
        Span<byte> destination)
    {
        var length = StringUtf8.Format(destination, "{0}"u8, 1, frame, default, default, default, out _);
        return length + WriteWord(name, destination[length..]);
    }

    private static int WriteWord(ReadOnlySpan<byte> word, Span<byte> destination)
    {
        destination[0] = (byte)' ';
        word.CopyTo(destination[1..]);
        return word.Length + 1;
    }

    private static int WriteVector(Vector2 vector, Span<byte> destination)
    {
        destination[0] = (byte)' ';
        var length = 1 + StringUtf8.WriteFloat(vector.X, destination[1..], out _);
        destination[length++] = (byte)' ';
        return length + StringUtf8.WriteFloat(vector.Y, destination[length..], out _);
    }
}
