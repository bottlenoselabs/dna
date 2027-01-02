// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class KeyCharacters
{
    public const int Count = (int)Key.IsoBackslash + 1;

    private const char DotlessI = 'ı';
    private const char DottedCapitalI = 'İ';

    public static bool IsLatin(ReadOnlySpan<char> characters)
    {
        for (var key = Key.A; key <= Key.Z; key++)
        {
            if (characters[(int)key] is >= 'a' and <= 'z')
            {
                return true;
            }
        }

        return false;
    }

    public static char GetPrinted(ReadOnlySpan<char> characters, Key key)
    {
        var character = characters[(int)key];
        return character switch
        {
            _ when !IsPrintedByLayout(characters, key) => default,
            _ when key == Key.IsoBackslash && character == characters[(int)Key.Backslash] => default,
            DotlessI => 'I',
            'i' when characters.Contains(DotlessI) => DottedCapitalI,
            'ș' => 'Ş',
            'ț' => 'Ţ',
            _ => character
        };
    }

    private static bool IsPrintedByLayout(ReadOnlySpan<char> characters, Key key)
    {
        return key switch
        {
            >= Key.Digit0 and <= Key.Digit9 => characters.Contains((char)('0' + (key - Key.Digit0))),
            _ => key is (>= Key.A and <= Key.Z) or (>= Key.Minus and <= Key.IsoBackslash)
        };
    }
}
