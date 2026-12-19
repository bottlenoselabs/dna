// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace bottlenoselabs.Assetyard;

internal static class FontCooker
{
    public const string CookedExtension = ".font";
    public const int GlyphWidth = 7;
    public const int GlyphHeight = 12;
    public const int WordsPerGlyph = 3;

    private const string RawExtension = ".font.json";

    public static bool IsFont(string path)
    {
        return path.EndsWith(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static string GetCookedPath(string relativePath)
    {
        return relativePath[..^RawExtension.Length] + CookedExtension;
    }

    public static bool Cook(
        string rawPath,
        string cookedPath)
    {
        Dictionary<string, int[]>? rows;
        try
        {
            rows = JsonSerializer.Deserialize<Dictionary<string, int[]>>(File.ReadAllText(rawPath, Encoding.UTF8));
        }
        catch (JsonException exception)
        {
            Console.Error.WriteLine($"assetyard: The font '{rawPath}' isn't JSON that maps each character to its rows: {exception.Message}");
            return false;
        }

        if (rows == null || rows.Count == 0)
        {
            Console.Error.WriteLine($"assetyard: The font '{rawPath}' has no characters.");
            return false;
        }

        var glyphs = new SortedDictionary<int, uint[]>();
        foreach (var (character, glyphRows) in rows)
        {
            if (!TryGetCodePoint(character, out var codePoint))
            {
                Console.Error.WriteLine($"assetyard: The font '{rawPath}' has '{character}', which isn't one character.");
                return false;
            }

            if (!TryGetBits(glyphRows, out var bits))
            {
                Console.Error.WriteLine($"assetyard: The character '{character}' in the font '{rawPath}' needs {GlyphHeight} rows of at most {GlyphWidth} pixels.");
                return false;
            }

            glyphs[codePoint] = bits;
        }

        var bytes = new byte[(3 + (glyphs.Count * (1 + WordsPerGlyph))) * sizeof(uint)];
        var span = bytes.AsSpan();
        BinaryPrimitives.WriteInt32LittleEndian(span, GlyphWidth);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], GlyphHeight);
        BinaryPrimitives.WriteInt32LittleEndian(span[8..], glyphs.Count);
        var codePointsOffset = 12;
        var bitsOffset = codePointsOffset + (glyphs.Count * sizeof(int));
        var index = 0;
        foreach (var (codePoint, bits) in glyphs)
        {
            BinaryPrimitives.WriteInt32LittleEndian(span[(codePointsOffset + (index * sizeof(int)))..], codePoint);
            for (var word = 0; word < WordsPerGlyph; word++)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(span[(bitsOffset + (((index * WordsPerGlyph) + word) * sizeof(uint)))..], bits[word]);
            }

            index++;
        }

        File.WriteAllBytes(cookedPath, bytes);
        return true;
    }

    private static bool TryGetCodePoint(string character, out int codePoint)
    {
        codePoint = 0;
        var status = Rune.DecodeFromUtf16(character, out var rune, out var length);
        if (status != System.Buffers.OperationStatus.Done || length != character.Length)
        {
            return false;
        }

        codePoint = rune.Value;
        return true;
    }

    private static bool TryGetBits(int[]? rows, out uint[] bits)
    {
        bits = new uint[WordsPerGlyph];
        if (rows == null || rows.Length != GlyphHeight)
        {
            return false;
        }

        for (var row = 0; row < GlyphHeight; row++)
        {
            if (rows[row] < 0 || rows[row] >= 1 << GlyphWidth)
            {
                return false;
            }

            for (var column = 0; column < GlyphWidth; column++)
            {
                if ((rows[row] & (1 << column)) != 0)
                {
                    var bit = (row * GlyphWidth) + column;
                    bits[bit / 32] |= 1u << (bit % 32);
                }
            }
        }

        return true;
    }
}
