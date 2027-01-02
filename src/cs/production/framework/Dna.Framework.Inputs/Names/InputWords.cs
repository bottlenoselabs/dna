// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class InputWords
{
    public static ReadOnlySpan<byte> Take(scoped ref ReadOnlySpan<byte> text)
    {
        var end = text.IndexOf((byte)' ');
        var word = end < 0 ? text : text[..end];
        text = end < 0 ? default : text[(end + 1)..].TrimStart((byte)' ');
        return word;
    }

    public static int Find(ReadOnlySpan<byte> words, ReadOnlySpan<byte> word)
    {
        var index = 0;
        while (!words.IsEmpty)
        {
            if (Take(ref words).SequenceEqual(word))
            {
                return index;
            }

            index++;
        }

        return 0;
    }

    public static ReadOnlySpan<byte> Get(ReadOnlySpan<byte> words, int index)
    {
        for (var i = 0; i < index && !words.IsEmpty; i++)
        {
            _ = Take(ref words);
        }

        var end = words.IndexOf((byte)' ');
        return end < 0 ? words : words[..end];
    }
}
