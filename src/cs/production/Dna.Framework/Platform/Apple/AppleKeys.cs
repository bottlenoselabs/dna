// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class AppleKeys
{
    private const string CarbonLibrary = "/System/Library/Frameworks/Carbon.framework/Carbon";
    private const int IsoKeyboard = 0x49534F20;
    private const int IsoSectionCode = 10;
    private const int GraveCode = 50;

    public static Key ToKey(int code)
    {
        return code switch
        {
            IsoSectionCode => IsIsoKeyboard() ? Key.Grave : Key.IsoBackslash,
            GraveCode => IsIsoKeyboard() ? Key.IsoBackslash : Key.Grave,
            0 => Key.A,
            1 => Key.S,
            2 => Key.D,
            3 => Key.F,
            4 => Key.H,
            5 => Key.G,
            6 => Key.Z,
            7 => Key.X,
            8 => Key.C,
            9 => Key.V,
            11 => Key.B,
            12 => Key.Q,
            13 => Key.W,
            14 => Key.E,
            15 => Key.R,
            16 => Key.Y,
            17 => Key.T,
            18 => Key.Digit1,
            19 => Key.Digit2,
            20 => Key.Digit3,
            21 => Key.Digit4,
            22 => Key.Digit6,
            23 => Key.Digit5,
            24 => Key.Equal,
            25 => Key.Digit9,
            26 => Key.Digit7,
            27 => Key.Minus,
            28 => Key.Digit8,
            29 => Key.Digit0,
            30 => Key.RightBracket,
            31 => Key.O,
            32 => Key.U,
            33 => Key.LeftBracket,
            34 => Key.I,
            35 => Key.P,
            36 => Key.Enter,
            37 => Key.L,
            38 => Key.J,
            39 => Key.Apostrophe,
            40 => Key.K,
            41 => Key.Semicolon,
            42 => Key.Backslash,
            43 => Key.Comma,
            44 => Key.Slash,
            45 => Key.N,
            46 => Key.M,
            47 => Key.Period,
            48 => Key.Tab,
            49 => Key.Space,
            51 => Key.Backspace,
            53 => Key.Escape,
            57 => Key.CapsLock,
            65 => Key.KeypadDecimal,
            67 => Key.KeypadMultiply,
            69 => Key.KeypadAdd,
            71 => Key.NumLock,
            75 => Key.KeypadDivide,
            76 => Key.KeypadEnter,
            78 => Key.KeypadSubtract,
            81 => Key.KeypadEqual,
            82 => Key.Keypad0,
            83 => Key.Keypad1,
            84 => Key.Keypad2,
            85 => Key.Keypad3,
            86 => Key.Keypad4,
            87 => Key.Keypad5,
            88 => Key.Keypad6,
            89 => Key.Keypad7,
            91 => Key.Keypad8,
            92 => Key.Keypad9,
            96 => Key.F5,
            97 => Key.F6,
            98 => Key.F7,
            99 => Key.F3,
            100 => Key.F8,
            101 => Key.F9,
            103 => Key.F11,
            109 => Key.F10,
            111 => Key.F12,
            114 => Key.Insert,
            115 => Key.Home,
            116 => Key.PageUp,
            117 => Key.Delete,
            118 => Key.F4,
            119 => Key.End,
            120 => Key.F2,
            121 => Key.PageDown,
            122 => Key.F1,
            123 => Key.LeftArrow,
            124 => Key.RightArrow,
            125 => Key.DownArrow,
            126 => Key.UpArrow,
            _ => Key.None
        };
    }

    private static bool IsIsoKeyboard()
    {
        return GetKeyboardLayoutType(GetKeyboardType()) == IsoKeyboard;
    }

    [LibraryImport(CarbonLibrary, EntryPoint = "LMGetKbdType")]
    private static safe partial byte GetKeyboardType();

    [LibraryImport(CarbonLibrary, EntryPoint = "KBGetLayoutType")]
    private static safe partial int GetKeyboardLayoutType(short keyboardType);
}
