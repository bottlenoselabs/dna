// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class UiTextTests : IDisposable
{
    private const int Size = 96;
    private const int Advance = 7;
    private const int LineHeight = 16;
    private const int Baseline = 10;
    private const int CharactersPerImage = 6;
    private const uint Red = 0xFF0000FF;
    private const uint Black = 0xFF000000;
    private const uint Inked = 240;
    private const uint Bare = 15;

    private static readonly Color RedColor = new(255, 0, 0);
    private static readonly Color WhiteColor = new(255, 255, 255);
    private static readonly Vector2 Inset = new(1, 1);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public UiTextTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void WhenTextIsDrawnAtAScale_ThenItIsFromItsCharactersCellsInTheFontsAtlas(int scale)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var expected = UiTestFont.Read().Draw(
            Inset,
            "Hg₂"u8,
            UiTextStyle.Value,
            scale,
            Size);
        UiTestFrame.Begin(Size, Size, scale);

        AddValue(Inset, "Hg₂"u8, WhiteColor);

        UiTestFont.AssertDrawn(
            expected,
            DrawAndRead(),
            Size,
            UiTestFont.GetLargestDifference(UiTextStyle.Value, scale));
        Assert.Contains(expected, inked => inked > 127);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenEachCharacterOfTheFontIsDrawn_ThenItIsFromItsOwnCell()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var font = UiTestFont.Read();
        var codePoints = UiTestFont.GetCodePoints(UiTextStyle.Value);
        Assert.Equal(391, codePoints.Length);

        for (var first = 0; first < codePoints.Length; first += CharactersPerImage)
        {
            var characters = codePoints.AsSpan(first, Math.Min(CharactersPerImage, codePoints.Length - first));
            var characterTexts = string.Empty;
            foreach (var codePoint in characters)
            {
                characterTexts += char.ConvertFromUtf32(codePoint);
            }

            var text = Encoding.UTF8.GetBytes(characterTexts);
            var expected = font.Draw(
                Inset,
                text,
                UiTextStyle.Value,
                2,
                Size);
            UiTestFrame.Begin(Size, Size, 2);

            AddValue(Inset, text, WhiteColor);

            UiTestFont.AssertDrawn(
                expected,
                DrawAndRead(),
                Size,
                UiTestFont.GetLargestDifference(UiTextStyle.Value, 2));
            for (var character = 0; character < characters.Length; character++)
            {
                var left = (1 + (character * Advance)) * 2;
                var inkedCount = 0;
                for (var pixel = 0; pixel < expected.Length; pixel++)
                {
                    var isInItsColumns = pixel % Size >= left && pixel % Size < left + (Advance * 2);
                    inkedCount += isInItsColumns && expected[pixel] > 127 ? 1 : 0;
                }

                Assert.True(characters[character] == ' ' ? inkedCount == 0 : inkedCount >= 4, $"U+{characters[character]:X4} has ink on {inkedCount} pixels.");
            }
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenALetterIsDrawn_ThenItIsTheRightWayUpAndTheRightWayAround()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 4);

        AddValue(Inset, "L"u8, WhiteColor);

        var pixels = DrawAndRead();
        Assert.InRange(pixels[(20 * Size) + 11] & 0xFF, Inked, 255u);
        Assert.InRange(pixels[(42 * Size) + 11] & 0xFF, Inked, 255u);
        Assert.InRange(pixels[(42 * Size) + 25] & 0xFF, Inked, 255u);
        Assert.InRange(pixels[(20 * Size) + 25] & 0xFF, 0u, Bare);
        Assert.InRange(pixels[(20 * Size) + 6] & 0xFF, 0u, Bare);
        Assert.InRange(pixels[(42 * Size) + 33] & 0xFF, 0u, Bare);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void WhenALetterIsDrawnAtAScale_ThenItStandsOnAWholePixel(int scale)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, scale);

        AddValue(Inset, "L"u8, WhiteColor);

        var pixels = DrawAndRead();
        var footX = (int)(4.6f * scale);
        var belowTheLetter = (1 + Baseline) * scale;
        Assert.InRange(pixels[((belowTheLetter - 1) * Size) + footX] & 0xFF, 200u, 255u);
        Assert.InRange(pixels[(belowTheLetter * Size) + footX] & 0xFF, 0u, Bare);
    }

    [Fact]
    public void WhenALetterWithATailIsDrawn_ThenItReachesBelowTheOthers()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 4);

        AddValue(Inset, "Lp"u8, WhiteColor);

        var pixels = DrawAndRead();
        var belowTheLetters = (1 + Baseline) * 4;
        var inkedCount = 0;
        for (var pixel = belowTheLetters * Size; pixel < pixels.Length; pixel++)
        {
            if ((pixels[pixel] & 0xFF) > 127)
            {
                Assert.InRange(pixel % Size, (1 + Advance) * 4, (1 + (2 * Advance)) * 4);
                Assert.InRange(pixel / Size, belowTheLetters, (1 + LineHeight - 2) * 4);
                inkedCount++;
            }
        }

        Assert.NotEqual(0, inkedCount);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void WhenCharactersAreDrawnAtAScale_ThenEachIsAWholeNumberOfPixelsAfterTheOneBeforeIt(int scale)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, scale);

        AddValue(Inset, "g|g|"u8, WhiteColor);

        var pixels = DrawAndRead();
        var twoCharacters = 2 * Advance * scale;
        var largestDifference = UiTestFont.GetLargestDifference(UiTextStyle.Value, scale);
        var inkedCount = 0;
        for (var pixel = 0; pixel < pixels.Length; pixel++)
        {
            var isInTheFirstTwo = pixel % Size >= scale && pixel % Size < scale + twoCharacters;
            if (isInTheFirstTwo && pixel % Size < Size - twoCharacters)
            {
                var here = (int)(pixels[pixel] & 0xFF);
                var twoCharactersOn = (int)(pixels[pixel + twoCharacters] & 0xFF);
                Assert.InRange(twoCharactersOn - here, -largestDifference, largestDifference);
                inkedCount += here > 127 ? 1 : 0;
            }
        }

        Assert.InRange(inkedCount, 8 * scale, pixels.Length);
    }

    [Fact]
    public void WhenTextWithANewLineIsDrawn_ThenItsNextLineStartsBelowTheFirstCharacter()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 2);

        AddValue(Inset, "ab\ncd"u8, WhiteColor);
        AddValue(Inset + new Vector2(2 * Advance, 0), "cd"u8, WhiteColor);

        var pixels = DrawAndRead();
        var largestDifference = UiTestFont.GetLargestDifference(UiTextStyle.Value, 2);
        var inkedCount = 0;
        for (var pixel = 0; pixel < Size * LineHeight * 2; pixel++)
        {
            var isInTheFirstTwo = pixel % Size >= 2 && pixel % Size < 2 + (2 * Advance * 2);
            if (isInTheFirstTwo)
            {
                var besideTheFirstLine = (int)(pixels[pixel + (2 * Advance * 2)] & 0xFF);
                var onTheSecondLine = (int)(pixels[pixel + (Size * LineHeight * 2)] & 0xFF);
                Assert.InRange(onTheSecondLine - besideTheFirstLine, -largestDifference, largestDifference);
                inkedCount += onTheSecondLine > 127 ? 1 : 0;
            }
        }

        Assert.InRange(inkedCount, 16, pixels.Length);
    }

    [Fact]
    public void WhenTextIsDrawnInAColor_ThenItHasThatColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 4);

        AddValue(Inset, "L"u8, RedColor);

        var pixels = DrawAndRead();
        Assert.Equal(Red, pixels[(20 * Size) + 11]);
        Assert.Equal(Black, pixels[(20 * Size) + 25]);
    }

    [Fact]
    public void GivenAClip_WhenTextIsDrawn_ThenWhatIsOutsideTheClipIsLeftOut()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 4);

        var aboveTheFoot = new UiRectangle { Size = new Vector2(Size, 8) };
        Ui.PushClip(aboveTheFoot);
        AddValue(Inset, "L"u8, WhiteColor);
        Ui.PopClip();

        var pixels = DrawAndRead();
        Assert.InRange(pixels[(20 * Size) + 11] & 0xFF, Inked, 255u);
        Assert.Equal(Black, pixels[(42 * Size) + 11]);
        Assert.Equal(Black, pixels[(42 * Size) + 25]);
    }

    [Fact]
    public void WhenASpaceIsAdded_ThenItMovesOnWithoutAShape()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        AddValue(Inset, " L L "u8, WhiteColor);

        Assert.Equal(2, Ui.State.Shapes.Count);
        Assert.Equal(Ui.State.Shapes.Items[0].ShapeTopLeft + new Vector2(2 * Advance, 0), Ui.State.Shapes.Items[1].ShapeTopLeft);
    }

    [Fact]
    public void WhenACharacterThatTheFontDoesNotHaveIsAdded_ThenItIsAQuestionMarkAndOneWarning()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        AddValue(Inset, "≈"u8, WhiteColor);
        AddValue(Inset, "≈語"u8, WhiteColor);
        AddValue(Inset, "?"u8, WhiteColor);

        var quads = Ui.State.Shapes.Items;
        Assert.Equal(4, quads.Length);
        Assert.Equal(UiFont.GetCell(UiTextStyle.Value, '?'), quads[0].KindValues);
        Assert.Equal(quads[3].KindValues, quads[0].KindValues);
        Assert.Equal(quads[3].ShapeTopLeft, quads[0].ShapeTopLeft);
        Assert.Equal(new Vector2(2 * Advance, 12), Ui.MeasureText("≈語"u8, UiTextStyle.Value));
        var warning = Assert.Single(LogMessages.Messages);
        Assert.Contains("U+2248", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTextWithABrokenCharacterIsAdded_ThenAQuestionMarkIsInItsPlaceAndTheRestIsDrawn()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        ReadOnlySpan<byte> broken = [(byte)'A', 0xE2, 0x82, (byte)'B'];

        AddValue(Inset, broken, WhiteColor);

        AddValue(Inset, "A?B"u8, WhiteColor);
        var quads = Ui.State.Shapes.Items;
        Assert.Equal(6, quads.Length);
        for (var index = 0; index < 3; index++)
        {
            Assert.Equal(quads[index + 3].KindValues, quads[index].KindValues);
            Assert.Equal(quads[index + 3].ShapeTopLeft, quads[index].ShapeTopLeft);
        }
    }

    [Fact]
    public void WhenBrokenTextAndAMissingCharacterAreAdded_ThenEachHasAWarningOfItsOwn()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        ReadOnlySpan<byte> broken = [(byte)'A', 0xE2, 0x82, (byte)'B'];

        AddValue(Inset, broken, WhiteColor);
        AddValue(Inset, broken, WhiteColor);
        AddValue(Inset, "≈"u8, WhiteColor);

        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.Contains("broken characters", LogMessages.Messages[0], StringComparison.Ordinal);
        Assert.DoesNotContain("fonts", LogMessages.Messages[0], StringComparison.Ordinal);
        Assert.Contains("U+2248", LogMessages.Messages[1], StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTextWithABrokenCharacterIsMeasured_ThenAllOfItCounts()
    {
        InitializeOrSkip();
        ReadOnlySpan<byte> broken = [(byte)'A', 0xE2, 0x82, (byte)'B'];

        var size = Ui.MeasureText(broken, UiTextStyle.Value);
        var fittingCount = Ui.CountBytesThatFit(
            broken,
            UiTextStyle.Value,
            size.X,
            out var fittedWidth);

        Assert.Equal(new Vector2(3 * Advance, 12), size);
        Assert.Equal(broken.Length, fittingCount);
        Assert.Equal(size.X, fittedWidth);
    }

    [Fact]
    public void WhenAPrintableCharactersGlyphIsLookedUp_ThenItIsNotTheUnknownOne()
    {
        InitializeOrSkip();
        var unknown = UiFont.GetCell(UiTextStyle.Value, '?');

        for (var character = ' '; character <= '~'; character++)
        {
            var glyph = UiFont.GetCell(UiTextStyle.Value, character);
            Assert.True(character == '?' || glyph != unknown, $"'{character}' has no glyph.");
            Assert.True(character == ' ' || glyph.Z > glyph.X, $"'{character}' has no cell.");
        }

        Assert.NotEqual(unknown, UiFont.GetCell(UiTextStyle.Value, '°'));
        Assert.NotEqual(unknown, UiFont.GetCell(UiTextStyle.Value, 'µ'));
        Assert.NotEqual(unknown, UiFont.GetCell(UiTextStyle.Value, '²'));
        Assert.NotEqual(unknown, UiFont.GetCell(UiTextStyle.Value, '₂'));
        Assert.NotEqual(unknown, UiFont.GetCell(UiTextStyle.Value, '×'));
        Assert.NotEqual(unknown, UiFont.GetCell(UiTextStyle.Value, 'я'));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenTextIsMeasured_ThenItIsAsWideAsItsWidestLineAndAsTallAsItsLines()
    {
        InitializeOrSkip();

        Assert.Equal(new Vector2(2 * Advance, LineHeight + 12), Ui.MeasureText("Ab\nc"u8, UiTextStyle.Value));
        Assert.Equal(new Vector2(3 * Advance, LineHeight + 12), Ui.MeasureText("A\nbcd"u8, UiTextStyle.Value));
        Assert.Equal(new Vector2(Advance, 12), Ui.MeasureText("x"u8, UiTextStyle.Value));
        Assert.Equal(new Vector2(0, LineHeight + 12), Ui.MeasureText("\n"u8, UiTextStyle.Value));
        Assert.Equal(Vector2.Zero, Ui.MeasureText(default, UiTextStyle.Value));
    }

    [Fact]
    public void WhenEachCharacterOfTheFontIsMeasured_ThenItIsAsWideAsTheOthersSoThatColumnsLineUp()
    {
        InitializeOrSkip();

        foreach (var codePoint in UiTestFont.GetCodePoints(UiTextStyle.Value))
        {
            var text = Encoding.UTF8.GetBytes(char.ConvertFromUtf32(codePoint));
            Assert.Equal(new Vector2(Advance, 12), Ui.MeasureText(text, UiTextStyle.Value));
        }
    }

    [Fact]
    public void GivenAUiThatIsNotInitialized_WhenTextIsMeasured_ThenItHasNoSize()
    {
        Assert.Equal(Vector2.Zero, Ui.MeasureText("Ab\nc"u8, UiTextStyle.Value));

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAUiThatIsNotInitialized_WhenTextIsAdded_ThenItIsNotAProblem()
    {
        AddValue(Inset, "Ab\nc"u8, WhiteColor);

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenTheCookedFontIsRead_ThenItHasItsNumbers()
    {
        var isRead = UiFont.TryRead(UiTestFont.ReadFile(UiFontFace.Mono), out var header);

        Assert.True(isRead);
        Assert.Equal(391, header.GlyphCount);
        Assert.Equal(512, header.Width);
        Assert.Equal(480, header.Height);
        Assert.Equal(32, header.EmSize);
        Assert.Equal(4, header.DistanceRange);
        Assert.Equal(1.025f, header.Ascender);
        Assert.Equal(-0.275f, header.Descender);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 1025)]
    [InlineData(4, 0)]
    [InlineData(4, 4097)]
    [InlineData(8, 0)]
    [InlineData(8, 4097)]
    [InlineData(8, 479)]
    [InlineData(12, 0)]
    [InlineData(16, 0)]
    [InlineData(28, 127)]
    [InlineData(32, 31)]
    public void GivenAFontWithANumberThatCannotBe_WhenItIsRead_ThenItFails(int offset, int value)
    {
        var bytes = UiTestFont.ReadFile(UiFontFace.Mono);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), value);

        var isRead = UiFont.TryRead(bytes, out _);

        Assert.False(isRead);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(27)]
    [InlineData(28)]
    [InlineData(5000)]
    [InlineData(-1)]
    public void GivenAFontThatIsCutShort_WhenItIsRead_ThenItFails(int length)
    {
        var bytes = UiTestFont.ReadFile(UiFontFace.Mono);

        var isRead = UiFont.TryRead(bytes.AsSpan(0, length < 0 ? bytes.Length + length : length), out _);

        Assert.False(isRead);
    }

    [Fact]
    public void GivenAFontWithMoreBytesThanItsAtlas_WhenItIsRead_ThenItFails()
    {
        byte[] bytes = [.. UiTestFont.ReadFile(UiFontFace.Mono), 0];

        var isRead = UiFont.TryRead(bytes, out _);

        Assert.False(isRead);
    }

    [Fact]
    public void GivenAFontWithACellOutsideItsAtlas_WhenItIsRead_ThenItFails()
    {
        var bytes = UiTestFont.ReadFile(UiFontFace.Mono);
        var glyphsOffset = 28 + (391 * sizeof(int));
        var cellYOffset = glyphsOffset + (33 * 16) + 10;
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(cellYOffset), 470);

        var isRead = UiFont.TryRead(bytes, out _);

        Assert.False(isRead);
    }

    private static void AddValue(
        Vector2 position,
        ReadOnlySpan<byte> utf8,
        Color color)
    {
        Ui.AddText(
            position,
            utf8,
            UiTextStyle.Value,
            color);
    }

    private void InitializeOrSkip()
    {
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = Gpu.CreateTimeline().Value;
        _commandPool = Gpu.CreateCommandPool().Value;
        _color = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var ui = Ui.Initialize(GpuPixelFormat.Rgba8Unorm);
        Assert.False(ui.IsError);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Color(0, 0, 0)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        _completionValue++;
        Gpu.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        return UiTestPixels.Read(_color, Size);
    }
}
