// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Input
{
    private static ArrayFrozen<char> _keyCharacters;

    public static KeyboardKind KeyboardKind => TargetPlatform.IsMacOS || IsBrowserOnMac ? KeyboardKind.Mac : KeyboardKind.Windows;

    internal static bool IsBrowserOnMac { get; set; }

    public static StringSpan GetKeyName(Key key)
    {
        return InputControlNames.Get(new InputControl(key));
    }

    internal static char GetKeyCharacter(Key key)
    {
        _lock.Enter();
        var character = (int)key < _keyCharacters.Count ? _keyCharacters[(int)key] : default;
        _lock.Exit();
        return character;
    }

    internal static void SetKeyCharacters(ReadOnlySpan<char> characters)
    {
        var isLatin = KeyCharacters.IsLatin(characters);
        _lock.Enter();
        for (var i = 0; i < _keyCharacters.Count; i++)
        {
            _keyCharacters[i] = isLatin ? KeyCharacters.GetPrinted(characters, (Key)i) : default;
        }

        _lock.Exit();
    }
}
