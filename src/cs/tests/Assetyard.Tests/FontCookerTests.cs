// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class FontCookerTests : IDisposable
{
    private const string Ascii = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
    private const byte Half = 128;

    private static readonly string DnaFolder = Path.Combine(Cooker.DnaAssetsFolder, "Ui");
    private static readonly string DnaSettings = Path.Combine(DnaFolder, "IBMPlexMono-Regular.font.json");
    private static readonly string DnaOutlines = Path.Combine(DnaFolder, "IBMPlexMono-Regular.ttf");
    private static readonly byte[] DnaFont = CookOnce(DnaSettings);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void TheUisFontCooksEveryCharacterThatItsSettingsAskFor()
    {
        var font = new CookedFont(DnaFont);

        Assert.Equal(391, font.GlyphCount);
        Assert.Equal(FontCooker.EmSize, font.EmSize);
        Assert.Equal(FontCooker.DistanceRange, font.DistanceRange);
        Assert.Equal(1.025f, font.Ascender, 4);
        Assert.Equal(-0.275f, font.Descender, 4);
        Assert.InRange(font.Width, 1, 512);
        Assert.InRange(font.Height, 1, 512);
        Assert.Equal(font.PixelsOffset + (font.Width * font.Height * FontCooker.BytesPerPixel), DnaFont.Length);
        Assert.Equal(' ', font.GetCodePoint(0));
        for (var index = 1; index < font.GlyphCount; index++)
        {
            Assert.True(font.GetCodePoint(index - 1) < font.GetCodePoint(index));
        }
    }

    [Theory]
    [InlineData("IBMPlexSans-Regular", 0.641f)]
    [InlineData("IBMPlexSans-SemiBold", 0.672f)]
    public void TheUisOtherFontsCookTheSameCharactersWithTheirOwnWidths(string name, float advanceOfAnA)
    {
        var mono = new CookedFont(DnaFont);

        var font = new CookedFont(Cook(Path.Combine(DnaFolder, name + ".font.json")));

        Assert.Equal(mono.GlyphCount, font.GlyphCount);
        Assert.Equal(mono.EmSize, font.EmSize);
        Assert.Equal(mono.DistanceRange, font.DistanceRange);
        Assert.Equal(mono.Ascender, font.Ascender, 4);
        Assert.Equal(mono.Descender, font.Descender, 4);
        Assert.InRange(font.Width, 1, 512);
        Assert.InRange(font.Height, 1, 1024);
        for (var index = 0; index < font.GlyphCount; index++)
        {
            Assert.Equal(mono.GetCodePoint(index), font.GetCodePoint(index));
        }

        Assert.Equal(advanceOfAnA, font.FindGlyph('A').Advance, 3);
    }

    [Fact]
    public void AGlyphsCellHoldsItsOutlineAndHowFarItsDistancesReach()
    {
        var font = new CookedFont(DnaFont);

        var glyph = font.FindGlyph('A');

        Assert.Equal(0.6f, glyph.Advance, 4);
        Assert.Equal(-2, glyph.Left);
        Assert.Equal(-25, glyph.Top);
        Assert.Equal(23, glyph.Width);
        Assert.Equal(28, glyph.Height);
    }

    [Fact]
    public void ASpaceHasAnAdvanceAndNoCell()
    {
        var font = new CookedFont(DnaFont);

        var glyph = font.FindGlyph(' ');

        Assert.Equal(0.6f, glyph.Advance, 4);
        Assert.Equal(0, glyph.Width);
        Assert.Equal(0, glyph.Height);
    }

    [Fact]
    public void CellsAreInTheAtlasAndDontOverlap()
    {
        var font = new CookedFont(DnaFont);
        var owners = new int[font.Width * font.Height];

        for (var index = 0; index < font.GlyphCount; index++)
        {
            var glyph = font.GetGlyph(index);
            Assert.InRange(glyph.X + glyph.Width, 0, font.Width);
            Assert.InRange(glyph.Y + glyph.Height, 0, font.Height);
            for (var texel = 0; texel < glyph.Width * glyph.Height; texel++)
            {
                var x = glyph.X + (texel % glyph.Width);
                var y = glyph.Y + (texel / glyph.Width);
                Assert.Equal(0, owners[(y * font.Width) + x]);
                owners[(y * font.Width) + x] = index + 1;
            }
        }
    }

    [Fact]
    public void ACellsEdgeIsOutsideItsGlyphByHalfTheRangeSoThatItsNeighborsDontShow()
    {
        var font = new CookedFont(DnaFont);

        for (var index = 0; index < font.GlyphCount; index++)
        {
            var glyph = font.GetGlyph(index);
            var hasInk = false;
            for (var texel = 0; texel < glyph.Width * glyph.Height; texel++)
            {
                var x = texel % glyph.Width;
                var y = texel / glyph.Width;
                var value = font.GetValue(glyph, x, y);
                var isOnEdge = x == 0 || y == 0 || x == glyph.Width - 1 || y == glyph.Height - 1;
                Assert.True(!isOnEdge || value == 0, $"U+{font.GetCodePoint(index):X4} has {value} on its cell's edge at {x}, {y}.");
                hasInk |= value > Half;
            }

            Assert.Equal(glyph.Width > 0, hasInk);
        }
    }

    [Fact]
    public void ADistanceIsInEveryChannelOfItsPixel()
    {
        var font = new CookedFont(DnaFont);

        for (var pixel = font.PixelsOffset; pixel < DnaFont.Length; pixel += FontCooker.BytesPerPixel)
        {
            Assert.Equal([DnaFont[pixel], DnaFont[pixel], DnaFont[pixel]], DnaFont[(pixel + 1)..(pixel + FontCooker.BytesPerPixel)]);
        }
    }

    [Theory]
    [InlineData(-2.5f, 0)]
    [InlineData(-1.5f, 64)]
    [InlineData(-0.5f, 128)]
    [InlineData(0.5f, 191)]
    [InlineData(1.5f, 255)]
    public void AValueIsHalfOnTheEdgeAndGrowsInwardOverTheRange(float texelX, byte expected)
    {
        var rightOfZero = new Shape { IsFilled = true };
        var subpath = new Subpath { IsClosed = true };
        subpath.Points.AddRange([new Vector2(0, -1000), new Vector2(1000, -1000), new Vector2(1000, 1000), new Vector2(0, 1000)]);
        rightOfZero.Subpaths.Add(subpath);

        Assert.Equal(expected, FontCooker.GetValue(rightOfZero, new Vector2(texelX, 0), 10));
    }

    [Theory]
    [InlineData('A', 300, 235, true)]
    [InlineData('A', 300, 400, false)]
    [InlineData('A', 300, 650, true)]
    [InlineData('o', 300, 258, false)]
    [InlineData('o', 100, 258, true)]
    [InlineData('é', 320, 700, true)]
    public void ACellsTexelsAreMeasuredFromItsGlyphsOutlineWithUpAsUp(
        char character,
        float x,
        float y,
        bool expected)
    {
        var font = new CookedFont(DnaFont);
        var glyph = font.FindGlyph(character);
        var texelsPerUnit = FontCooker.EmSize / 1000f;

        var cellX = (int)MathF.Floor((x * texelsPerUnit) - glyph.Left);
        var cellY = (int)MathF.Floor((-y * texelsPerUnit) - glyph.Top);

        Assert.Equal(expected, font.GetValue(glyph, cellX, cellY) > Half);
    }

    [Theory]
    [InlineData(12, 1, 0.03f)]
    [InlineData(24, 8, 0.02f)]
    [InlineData(32, 8, 0.005f)]
    [InlineData(40, 8, 0.02f)]
    public void TextDrawnFromItsCellsIsCloseToTextDrawnFromItsOutlines(
        int size,
        int glyphSpacing,
        float largestMeanError)
    {
        var font = new CookedFont(DnaFont);
        Assert.True(TrueTypeReader.TryRead(File.ReadAllBytes(DnaOutlines), out var outlines, out var problem), problem);
        var errorSum = 0f;
        var inkFromCells = 0f;
        var inkFromOutlines = 0f;
        var inkedCount = 0;
        for (var index = 0; index < font.GlyphCount; index += glyphSpacing)
        {
            var glyph = font.GetGlyph(index);
            var shape = new Shape();
            Assert.True(outlines.TryGetGlyph(font.GetCodePoint(index), out var outline));
            Assert.True(TrueTypeOutline.TryRead(
                outlines,
                outline,
                shape,
                out problem));
            var pixelsPerTexel = (float)size / FontCooker.EmSize;
            var widthInPixels = (int)MathF.Ceiling(glyph.Width * pixelsPerTexel);
            var heightInPixels = (int)MathF.Ceiling(glyph.Height * pixelsPerTexel);
            for (var pixel = 0; pixel < widthInPixels * heightInPixels; pixel++)
            {
                var texel = new Vector2((pixel % widthInPixels) + 0.5f, (pixel / widthInPixels) + 0.5f) / pixelsPerTexel;
                var em = (texel + new Vector2(glyph.Left, glyph.Top)) / FontCooker.EmSize;
                var point = new Vector2(em.X, -em.Y) * outlines.UnitsPerEm;
                var fromOutlines = Math.Clamp(0.5f - (ShapeDistance.GetDistance([shape], point) * size / outlines.UnitsPerEm), 0, 1);
                var fromCells = Math.Clamp(0.5f + ((font.Sample(glyph, texel) - 0.5f) * FontCooker.DistanceRange * pixelsPerTexel), 0, 1);
                inkFromOutlines += fromOutlines;
                inkFromCells += fromCells;
                errorSum += MathF.Abs(fromCells - fromOutlines);
                inkedCount += fromOutlines > 0 || fromCells > 0 ? 1 : 0;
            }
        }

        Assert.InRange(errorSum / inkedCount, 0, largestMeanError);
        Assert.InRange(inkFromCells / inkFromOutlines, 0.95f, 1.05f);
    }

    [Fact]
    public void CellsArePlacedTallestFirstInRowsOfAWidthThatIsAPowerOfTwo()
    {
        var low = CreateGlyph('a', 10, 10);
        var tall = CreateGlyph('b', 10, 30);
        var wide = CreateGlyph('c', 20, 20);
        var blank = CreateGlyph(' ', 0, 0);

        Assert.True(FontCooker.TryPlace(
            [low, tall, wide, blank],
            out var width,
            out var height));

        Assert.Equal((32, 40), (width, height));
        Assert.Equal((0, 0), (tall.X, tall.Y));
        Assert.Equal((10, 0), (wide.X, wide.Y));
        Assert.Equal((0, 30), (low.X, low.Y));
    }

    [Fact]
    public void CellsThatDontFitInTheLargestAtlasArentPlaced()
    {
        var glyphs = Enumerable.Range(0, 10_500).Select(index => CreateGlyph(index, 40, 40)).ToList();

        Assert.True(FontCooker.TryPlace(
            glyphs[..10_000],
            out var width,
            out var height));
        Assert.Equal((4096, 3960), (width, height));
        Assert.False(FontCooker.TryPlace(
            glyphs,
            out _,
            out _));
    }

    [Fact]
    public void CookingAgainGivesTheSameBytes()
    {
        Assert.Equal(DnaFont, Cook(DnaSettings));
    }

    [Fact]
    public void ACharacterAskedForTwiceIsCookedOnce()
    {
        var font = new CookedFont(Cook(WriteFont("{\"characters\": \"bab\"}")));

        Assert.Equal(2, font.GlyphCount);
        Assert.Equal('a', font.GetCodePoint(0));
        Assert.Equal('b', font.GetCodePoint(1));
    }

    [Fact]
    public void FewerCharactersCookIntoASmallerAtlas()
    {
        var font = new CookedFont(Cook(WriteFont("{\"characters\": \"" + Ascii.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"}")));

        Assert.Equal(Ascii.Length, font.GlyphCount);
        Assert.Equal(256, font.Width);
        Assert.InRange(font.Height, 1, 256);
    }

    [Theory]
    [InlineData("Not JSON.")]
    [InlineData("{}")]
    [InlineData("{\"characters\": \"\"}")]
    [InlineData("{\"characters\": 7}")]
    [InlineData("{\"characters\": \"A語\"}")]
    public void SettingsThatDontSayWhichOfTheFontsCharactersToCookFailTheCook(string settings)
    {
        var settingsPath = WriteFont(settings);
        var cookedPath = Path.Combine(_folder.FullName, "cooked.font");

        Assert.False(FontCooker.Cook(settingsPath, cookedPath));
        Assert.False(File.Exists(cookedPath));
    }

    [Fact]
    public void SettingsWithoutAFontBesideThemFailTheCook()
    {
        var settingsPath = Path.Combine(_folder.FullName, "Game.font.json");
        File.WriteAllText(settingsPath, "{\"characters\": \"A\"}");

        Assert.False(FontCooker.Cook(settingsPath, Path.Combine(_folder.FullName, "cooked.font")));
    }

    [Fact]
    public void AFontThatCantBeReadFailsTheCook()
    {
        var settingsPath = Path.Combine(_folder.FullName, "Game.font.json");
        File.WriteAllText(settingsPath, "{\"characters\": \"A\"}");
        File.WriteAllText(Path.Combine(_folder.FullName, "Game.ttf"), "Not a font.");

        Assert.False(FontCooker.Cook(settingsPath, Path.Combine(_folder.FullName, "cooked.font")));
    }

    [Fact]
    public void AFontIsUpToDateUntilItsSettingsOrItsOutlinesChange()
    {
        var settingsPath = WriteFont("{\"characters\": \"A\"}");
        var outlinesPath = FontCooker.GetOutlinesPath(settingsPath);
        var cookedPath = Path.Combine(_folder.FullName, "cooked.font");
        Assert.False(FontCooker.IsUpToDate(settingsPath, cookedPath));

        Assert.True(FontCooker.Cook(settingsPath, cookedPath));
        File.SetLastWriteTimeUtc(cookedPath, DateTime.UtcNow.AddMinutes(1));
        Assert.True(FontCooker.IsUpToDate(settingsPath, cookedPath));

        File.SetLastWriteTimeUtc(settingsPath, DateTime.UtcNow.AddMinutes(2));
        Assert.False(FontCooker.IsUpToDate(settingsPath, cookedPath));

        File.SetLastWriteTimeUtc(cookedPath, DateTime.UtcNow.AddMinutes(3));
        Assert.True(FontCooker.IsUpToDate(settingsPath, cookedPath));

        File.SetLastWriteTimeUtc(outlinesPath, DateTime.UtcNow.AddMinutes(4));
        Assert.False(FontCooker.IsUpToDate(settingsPath, cookedPath));
    }

    [Theory]
    [InlineData("Fonts/Game.font.json", true, false)]
    [InlineData("Fonts/Game.FONT.JSON", true, false)]
    [InlineData("Fonts/Game.ttf", false, true)]
    [InlineData("Fonts/Game.json", false, false)]
    [InlineData("Fonts/Game.font", false, false)]
    public void AFontIsItsSettingsAndItsOutlinesWithTheSameName(
        string path,
        bool isSettings,
        bool isOutlines)
    {
        Assert.Equal(isSettings, FontCooker.IsSettings(path));
        Assert.Equal(isOutlines, FontCooker.IsOutlines(path));
        Assert.Equal("Fonts/Game.font", FontCooker.GetCookedPath("Fonts/Game.font.json"));
        Assert.Equal("Fonts/Game.ttf", FontCooker.GetOutlinesPath("Fonts/Game.font.json"));
        Assert.Equal("Fonts/Game.font.json", FontCooker.GetSettingsPath("Fonts/Game.ttf"));
    }

    private static FontGlyph CreateGlyph(
        int codePoint,
        int width,
        int height)
    {
        return new FontGlyph
        {
            CodePoint = codePoint,
            Width = width,
            Height = height
        };
    }

    private static byte[] CookOnce(string settingsPath)
    {
        var cookedPath = Path.GetTempFileName();
        Assert.True(FontCooker.Cook(settingsPath, cookedPath));
        var bytes = File.ReadAllBytes(cookedPath);
        File.Delete(cookedPath);
        return bytes;
    }

    private string WriteFont(string settings)
    {
        var settingsPath = Path.Combine(_folder.FullName, "Game.font.json");
        File.WriteAllText(settingsPath, settings);
        File.Copy(DnaOutlines, Path.Combine(_folder.FullName, "Game.ttf"));
        return settingsPath;
    }

    private byte[] Cook(string settingsPath)
    {
        var cookedPath = Path.Combine(_folder.FullName, "cooked.font");
        Assert.True(FontCooker.Cook(settingsPath, cookedPath));
        return File.ReadAllBytes(cookedPath);
    }
}
