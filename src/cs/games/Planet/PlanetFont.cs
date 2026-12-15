// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetFont
{
    public const int Width = 5;
    public const int Height = 7;
    public const int GlyphCount = 42;
    public const int Space = 0;

    private const int FirstLetter = 1;
    private const int FirstDigit = 27;
    private const int Dot = 37;
    private const int Colon = 38;
    private const int Percent = 39;
    private const int Minus = 40;
    private const int Degree = 41;

    public static int GetGlyph(Rune rune)
    {
        return rune.Value switch
        {
            >= 'A' and <= 'Z' => FirstLetter + rune.Value - 'A',
            >= 'a' and <= 'z' => FirstLetter + rune.Value - 'a',
            >= '0' and <= '9' => FirstDigit + rune.Value - '0',
            '.' => Dot,
            ':' => Colon,
            '%' => Percent,
            '-' => Minus,
            '°' => Degree,
            _ => Space
        };
    }

    public static ReadOnlySpan<byte> GetShape(int glyph)
    {
        return glyph switch
        {
            1 => ".###. #...# #...# ##### #...# #...# #...#"u8,
            2 => "####. #...# #...# ####. #...# #...# ####."u8,
            3 => ".###. #...# #.... #.... #.... #...# .###."u8,
            4 => "####. #...# #...# #...# #...# #...# ####."u8,
            5 => "##### #.... #.... ####. #.... #.... #####"u8,
            6 => "##### #.... #.... ####. #.... #.... #...."u8,
            7 => ".###. #...# #.... #.### #...# #...# .####"u8,
            8 => "#...# #...# #...# ##### #...# #...# #...#"u8,
            9 => ".###. ..#.. ..#.. ..#.. ..#.. ..#.. .###."u8,
            10 => "..### ...#. ...#. ...#. ...#. #..#. .##.."u8,
            11 => "#...# #..#. #.#.. ##... #.#.. #..#. #...#"u8,
            12 => "#.... #.... #.... #.... #.... #.... #####"u8,
            13 => "#...# ##.## #.#.# #.#.# #...# #...# #...#"u8,
            14 => "#...# #...# ##..# #.#.# #..## #...# #...#"u8,
            15 => ".###. #...# #...# #...# #...# #...# .###."u8,
            16 => "####. #...# #...# ####. #.... #.... #...."u8,
            17 => ".###. #...# #...# #...# #.#.# #..#. .##.#"u8,
            18 => "####. #...# #...# ####. #.#.. #..#. #...#"u8,
            19 => ".#### #.... #.... .###. ....# ....# ####."u8,
            20 => "##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#.."u8,
            21 => "#...# #...# #...# #...# #...# #...# .###."u8,
            22 => "#...# #...# #...# #...# #...# .#.#. ..#.."u8,
            23 => "#...# #...# #...# #.#.# #.#.# #.#.# .#.#."u8,
            24 => "#...# #...# .#.#. ..#.. .#.#. #...# #...#"u8,
            25 => "#...# #...# .#.#. ..#.. ..#.. ..#.. ..#.."u8,
            26 => "##### ....# ...#. ..#.. .#... #.... #####"u8,
            27 => ".###. #...# #..## #.#.# ##..# #...# .###."u8,
            28 => "..#.. .##.. ..#.. ..#.. ..#.. ..#.. .###."u8,
            29 => ".###. #...# ....# ...#. ..#.. .#... #####"u8,
            30 => "##### ...#. ..#.. ...#. ....# #...# .###."u8,
            31 => "...#. ..##. .#.#. #..#. ##### ...#. ...#."u8,
            32 => "##### #.... ####. ....# ....# #...# .###."u8,
            33 => "..##. .#... #.... ####. #...# #...# .###."u8,
            34 => "##### ....# ...#. ..#.. .#... .#... .#..."u8,
            35 => ".###. #...# #...# .###. #...# #...# .###."u8,
            36 => ".###. #...# #...# .#### ....# ...#. .##.."u8,
            37 => "..... ..... ..... ..... ..... .##.. .##.."u8,
            38 => "..... .##.. .##.. ..... .##.. .##.. ....."u8,
            39 => "##... ##..# ...#. ..#.. .#... #..## ...##"u8,
            40 => "..... ..... ..... ##### ..... ..... ....."u8,
            41 => ".##.. #..#. #..#. .##.. ..... ..... ....."u8,
            _ => "..... ..... ..... ..... ..... ..... ....."u8
        };
    }

    public static ulong GetPixels(int glyph)
    {
        var shape = GetShape(glyph);
        var pixels = 0ul;
        for (var row = 0; row < Height; row++)
        {
            for (var column = 0; column < Width; column++)
            {
                if (shape[(row * (Width + 1)) + column] == (byte)'#')
                {
                    pixels |= 1ul << ((row * Width) + column);
                }
            }
        }

        return pixels;
    }
}
