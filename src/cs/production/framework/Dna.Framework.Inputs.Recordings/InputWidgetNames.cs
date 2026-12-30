// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class InputWidgetNames
{
    private static ReadOnlySpan<byte> Separator => " > "u8;

    public static bool AreValid(ReadOnlySpan<byte> names)
    {
        while (TryTake(ref names, out _, out _))
        {
            if (names.IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    public static bool TryTake(
        ref ReadOnlySpan<byte> names,
        out ReadOnlySpan<byte> name,
        out int number)
    {
        name = default;
        number = 0;
        var isNumber = names.StartsWith((byte)'[');
        if (!isNumber && !names.StartsWith((byte)'"'))
        {
            return false;
        }

        var length = names[1..].IndexOf(isNumber ? (byte)']' : (byte)'"');
        if (length < 1)
        {
            return false;
        }

        var text = names.Slice(1, length);
        if (isNumber && Utf8.ReadInteger(text, out number) != length)
        {
            return false;
        }

        var rest = names[(length + 2)..];
        if (!rest.IsEmpty)
        {
            if (!rest.StartsWith(Separator) || rest.Length == Separator.Length)
            {
                return false;
            }

            rest = rest[Separator.Length..];
        }

        name = isNumber ? default : text;
        names = rest;
        return true;
    }
}
