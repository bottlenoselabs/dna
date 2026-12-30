// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct PluginArguments
{
    public PluginArguments(StringSpan text)
    {
        Text = text;
    }

    public StringSpan Text { get; }

    public int Count
    {
        get
        {
            var count = 0;
            var rest = Text.AsUtf8();
            while (!TakeWord(ref rest).IsEmpty)
            {
                count++;
            }

            return count;
        }
    }

    public StringSpan GetWord(int index)
    {
        var rest = Text.AsUtf8();
        for (var i = 0; i < index; i++)
        {
            _ = TakeWord(ref rest);
        }

        return TakeWord(ref rest);
    }

    public bool TryGetInteger(int index, out int value)
    {
        var word = GetWord(index).AsUtf8();
        var length = Utf8.ReadInteger(word, out value);
        if (length > 0 && length == word.Length)
        {
            return true;
        }

        value = 0;
        return false;
    }

    private static ReadOnlySpan<byte> TakeWord(scoped ref ReadOnlySpan<byte> rest)
    {
        rest = rest.TrimStart((byte)' ');
        var end = rest.IndexOf((byte)' ');
        var word = end < 0 ? rest : rest[..end];
        rest = rest[word.Length..];
        return word;
    }
}
