// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsKeyboardLayout
{
    private const int LastScanCode = 0x56;
    private const int MostCharacters = 4;
    private const int KeyStateCount = 256;
    private const uint ScanCodeToVirtualKey = 3;
    private const uint KeepDeadKeys = 4;

    private static nint _layout;

    public static void Update()
    {
        var layout = User32.GetKeyboardLayout(0);
        if (layout == _layout)
        {
            return;
        }

        _layout = layout;
        Span<char> characters = stackalloc char[KeyCharacters.Count];
        Read(layout, characters);
        Input.SetKeyCharacters(characters);
    }

    public static void Shutdown()
    {
        _layout = 0;
    }

    public static void Read(nint layout, Span<char> characters)
    {
        characters.Clear();
        for (var scanCode = 0; scanCode <= LastScanCode; scanCode++)
        {
            var key = (int)WindowsKeys.ToKey(scanCode, false);
            if (key < characters.Length)
            {
                characters[key] = GetCharacter(layout, (uint)scanCode);
            }
        }
    }

    private static char GetCharacter(nint layout, uint scanCode)
    {
        Span<byte> keyStates = stackalloc byte[KeyStateCount];
        keyStates.Clear();
        Span<char> characters = stackalloc char[MostCharacters];
        characters.Clear();
        var virtualKey = User32.ConvertKeyCode(
            scanCode,
            ScanCodeToVirtualKey,
            layout);
        fixed (byte* keyStatesPointer = keyStates)
        fixed (char* charactersPointer = characters)
        {
            unsafe
            {
                var count = User32.TranslateKey(
                    virtualKey,
                    scanCode,
                    keyStatesPointer,
                    charactersPointer,
                    MostCharacters,
                    KeepDeadKeys,
                    layout);
                return count is 1 or -1 ? characters[0] : default;
            }
        }
    }
}
