// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Text;

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetText
{
    public const int Capacity = 512;

    private readonly ArrayFixed<PlanetCharacter> _characters;

    private PlanetText(ArrayFixed<PlanetCharacter> characters)
    {
        _characters = characters;
    }

    public ReadOnlySpan<PlanetCharacter> Characters => _characters.AsSpan();

    public static PlanetText Create()
    {
        return new PlanetText(ArrayFixed.Create<PlanetCharacter>(Memory.Allocator, Capacity));
    }

    public void Clear()
    {
        _characters.Clear();
    }

    public void Write(
        int column,
        int row,
        ReadOnlySpan<byte> utf8)
    {
        var remaining = utf8;
        while (!remaining.IsEmpty && Rune.DecodeFromUtf8(remaining, out var rune, out var length) == OperationStatus.Done)
        {
            var glyph = PlanetFont.GetGlyph(rune);
            if (glyph != PlanetFont.Space && _characters.Count < Capacity)
            {
                var character = new PlanetCharacter
                {
                    Column = column,
                    Row = row,
                    Glyph = glyph
                };
                _ = _characters.Add(character);
            }

            column++;
            remaining = remaining[length..];
        }
    }

    public void Destroy()
    {
        _characters.Destroy();
    }
}
