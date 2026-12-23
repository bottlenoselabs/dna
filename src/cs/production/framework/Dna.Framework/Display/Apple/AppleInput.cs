// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppleInput
{
    private const nint LeftMouseDown = 1;
    private const nint LeftMouseUp = 2;
    private const nint RightMouseDown = 3;
    private const nint RightMouseUp = 4;
    private const nint MouseMoved = 5;
    private const nint LeftMouseDragged = 6;
    private const nint RightMouseDragged = 7;
    private const nint KeyDown = 10;
    private const nint KeyUp = 11;
    private const nint FlagsChanged = 12;
    private const nint ScrollWheel = 22;
    private const nint OtherMouseDown = 25;
    private const nint OtherMouseUp = 26;
    private const nint OtherMouseDragged = 27;

    private const nint LeftControlFlag = 0x1;
    private const nint LeftShiftFlag = 0x2;
    private const nint RightShiftFlag = 0x4;
    private const nint LeftCommandFlag = 0x8;
    private const nint RightCommandFlag = 0x10;
    private const nint LeftOptionFlag = 0x20;
    private const nint RightOptionFlag = 0x40;
    private const nint RightControlFlag = 0x2000;
    private const nint CommandFlag = 0x100000;

    private const int KeyCodeMask = 0xFFFF;
    private const int LowerCaseBit = 0x20;
    private const float NotchesPerPoint = 0.1f;

    public static bool Handle(nint inputEvent)
    {
        var type = ObjectiveC.Send(inputEvent, Selectors.Type);
        var window = ObjectiveC.Send(inputEvent, Selectors.Window);
        var isForWindow = window != 0 && ObjectiveC.SendByte(window, Selectors.IsKeyWindow) != 0;
        switch (type)
        {
            case KeyDown:
                if (isForWindow)
                {
                    PressKey(inputEvent);
                    TypeText(inputEvent, window);
                }

                return !isForWindow || (ObjectiveC.Send(inputEvent, Selectors.ModifierFlags) & CommandFlag) != 0;
            case KeyUp:
                Input.SetKey(GetKey(inputEvent), false);
                return true;
            case FlagsChanged:
                if (isForWindow)
                {
                    SetModifiers(inputEvent);
                }

                return true;
            case LeftMouseDown or RightMouseDown or OtherMouseDown:
                if (isForWindow)
                {
                    PressMouseButton(inputEvent, window);
                }

                return true;
            case LeftMouseUp or RightMouseUp or OtherMouseUp:
                if (isForWindow)
                {
                    Input.SetMousePosition(GetMousePosition(inputEvent, window, out _));
                }

                Input.SetMouseButton(GetMouseButton(inputEvent), false);
                return true;
            case MouseMoved or LeftMouseDragged or RightMouseDragged or OtherMouseDragged:
                if (isForWindow)
                {
                    MoveMouse(inputEvent, window);
                }

                return true;
            case ScrollWheel:
                if (isForWindow)
                {
                    TurnMouseWheel(inputEvent);
                }

                return true;
            default:
                return true;
        }
    }

    private static void PressKey(nint keyEvent)
    {
        if (ObjectiveC.SendByte(keyEvent, Selectors.IsARepeat) != 0)
        {
            Input.RepeatKey(GetKey(keyEvent));
        }
        else
        {
            Input.SetKey(GetKey(keyEvent), true);
        }
    }

    private static void TypeText(nint keyEvent, nint window)
    {
        var isCommand = (ObjectiveC.Send(keyEvent, Selectors.ModifierFlags) & CommandFlag) != 0;
        if (!Input.IsTextWanted)
        {
            return;
        }

        if (!isCommand)
        {
            AppleTextView.InterpretKeyEvent(ObjectiveC.Send(window, Selectors.ContentView), keyEvent);
            return;
        }

        var letter = Objects.ReadString(ObjectiveC.Send(keyEvent, Selectors.CharactersIgnoringModifiers));
        if (letter.Length != 1)
        {
            return;
        }

        switch (letter[0] | LowerCaseBit)
        {
            case 'a':
                Input.CommandText(InputTextCommand.SelectAll);
                break;
            case 'c':
                Input.CommandText(InputTextCommand.Copy);
                break;
            case 'x':
                Input.CommandText(InputTextCommand.Cut);
                break;
            case 'v':
                Input.TypeText(AppleClipboard.Read(), false);
                break;
        }
    }

    private static Key GetKey(nint keyEvent)
    {
        return AppleKeys.ToKey((int)ObjectiveC.Send(keyEvent, Selectors.KeyCode) & KeyCodeMask);
    }

    private static MouseButton GetMouseButton(nint mouseEvent)
    {
        return ObjectiveC.Send(mouseEvent, Selectors.ButtonNumber) switch
        {
            0 => MouseButton.Left,
            1 => MouseButton.Right,
            2 => MouseButton.Middle,
            3 => MouseButton.Back,
            4 => MouseButton.Forward,
            _ => MouseButton.None
        };
    }

    private static void SetModifiers(nint keyEvent)
    {
        var flags = ObjectiveC.Send(keyEvent, Selectors.ModifierFlags);
        Input.SetKey(Key.LeftShift, (flags & LeftShiftFlag) != 0);
        Input.SetKey(Key.RightShift, (flags & RightShiftFlag) != 0);
        Input.SetKey(Key.LeftControl, (flags & LeftControlFlag) != 0);
        Input.SetKey(Key.RightControl, (flags & RightControlFlag) != 0);
        Input.SetKey(Key.LeftAlt, (flags & LeftOptionFlag) != 0);
        Input.SetKey(Key.RightAlt, (flags & RightOptionFlag) != 0);
        Input.SetKey(Key.LeftSuper, (flags & LeftCommandFlag) != 0);
        Input.SetKey(Key.RightSuper, (flags & RightCommandFlag) != 0);
        if (GetKey(keyEvent) == Key.CapsLock)
        {
            Input.SetKey(Key.CapsLock, true);
            Input.SetKey(Key.CapsLock, false);
        }
    }

    private static void PressMouseButton(nint mouseEvent, nint window)
    {
        Input.SetMousePosition(GetMousePosition(mouseEvent, window, out var isInContent));
        if (isInContent)
        {
            Input.SetMouseButton(GetMouseButton(mouseEvent), true);
        }
    }

    private static Vector2 GetMousePosition(
        nint mouseEvent,
        nint window,
        out bool isInContent)
    {
        var location = ObjectiveC.SendPoint(mouseEvent, Selectors.LocationInWindow);
        var content = ObjectiveC.SendRectangle(ObjectiveC.Send(window, Selectors.ContentView), Selectors.Frame);
        var scale = ObjectiveC.SendDouble(window, Selectors.BackingScaleFactor);
        var x = location.X - content.X;
        var y = content.Height - (location.Y - content.Y);
        isInContent = x >= 0 && x < content.Width && y >= 0 && y < content.Height;
        return new Vector2((float)(x * scale), (float)(y * scale));
    }

    private static void MoveMouse(nint mouseEvent, nint window)
    {
        var position = GetMousePosition(mouseEvent, window, out _);
        var scale = ObjectiveC.SendDouble(window, Selectors.BackingScaleFactor);
        var x = ObjectiveC.SendDouble(mouseEvent, Selectors.DeltaX);
        var y = ObjectiveC.SendDouble(mouseEvent, Selectors.DeltaY);
        Input.MoveMouse(position, new Vector2((float)(x * scale), (float)(y * scale)));
    }

    private static void TurnMouseWheel(nint mouseEvent)
    {
        var right = -(float)ObjectiveC.SendDouble(mouseEvent, Selectors.ScrollingDeltaX);
        var up = (float)ObjectiveC.SendDouble(mouseEvent, Selectors.ScrollingDeltaY);
        var isInPoints = ObjectiveC.SendByte(mouseEvent, Selectors.HasPreciseScrollingDeltas) != 0;
        Input.TurnMouseWheel(new Vector2(right, up) * (isInPoints ? NotchesPerPoint : 1));
    }
}
