// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetFontTests
{
    private const string Characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.:%-°";

    [Fact]
    public void EachCharacterHasItsOwnGlyph()
    {
        var glyphs = Characters.Select(static character => PlanetFont.GetGlyph(new Rune(character))).ToArray();

        Assert.DoesNotContain(PlanetFont.Space, glyphs);
        Assert.Equal(glyphs.Length, glyphs.Distinct().Count());
        Assert.Equal(PlanetFont.GlyphCount, glyphs.Length + 1);
        Assert.Equal(PlanetFont.GetGlyph(new Rune('A')), PlanetFont.GetGlyph(new Rune('a')));
        Assert.Equal(PlanetFont.Space, PlanetFont.GetGlyph(new Rune('?')));
    }

    [Fact]
    public void EachGlyphIsFiveBySevenPixels()
    {
        for (var glyph = 0; glyph < PlanetFont.GlyphCount; glyph++)
        {
            var rows = Encoding.UTF8.GetString(PlanetFont.GetShape(glyph)).Split(' ');

            Assert.Equal(PlanetFont.Height, rows.Length);
            Assert.All(rows, static row => Assert.Matches("^[#.]{5}$", row));
            Assert.Equal(glyph != PlanetFont.Space, PlanetFont.GetPixels(glyph) != 0);
        }
    }

    [Fact]
    public void PixelsGoAlongEachRowFromTheTop()
    {
        var pixels = PlanetFont.GetPixels(PlanetFont.GetGlyph(new Rune('T')));

        Assert.Equal(0b11111ul, pixels & 0b11111ul);
        Assert.Equal(0b00100ul, (pixels >> PlanetFont.Width) & 0b11111ul);
    }
}
