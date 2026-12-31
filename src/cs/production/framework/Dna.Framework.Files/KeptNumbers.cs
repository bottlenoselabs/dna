// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class KeptNumbers
{
    private const int MaximumNumberLength = 3;

    public static int Read(StringSpan path, int numberIfNotKept)
    {
        if (!Files.Exists(FileFolder.PlayerData, path))
        {
            return numberIfNotKept;
        }

        Span<byte> text = stackalloc byte[MaximumNumberLength];
        var file = Files.Open(FileFolder.PlayerData, path);
        var read = file.Read(text, 0);
        file.Close();
        if (!read.TryGetValue(out var length) || length == 0)
        {
            return numberIfNotKept;
        }

        var number = 0;
        foreach (var digit in text[..length])
        {
            if (!char.IsAsciiDigit((char)digit))
            {
                return numberIfNotKept;
            }

            number = (number * 10) + digit - '0';
        }

        return number;
    }

    public static void Write(StringSpan path, int number)
    {
        var text = default(StringInline);
        _ = text.AppendFormat("{0}"u8, number);
        if (text.Length > MaximumNumberLength)
        {
            Checks.Fail("A setting's number has at most {0} digits, and '{1}' has {2}."u8, MaximumNumberLength, path, text.Length);
            return;
        }

        var replaced = Files.Replace(FileFolder.PlayerData, path, text.AsUtf8());
        if (replaced.IsError)
        {
            Log.Warning("The next game won't have this setting: {0}"u8, replaced.Error);
        }
    }
}
