// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private const int WordKind = 0;
    private const int SpaceKind = 1;
    private const int PunctuationKind = 2;
    private const int LineEndKind = 3;

    private static int FindNext(
        ReadOnlySpan<byte> utf8,
        int cursor,
        bool isByWord)
    {
        return isByWord ? FindWordEnd(utf8, cursor) : Utf8.FindNextCharacter(utf8, cursor);
    }

    private static int FindPrevious(
        ReadOnlySpan<byte> utf8,
        int cursor,
        bool isByWord)
    {
        return isByWord ? FindWordStart(utf8, cursor) : Utf8.FindCharacterStart(utf8, cursor - 1);
    }

    private static int FindWordEnd(ReadOnlySpan<byte> utf8, int index)
    {
        var end = index;
        while (end < utf8.Length && GetKind(utf8[end]) != WordKind)
        {
            end++;
        }

        while (end < utf8.Length && GetKind(utf8[end]) == WordKind)
        {
            end++;
        }

        return end;
    }

    private static int FindWordStart(ReadOnlySpan<byte> utf8, int index)
    {
        var start = index;
        while (start > 0 && GetKind(utf8[start - 1]) != WordKind)
        {
            start--;
        }

        while (start > 0 && GetKind(utf8[start - 1]) == WordKind)
        {
            start--;
        }

        return start;
    }

    private static StudioUiTextSelection FindWordAt(ReadOnlySpan<byte> utf8, int index)
    {
        var kind = GetKind(utf8[index]);
        var start = index;
        while (start > 0 && GetKind(utf8[start - 1]) == kind)
        {
            start--;
        }

        var end = index;
        while (end < utf8.Length && GetKind(utf8[end]) == kind)
        {
            end++;
        }

        return new StudioUiTextSelection
        {
            Anchor = start,
            Cursor = end
        };
    }

    private static int FindCharacterUnder(ReadOnlySpan<byte> utf8, float x)
    {
        var start = 0;
        while (start < utf8.Length)
        {
            var next = Utf8.FindNextCharacter(utf8, start);
            if (x < Ui.MeasureText(utf8[..next]).X)
            {
                return start;
            }

            start = next;
        }

        return Utf8.FindCharacterStart(utf8, utf8.Length - 1);
    }

    private static int GetKind(byte value)
    {
        if (value is >= 0x80 or (byte)'_' or (>= (byte)'a' and <= (byte)'z') or (>= (byte)'A' and <= (byte)'Z') or (>= (byte)'0' and <= (byte)'9'))
        {
            return WordKind;
        }

        return value switch
        {
            (byte)' ' => SpaceKind,
            (byte)'\n' => LineEndKind,
            _ => PunctuationKind
        };
    }
}
