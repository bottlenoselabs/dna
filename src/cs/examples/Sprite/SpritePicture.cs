// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Sprite;

internal static class SpritePicture
{
    public const int Size = 16;

    private const uint Transparent = 0x00000000;
    private const uint Yellow = 0xFF33CCFF;
    private const uint Dark = 0xFF202040;

    private static ReadOnlySpan<byte> Pixels =>
        ".....######....."u8 +
        "...##oooooo##..."u8 +
        "..#oooooooooo#.."u8 +
        ".#oooooooooooo#."u8 +
        ".#oooooooooooo#."u8 +
        "#oooo##oo##oooo#"u8 +
        "#oooo##oo##oooo#"u8 +
        "#oooo##oo##oooo#"u8 +
        "#oooooooooooooo#"u8 +
        "#oooooooooooooo#"u8 +
        "#oo#oooooooo#oo#"u8 +
        ".#oo#oooooo#oo#."u8 +
        ".#ooo######ooo#."u8 +
        "..#oooooooooo#.."u8 +
        "...##oooooo##..."u8 +
        ".....######....."u8;

    public static void CopyTo(Span<uint> destination)
    {
        var pixels = Pixels;
        for (var i = 0; i < pixels.Length; i++)
        {
            destination[i] = pixels[i] switch
            {
                (byte)'#' => Dark,
                (byte)'o' => Yellow,
                _ => Transparent
            };
        }
    }
}
