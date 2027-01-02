// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppleKeyboardLayout
{
    private const int LastCode = 50;
    private const int MostCharacters = 4;
    private const ushort KeyDownAction = 0;
    private const uint NoDeadKeys = 1;

    private static nint _layout;
    private static byte _keyboardType;

    public static void Update()
    {
        var layout = MacOS.CopyKeyboardLayout();
        var keyboardType = MacOS.GetKeyboardType();
        if (layout == _layout && keyboardType == _keyboardType)
        {
            Objects.Release(layout);
            return;
        }

        Objects.Release(_layout);
        _layout = layout;
        _keyboardType = keyboardType;
        Span<char> characters = stackalloc char[KeyCharacters.Count];
        Read(layout, characters);
        Input.SetKeyCharacters(characters);
    }

    public static void Shutdown()
    {
        Objects.Release(_layout);
        _layout = 0;
    }

    public static void Read(nint layout, Span<char> characters)
    {
        characters.Clear();
        var property = Objects.CreateString("TISPropertyUnicodeKeyLayoutData"u8);
        var data = layout == 0 ? 0 : MacOS.GetKeyboardLayoutProperty(layout, property);
        Objects.Release(property);
        if (data == 0)
        {
            return;
        }

        var keys = MacOS.GetBytes(data);
        for (var code = 0; code <= LastCode; code++)
        {
            characters[(int)AppleKeys.ToKey(code)] = GetCharacter(keys, (ushort)code);
        }
    }

    private static char GetCharacter(nint keys, ushort code)
    {
        Span<char> characters = stackalloc char[MostCharacters];
        characters.Clear();
        uint deadKeys = 0;
        nuint count = 0;
        fixed (char* charactersPointer = characters)
        {
            unsafe
            {
                _ = MacOS.TranslateKey(
                    keys,
                    code,
                    KeyDownAction,
                    0,
                    MacOS.GetKeyboardType(),
                    NoDeadKeys,
                    &deadKeys,
                    MostCharacters,
                    &count,
                    charactersPointer);
            }
        }

        return characters[1] == default ? characters[0] : default;
    }
}
