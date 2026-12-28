// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GameStateHash
{
    public const ulong Empty = 0xCBF29CE484222325;

    private const ulong Multiplier = 0x9E3779B97F4A7C15;
    private const int LaneCount = 4;

    public static ulong Add(ulong hash, ReadOnlySpan<byte> bytes)
    {
        ReadOnlySpan<ulong> words;
        unsafe
        {
            words = MemoryMarshal.Cast<byte, ulong>(bytes);
        }

        var wordsInLanes = words.Length / LaneCount * LaneCount;
        if (wordsInLanes > 0)
        {
            hash = AddLanes(hash, words[..wordsInLanes]);
        }

        var wordsLeft = words[wordsInLanes..];
        foreach (var word in wordsLeft)
        {
            hash = Add(hash, word);
        }

        var rest = bytes[(words.Length * sizeof(ulong))..];
        foreach (var value in rest)
        {
            hash = Add(hash, value);
        }

        return hash;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ulong Add(ulong hash, ulong value)
    {
        hash = (hash ^ value) * Multiplier;
        return hash ^ (hash >> 32);
    }

    private static ulong AddLanes(ulong hash, ReadOnlySpan<ulong> words)
    {
        var first = hash;
        var second = hash + 1;
        var third = hash + 2;
        var fourth = hash + 3;
        for (var i = 0; i < words.Length; i += LaneCount)
        {
            first = Add(first, words[i]);
            second = Add(second, words[i + 1]);
            third = Add(third, words[i + 2]);
            fourth = Add(fourth, words[i + 3]);
        }

        hash = Add(first, second);
        hash = Add(hash, third);
        return Add(hash, fourth);
    }
}
