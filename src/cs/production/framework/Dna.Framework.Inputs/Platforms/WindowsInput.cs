// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsInput
{
    private const uint KeyDownMessage = 0x0100;
    private const uint KeyUpMessage = 0x0101;
    private const uint CharacterMessage = 0x0102;
    private const uint SystemKeyDownMessage = 0x0104;
    private const uint SystemKeyUpMessage = 0x0105;
    private const uint MouseMoveMessage = 0x0200;
    private const uint LeftButtonDownMessage = 0x0201;
    private const uint LeftButtonUpMessage = 0x0202;
    private const uint RightButtonDownMessage = 0x0204;
    private const uint RightButtonUpMessage = 0x0205;
    private const uint MiddleButtonDownMessage = 0x0207;
    private const uint MiddleButtonUpMessage = 0x0208;
    private const uint WheelMessage = 0x020A;
    private const uint ExtraButtonDownMessage = 0x020B;
    private const uint ExtraButtonUpMessage = 0x020C;
    private const uint HorizontalWheelMessage = 0x020E;

    private const int ScanCodeShift = 16;
    private const int ScanCodeMask = 0xFF;
    private const int ExtendedKeyShift = 24;
    private const int IsAltDownShift = 29;
    private const int WasDownShift = 30;
    private const nint EnterVirtualKey = 0x0D;
    private const int ExtraButtonShift = 16;
    private const int FirstExtraButton = 1;
    private const nint HeldButtonsMask = 0x0001 | 0x0002 | 0x0010 | 0x0020 | 0x0040;
    private const float WheelDeltaPerNotch = 120f;
    private const int HighSurrogateStart = 0xD800;
    private const int LowSurrogateStart = 0xDC00;
    private const int SurrogateEnd = 0xE000;
    private const int FirstSupplementaryCharacter = 0x10000;
    private const int SelectAllCharacter = 0x01;
    private const int CopyCharacter = 0x03;
    private const int ControlEnterCharacter = 0x0A;
    private const int PasteCharacter = 0x16;
    private const int CutCharacter = 0x18;

    private static Vector2 _lastMousePosition;
    private static bool _hasMousePosition;
    private static int _highSurrogate;

    public static bool Handle(
        nint window,
        uint message,
        nint wParam,
        nint lParam,
        out nint result)
    {
        result = 0;
        switch (message)
        {
            case SystemKeyDownMessage when IsFullScreenShortcut(wParam, lParam):
                return false;
            case KeyDownMessage:
                PressKey(lParam);
                return true;
            case SystemKeyDownMessage:
                PressKey(lParam);
                return false;
            case KeyUpMessage:
                Input.SetKey(GetKey(lParam), false);
                return true;
            case CharacterMessage:
                HandleCharacter(window, (int)(wParam & 0xFFFF));
                return true;
            case SystemKeyUpMessage:
                Input.SetKey(GetKey(lParam), false);
                return false;
            case MouseMoveMessage:
                MoveMouse(lParam);
                return true;
            case LeftButtonDownMessage:
                PressMouseButton(window, MouseButton.Left, lParam);
                return true;
            case RightButtonDownMessage:
                PressMouseButton(window, MouseButton.Right, lParam);
                return true;
            case MiddleButtonDownMessage:
                PressMouseButton(window, MouseButton.Middle, lParam);
                return true;
            case ExtraButtonDownMessage:
                PressMouseButton(window, GetExtraButton(wParam), lParam);
                result = 1;
                return true;
            case LeftButtonUpMessage:
                ReleaseMouseButton(MouseButton.Left, wParam, lParam);
                return true;
            case RightButtonUpMessage:
                ReleaseMouseButton(MouseButton.Right, wParam, lParam);
                return true;
            case MiddleButtonUpMessage:
                ReleaseMouseButton(MouseButton.Middle, wParam, lParam);
                return true;
            case ExtraButtonUpMessage:
                ReleaseMouseButton(GetExtraButton(wParam), wParam, lParam);
                result = 1;
                return true;
            case WheelMessage:
                Input.TurnMouseWheel(new Vector2(0, GetWheelNotches(wParam)));
                return true;
            case HorizontalWheelMessage:
                Input.TurnMouseWheel(new Vector2(GetWheelNotches(wParam), 0));
                return true;
            default:
                return false;
        }
    }

    public static bool IsFullScreenShortcut(nint wParam, nint lParam)
    {
        var isAltDown = ((lParam >> IsAltDownShift) & 1) != 0;
        return isAltDown && wParam == EnterVirtualKey;
    }

    public static bool IsRepeated(nint lParam)
    {
        return ((lParam >> WasDownShift) & 1) != 0;
    }

    public static void ForgetMousePosition()
    {
        _hasMousePosition = false;
    }

    private static void PressKey(nint lParam)
    {
        var key = GetKey(lParam);
        if (IsRepeated(lParam))
        {
            Input.RepeatKey(key);
        }
        else
        {
            Input.SetKey(key, true);
        }
    }

    private static void HandleCharacter(nint window, int codeUnit)
    {
        if (!Input.IsTextWanted)
        {
            return;
        }

        switch (codeUnit)
        {
            case SelectAllCharacter:
                Input.CommandText(InputTextCommand.SelectAll);
                break;
            case CopyCharacter:
                Input.CommandText(InputTextCommand.Copy);
                break;
            case CutCharacter:
                Input.CommandText(InputTextCommand.Cut);
                break;
            case PasteCharacter:
                Paste(window);
                break;
            case ControlEnterCharacter:
                break;
            default:
                TypeCharacter(codeUnit);
                break;
        }
    }

    private static void Paste(nint window)
    {
        if (User32.OpenClipboard(window) == 0)
        {
            return;
        }

        var memory = User32.GetClipboardData(WindowsClipboard.UnicodeTextFormat);
        unsafe
        {
            var text = memory == 0 ? null : (char*)Kernel32.LockGlobalMemory(memory);
            for (var i = 0; text != null && text[i] != '\0'; i++)
            {
                TypeCharacter(text[i]);
            }

            if (text != null)
            {
                _ = Kernel32.UnlockGlobalMemory(memory);
            }
        }

        _ = User32.CloseClipboard();
    }

    private static void TypeCharacter(int codeUnit)
    {
        if (codeUnit is >= HighSurrogateStart and < LowSurrogateStart)
        {
            _highSurrogate = codeUnit;
            return;
        }

        var character = codeUnit;
        if (codeUnit is >= LowSurrogateStart and < SurrogateEnd)
        {
            var high = _highSurrogate - HighSurrogateStart;
            var low = codeUnit - LowSurrogateStart;
            character = _highSurrogate == 0 ? 0 : FirstSupplementaryCharacter + (high << 10) + low;
        }

        _highSurrogate = 0;
        if (Input.IsTextWanted && Input.IsTypedCharacter(character))
        {
            Input.TypeCharacter(character);
        }
    }

    private static Key GetKey(nint lParam)
    {
        var scanCode = (int)(lParam >> ScanCodeShift) & ScanCodeMask;
        var isExtended = ((lParam >> ExtendedKeyShift) & 1) != 0;
        return WindowsKeys.ToKey(scanCode, isExtended);
    }

    private static MouseButton GetExtraButton(nint wParam)
    {
        var button = (int)(wParam >> ExtraButtonShift) & 0xFFFF;
        return button == FirstExtraButton ? MouseButton.Back : MouseButton.Forward;
    }

    private static Vector2 GetMousePosition(nint lParam)
    {
        if (WindowsHiddenMouse.IsHidden)
        {
            return WindowsHiddenMouse.Position;
        }

        var x = (short)(lParam & 0xFFFF);
        var y = (short)((lParam >> 16) & 0xFFFF);
        return new Vector2(x, y);
    }

    private static float GetWheelNotches(nint wParam)
    {
        var delta = (short)((wParam >> 16) & 0xFFFF);
        return delta / WheelDeltaPerNotch;
    }

    private static void MoveMouse(nint lParam)
    {
        var position = GetMousePosition(lParam);
        var movement = _hasMousePosition ? position - _lastMousePosition : Vector2.Zero;
        _lastMousePosition = position;
        _hasMousePosition = true;
        if (!WindowsHiddenMouse.IsHidden)
        {
            Input.MoveMouse(position, movement);
        }
        else if (WindowsHiddenMouse.TryTakeMovement(out var hiddenMovement))
        {
            Input.MoveMouse(position, hiddenMovement);
        }
    }

    private static void PressMouseButton(
        nint window,
        MouseButton button,
        nint lParam)
    {
        Input.SetMousePosition(GetMousePosition(lParam));
        Input.SetMouseButton(button, true);
        _ = User32.CaptureMouse(window);
    }

    private static void ReleaseMouseButton(
        MouseButton button,
        nint wParam,
        nint lParam)
    {
        Input.SetMousePosition(GetMousePosition(lParam));
        Input.SetMouseButton(button, false);
        if ((wParam & HeldButtonsMask) == 0)
        {
            _ = User32.ReleaseMouse();
        }
    }
}
