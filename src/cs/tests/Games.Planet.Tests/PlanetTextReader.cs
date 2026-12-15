// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Games.Planet.Tests;

internal static class PlanetTextReader
{
    private const string Characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.:%-°";

    public static string ReadRow(in PlanetText text, int row)
    {
        var line = new StringBuilder();
        foreach (var character in text.Characters.ToArray().Where(character => character.Row == row))
        {
            while (line.Length < character.Column)
            {
                _ = line.Append(' ');
            }

            _ = line.Append(Characters.Single(letter => PlanetFont.GetGlyph(new Rune(letter)) == character.Glyph));
        }

        return line.ToString();
    }
}
