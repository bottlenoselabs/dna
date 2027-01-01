// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class EventText
{
    public const int MostBytesPerCharacter = 4;

    private const int Capacity = 64;

    public static StringBounded Create(in InputEvent inputEvent, MemoryAllocatorLinearCpu memory)
    {
        var text = memory.CreateStringBounded(Capacity);
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown:
                _ = text.AppendFormat("KeyDown {0}"u8, KeyNames.Get(inputEvent.Key));
                break;
            case InputEventType.KeyRepeat:
                _ = text.AppendFormat("KeyRepeat {0}"u8, KeyNames.Get(inputEvent.Key));
                break;
            case InputEventType.KeyUp:
                _ = text.AppendFormat("KeyUp {0}"u8, KeyNames.Get(inputEvent.Key));
                break;
            case InputEventType.MouseButtonDown:
                _ = text.AppendFormat("MouseButtonDown {0}"u8, GetName(inputEvent.MouseButton));
                break;
            case InputEventType.MouseButtonUp:
                _ = text.AppendFormat("MouseButtonUp {0}"u8, GetName(inputEvent.MouseButton));
                break;
            case InputEventType.MouseMove:
                _ = text.AppendFormat("MouseMove {0:F1} {1:F1}"u8, inputEvent.MouseMovement.X, inputEvent.MouseMovement.Y);
                break;
            case InputEventType.MouseWheel:
                _ = text.AppendFormat("MouseWheel {0:F2} {1:F2}"u8, inputEvent.MouseWheel.X, inputEvent.MouseWheel.Y);
                break;
            case InputEventType.Text:
                _ = text.Append("Text "u8);
                AppendCharacter(text, inputEvent.Character);
                _ = text.AppendFormat(" U+{0:X4}"u8, inputEvent.Character);
                break;
            case InputEventType.TextCommand:
                _ = text.AppendFormat("TextCommand {0}"u8, GetName(inputEvent.TextCommand));
                break;
        }

        return text;
    }

    public static void AppendCharacter(StringBounded text, int character)
    {
        Span<byte> utf8 = stackalloc byte[MostBytesPerCharacter];
        var length = Utf8.Write(character == '\n' ? '¶' : character, utf8, out _);
        _ = text.Append(utf8[..length]);
    }

    private static StringSpan GetName(MouseButton button)
    {
        return button switch
        {
            MouseButton.Left => "Left"u8,
            MouseButton.Right => "Right"u8,
            MouseButton.Middle => "Middle"u8,
            MouseButton.Back => "Back"u8,
            MouseButton.Forward => "Forward"u8,
            _ => default
        };
    }

    private static StringSpan GetName(InputTextCommand command)
    {
        return command switch
        {
            InputTextCommand.SelectAll => "SelectAll"u8,
            InputTextCommand.Copy => "Copy"u8,
            InputTextCommand.Cut => "Cut"u8,
            _ => default
        };
    }
}
