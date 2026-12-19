// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace bottlenoselabs.Assetyard;

internal static class FontCooker
{
    public const string CookedExtension = ".font";
    public const int EmSize = 32;
    public const int DistanceRange = 4;
    public const int HeaderSize = (5 * sizeof(int)) + (2 * sizeof(float));
    public const int GlyphSize = sizeof(float) + (6 * sizeof(ushort));
    public const int BytesPerPixel = 4;
    public const int LargestSide = 4096;

    private const string SettingsExtension = ".font.json";
    private const string OutlinesExtension = ".ttf";
    private const string CharactersName = "characters";
    private const float Padding = (DistanceRange / 2f) + 0.5f;

    public static bool IsSettings(string path)
    {
        return path.EndsWith(SettingsExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsOutlines(string path)
    {
        return path.EndsWith(OutlinesExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static string GetCookedPath(string settingsPath)
    {
        return settingsPath[..^SettingsExtension.Length] + CookedExtension;
    }

    public static string GetOutlinesPath(string settingsPath)
    {
        return settingsPath[..^SettingsExtension.Length] + OutlinesExtension;
    }

    public static string GetSettingsPath(string outlinesPath)
    {
        return outlinesPath[..^OutlinesExtension.Length] + SettingsExtension;
    }

    public static bool IsUpToDate(string settingsPath, string cookedPath)
    {
        var outlinesPath = GetOutlinesPath(settingsPath);
        if (!File.Exists(cookedPath) || !File.Exists(outlinesPath))
        {
            return false;
        }

        var cookedTime = File.GetLastWriteTimeUtc(cookedPath);
        return cookedTime >= File.GetLastWriteTimeUtc(settingsPath) && cookedTime >= File.GetLastWriteTimeUtc(outlinesPath);
    }

    public static bool Cook(string settingsPath, string cookedPath)
    {
        var outlinesPath = GetOutlinesPath(settingsPath);
        if (!File.Exists(outlinesPath))
        {
            Console.Error.WriteLine($"assetyard: The font settings '{settingsPath}' need the font '{Path.GetFileName(outlinesPath)}' beside them.");
            return false;
        }

        if (!TryReadCharacters(settingsPath, out var codePoints))
        {
            return false;
        }

        if (!TrueTypeReader.TryRead(File.ReadAllBytes(outlinesPath), out var font, out var problem))
        {
            Console.Error.WriteLine($"assetyard: The font '{outlinesPath}' {problem}.");
            return false;
        }

        var glyphs = new List<FontGlyph>();
        foreach (var codePoint in codePoints)
        {
            if (!font.TryGetGlyph(codePoint, out var glyphIndex))
            {
                Console.Error.WriteLine($"assetyard: The font '{outlinesPath}' has no '{new Rune(codePoint)}' (U+{codePoint:X4}), which '{Path.GetFileName(settingsPath)}' asks for.");
                return false;
            }

            var glyph = new FontGlyph
            {
                CodePoint = codePoint,
                Advance = (float)font.GetAdvance(glyphIndex) / font.UnitsPerEm
            };
            if (!TrueTypeOutline.TryRead(
                font,
                glyphIndex,
                glyph.Shape,
                out problem))
            {
                Console.Error.WriteLine($"assetyard: The font '{outlinesPath}' {problem}.");
                return false;
            }

            SetCell(glyph, (float)EmSize / font.UnitsPerEm);
            glyphs.Add(glyph);
        }

        if (!TryPlace(
            glyphs,
            out var width,
            out var height))
        {
            Console.Error.WriteLine($"assetyard: The font settings '{settingsPath}' ask for more characters than fit in an atlas of {LargestSide} by {LargestSide} pixels.");
            return false;
        }

        var bytes = new byte[HeaderSize + (glyphs.Count * (sizeof(int) + GlyphSize)) + (width * height * BytesPerPixel)];
        var header = bytes.AsSpan(0, HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(header, glyphs.Count);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], width);
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], height);
        BinaryPrimitives.WriteInt32LittleEndian(header[12..], EmSize);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], DistanceRange);
        BinaryPrimitives.WriteSingleLittleEndian(header[20..], (float)font.Ascender / font.UnitsPerEm);
        BinaryPrimitives.WriteSingleLittleEndian(header[24..], (float)font.Descender / font.UnitsPerEm);
        var codePointsOffset = HeaderSize;
        var glyphsOffset = codePointsOffset + (glyphs.Count * sizeof(int));
        var pixelsOffset = glyphsOffset + (glyphs.Count * GlyphSize);
        for (var index = 0; index < glyphs.Count; index++)
        {
            var glyph = glyphs[index];
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(codePointsOffset + (index * sizeof(int))), glyph.CodePoint);
            WriteGlyph(glyph, bytes.AsSpan(glyphsOffset + (index * GlyphSize), GlyphSize));
        }

        var unitsPerTexel = (float)font.UnitsPerEm / EmSize;
        _ = Parallel.For(0, glyphs.Count, index => WriteCell(
            glyphs[index],
            unitsPerTexel,
            bytes.AsSpan(pixelsOffset),
            width));
        File.WriteAllBytes(cookedPath, bytes);
        return true;
    }

    public static byte GetValue(
        Shape shape,
        Vector2 texel,
        float unitsPerTexel)
    {
        var texelCenter = texel + new Vector2(0.5f);
        var point = new Vector2(texelCenter.X, -texelCenter.Y) * unitsPerTexel;
        var texelsOutside = ShapeDistance.GetDistance([shape], point) / unitsPerTexel;
        return ShapeDistance.GetValue(texelsOutside, DistanceRange);
    }

    public static bool TryPlace(
        List<FontGlyph> glyphs,
        out int width,
        out int height)
    {
        var area = 0L;
        var widest = 1;
        foreach (var glyph in glyphs)
        {
            area += glyph.Width * glyph.Height;
            widest = Math.Max(widest, glyph.Width);
        }

        var squareSide = (uint)Math.Ceiling(Math.Sqrt(area));
        width = (int)BitOperations.RoundUpToPowerOf2(Math.Max(squareSide, (uint)widest));
        var tallestFirst = new List<FontGlyph>(glyphs);
        tallestFirst.Sort((first, second) => first.Height != second.Height ? second.Height.CompareTo(first.Height) : first.CodePoint.CompareTo(second.CodePoint));
        var x = 0;
        var y = 0;
        var rowHeight = 0;
        foreach (var glyph in tallestFirst)
        {
            if (x + glyph.Width > width)
            {
                x = 0;
                y += rowHeight;
                rowHeight = 0;
            }

            glyph.X = x;
            glyph.Y = y;
            x += glyph.Width;
            rowHeight = Math.Max(rowHeight, glyph.Height);
        }

        height = Math.Max(y + rowHeight, 1);
        return width <= LargestSide && height <= LargestSide;
    }

    private static bool TryReadCharacters(string settingsPath, out SortedSet<int> codePoints)
    {
        codePoints = [];
        string? characters = null;
        try
        {
            var settings = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(settingsPath, Encoding.UTF8));
            _ = settings?.TryGetValue(CharactersName, out characters);
        }
        catch (JsonException exception)
        {
            Console.Error.WriteLine($"assetyard: The font settings '{settingsPath}' aren't JSON such as {{\"{CharactersName}\": \"ABC\"}}: {exception.Message}");
            return false;
        }

        if (string.IsNullOrEmpty(characters))
        {
            Console.Error.WriteLine($"assetyard: The font settings '{settingsPath}' need the characters to cook, such as {{\"{CharactersName}\": \"ABC\"}}.");
            return false;
        }

        foreach (var rune in characters.EnumerateRunes())
        {
            _ = codePoints.Add(rune.Value);
        }

        return true;
    }

    private static void SetCell(FontGlyph glyph, float texelsPerUnit)
    {
        var least = new Vector2(float.MaxValue);
        var most = new Vector2(float.MinValue);
        foreach (var subpath in glyph.Shape.Subpaths)
        {
            foreach (var point in subpath.Points)
            {
                least = Vector2.Min(least, point);
                most = Vector2.Max(most, point);
            }
        }

        if (least.X > most.X)
        {
            return;
        }

        glyph.Left = (int)MathF.Floor((least.X * texelsPerUnit) - Padding);
        glyph.Top = (int)MathF.Floor((-most.Y * texelsPerUnit) - Padding);
        var right = (int)MathF.Ceiling((most.X * texelsPerUnit) + Padding);
        var bottom = (int)MathF.Ceiling((-least.Y * texelsPerUnit) + Padding);
        glyph.Width = right - glyph.Left;
        glyph.Height = bottom - glyph.Top;
    }

    private static void WriteGlyph(FontGlyph glyph, Span<byte> bytes)
    {
        BinaryPrimitives.WriteSingleLittleEndian(bytes, glyph.Advance);
        BinaryPrimitives.WriteInt16LittleEndian(bytes[4..], (short)glyph.Left);
        BinaryPrimitives.WriteInt16LittleEndian(bytes[6..], (short)glyph.Top);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[8..], (ushort)glyph.X);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[10..], (ushort)glyph.Y);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[12..], (ushort)glyph.Width);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[14..], (ushort)glyph.Height);
    }

    private static void WriteCell(
        FontGlyph glyph,
        float unitsPerTexel,
        Span<byte> pixels,
        int width)
    {
        for (var y = 0; y < glyph.Height; y++)
        {
            for (var x = 0; x < glyph.Width; x++)
            {
                var pixel = pixels.Slice((((glyph.Y + y) * width) + glyph.X + x) * BytesPerPixel, BytesPerPixel);
                pixel.Fill(GetValue(glyph.Shape, new Vector2(glyph.Left + x, glyph.Top + y), unitsPerTexel));
            }
        }
    }
}
