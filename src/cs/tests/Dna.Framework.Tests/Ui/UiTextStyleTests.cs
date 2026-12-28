// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiTextStyleTests : IDisposable
{
    private const int Size = 128;
    private const int BytesPerPixel = 4;
    private const int EmSize = 32;
    private const int Scale = 2;
    private const uint MostlyInked = 127;

    private static readonly Vector4 WhiteColor = new(1, 1, 1, 1);
    private static readonly Vector2 Inset = new(1, 1);
    private static readonly UiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(8, 8),
        Size = new Vector2(112, 112)
    };

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public UiTextStyleTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(UiTextStyle.Label, 1)]
    [InlineData(UiTextStyle.Label, 2)]
    [InlineData(UiTextStyle.Value, 1)]
    [InlineData(UiTextStyle.Value, 2)]
    [InlineData(UiTextStyle.Body, 1)]
    [InlineData(UiTextStyle.Body, 2)]
    [InlineData(UiTextStyle.Heading, 1)]
    [InlineData(UiTextStyle.Heading, 2)]
    [InlineData(UiTextStyle.Display, 1)]
    [InlineData(UiTextStyle.Display, 2)]
    [InlineData(UiTextStyle.PanelTitle, 1)]
    [InlineData(UiTextStyle.PanelTitle, 2)]
    public void WhenTextIsDrawnInAStyle_ThenItIsFromItsFacesCellsAtItsHeight(UiTextStyle style, int scale)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var expected = UiTestFont.Read().Draw(
            Inset,
            "Hg"u8,
            style,
            scale,
            Size);
        UiTestFrame.Begin(Size, Size, scale);

        Ui.AddText(
            Inset,
            "Hg"u8,
            style,
            WhiteColor);

        UiTestFont.AssertDrawn(
            expected,
            DrawAndRead(),
            Size,
            UiTestFont.GetLargestDifference(style, scale));
        Assert.Contains(expected, inked => inked > MostlyInked);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(UiTextStyle.Label, (int)UiFontFace.Sans, 12, 10, 0)]
    [InlineData(UiTextStyle.Value, (int)UiFontFace.Mono, 12, 10, 0)]
    [InlineData(UiTextStyle.Body, (int)UiFontFace.Sans, 13, 11, 0)]
    [InlineData(UiTextStyle.Heading, (int)UiFontFace.SansSemiBold, 16, 14, 0)]
    [InlineData(UiTextStyle.Display, (int)UiFontFace.SansSemiBold, 28, 24, 0)]
    [InlineData(UiTextStyle.PanelTitle, (int)UiFontFace.SansSemiBold, 11, 9, 0.06f)]
    public void GivenAStyle_WhenItsCharactersAreMeasured_ThenTheyHaveItsFaceHeightBaselineAndSpacingInWholePixels(
        UiTextStyle style,
        int face,
        float height,
        float baseline,
        float letterSpacing)
    {
        InitializeOrSkip();
        var cooked = UiTestFont.ReadGlyphsInTexelsAndEms((UiFontFace)face);
        var codePoints = UiTestFont.GetCodePoints(style);
        var textStyle = Ui.State.Font.Styles[(int)style];
        var glyphs = Ui.State.Font.Glyphs.AsSpan().Slice(textStyle.FirstGlyph, cooked.Length).ToArray();
        var pixelsPerTexel = height / EmSize;

        Assert.Equal(face, textStyle.Face);
        Assert.Equal(cooked.Length, codePoints.Length);
        for (var index = 0; index < cooked.Length; index++)
        {
            var advance = MathF.Round((cooked[index].Advance + letterSpacing) * height);
            var text = Encoding.UTF8.GetBytes(char.ConvertFromUtf32(codePoints[index]));
            Assert.Equal((cooked[index].TopLeft * pixelsPerTexel) + new Vector2(0, baseline), glyphs[index].TopLeft);
            Assert.Equal(cooked[index].Size * pixelsPerTexel, glyphs[index].Size);
            Assert.Equal(advance, glyphs[index].Advance);
            Assert.Equal(new Vector2(advance, height), Ui.MeasureText(text, style));
        }
    }

    [Theory]
    [InlineData(UiTextStyle.Label, 25, 12, 16)]
    [InlineData(UiTextStyle.Value, 21, 12, 16)]
    [InlineData(UiTextStyle.Body, 27, 13, 20)]
    [InlineData(UiTextStyle.Heading, 34, 16, 24)]
    [InlineData(UiTextStyle.Display, 62, 28, 32)]
    [InlineData(UiTextStyle.PanelTitle, 26, 11, 16)]
    public void WhenTextIsMeasuredInAStyle_ThenItHasThatStylesCharactersAndLines(
        UiTextStyle style,
        float width,
        float height,
        float lineHeight)
    {
        InitializeOrSkip();

        Assert.Equal(new Vector2(width, height), Ui.MeasureText("WWi"u8, style));
        Assert.Equal(new Vector2(width, lineHeight + height), Ui.MeasureText("i\nWWi"u8, style));
        Assert.Equal(new Vector2(width, (2 * lineHeight) + height), Ui.MeasureText("WWi\n\ni"u8, style));
    }

    [Theory]
    [InlineData(UiTextStyle.Label, 10, 16)]
    [InlineData(UiTextStyle.Value, 10, 16)]
    [InlineData(UiTextStyle.Body, 11, 20)]
    [InlineData(UiTextStyle.Heading, 14, 24)]
    [InlineData(UiTextStyle.Display, 24, 32)]
    [InlineData(UiTextStyle.PanelTitle, 9, 16)]
    public void WhenLinesAreDrawnInAStyle_ThenTheyStandOnItsBaselineAndAreItsLineHeightApart(
        UiTextStyle style,
        int baseline,
        int lineHeight)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, Scale);
        Ui.AddText(
            Inset,
            "L"u8,
            style,
            WhiteColor);

        var oneLine = DrawAndRead();

        UiTestFrame.Begin(Size, Size, Scale);
        Ui.AddText(
            Inset,
            "L\nL"u8,
            style,
            WhiteColor);

        var twoLines = DrawAndRead();

        var underTheLetter = ((int)Inset.Y + baseline) * Scale;
        Assert.Equal(underTheLetter - 1, FindLowestInkedRow(oneLine));
        Assert.Equal(underTheLetter - 1 + (lineHeight * Scale), FindLowestInkedRow(twoLines));
    }

    [Theory]
    [InlineData(UiTextStyle.Label, 2, 16)]
    [InlineData(UiTextStyle.Value, 2, 16)]
    [InlineData(UiTextStyle.Body, 3, 20)]
    [InlineData(UiTextStyle.Heading, 4, 24)]
    [InlineData(UiTextStyle.Display, 2, 32)]
    [InlineData(UiTextStyle.PanelTitle, 2, 16)]
    public void GivenAWindow_WhenTextIsShownInAStyle_ThenEachLineTakesItsLineHeightWithCharactersInTheMiddle(
        UiTextStyle style,
        float spaceAbove,
        float lineHeight)
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        var top = Ui.State.WindowLayout.Cursor;
        var quadCount = Ui.State.Quads.Count;

        Ui.Text("L\nL"u8, style);

        var afterTheText = Ui.State.WindowLayout.Cursor;
        Ui.AddText(
            top + new Vector2(0, spaceAbove),
            "L\nL"u8,
            style,
            UiColors.Text);
        var quads = Ui.State.Quads.AsSpan()[quadCount..];
        Assert.Equal(4, quads.Length);
        Assert.Equal(quads[2].ShapeTopLeft, quads[0].ShapeTopLeft);
        Assert.Equal(quads[3].ShapeTopLeft, quads[1].ShapeTopLeft);
        Assert.Equal(quads[0].ShapeTopLeft + new Vector2(0, lineHeight), quads[1].ShapeTopLeft);
        Assert.Equal(top + new Vector2(0, (2 * lineHeight) + UiSizes.Space1), afterTheText);
        Ui.EndWindow();
    }

    [Fact]
    public void WhenTextIsDrawnWithoutAStyle_ThenItIsALabel()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Ui.AddText(
            Inset,
            "WWi"u8,
            UiTextStyle.Label,
            WhiteColor);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.Text("WWi"u8, UiTextStyle.Label);
        Ui.EndWindow();
        var labels = DrawAndRead();
        UiTestFrame.Begin(Size, Size, 1);
        Ui.AddText(Inset, "WWi"u8, WhiteColor);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.Text("WWi"u8);
        Ui.EndWindow();

        var withoutAStyle = DrawAndRead();

        Assert.Equal(UiTextStyle.Label, default);
        Assert.Equal(labels, withoutAStyle);
        Assert.Equal(Ui.MeasureText("WWi"u8, UiTextStyle.Label), Ui.MeasureText("WWi"u8));
        Assert.Contains(labels, pixel => (pixel & 0xFF) > MostlyInked);
    }

    [Fact]
    public void WhenTheUiStarts_ThenEachFacesCellsAreInItsOwnRowsOfTheOneAtlas()
    {
        InitializeOrSkip();
        var cells = Ui.State.Font.Cells.AsSpan().ToArray();
        ReadOnlySpan<UiFontFaceState> faces = Ui.State.Font.Faces;
        var top = 0;
        var widest = 0;

        for (var face = 0; face < faces.Length; face++)
        {
            Assert.True(UiFont.TryRead(UiTestFont.ReadFile((UiFontFace)face), out var header));
            var glyphs = UiTestFont.ReadGlyphsInTexelsAndEms((UiFontFace)face);
            var cellsTopLeft = UiTestFont.ReadCellsTopLeft((UiFontFace)face);
            Assert.Equal(header.GlyphCount, faces[face].GlyphCount);
            for (var index = 0; index < glyphs.Length; index++)
            {
                var topLeft = cellsTopLeft[index] + new Vector2(0, top);
                var bottomRight = topLeft + glyphs[index].Size;
                Assert.Equal(new Vector4(topLeft, bottomRight.X, bottomRight.Y), cells[faces[face].FirstGlyph + index]);
                Assert.InRange(bottomRight.Y, top, top + header.Height);
            }

            top += header.Height;
            widest = Math.Max(widest, header.Width);
        }

        Assert.Equal(new Vector2(widest, top), Ui.State.Font.AtlasSize);
        Assert.Equal(cells.Length, faces[^1].FirstGlyph + faces[^1].GlyphCount);
    }

    [Fact]
    public void GivenACharacterThatAFaceDoesNotHave_WhenItsCellIsRead_ThenItIsThatFacesQuestionMark()
    {
        InitializeOrSkip();
        var questionMarks = new HashSet<int>();

        foreach (var style in Enum.GetValues<UiTextStyle>())
        {
            var questionMark = UiFont.GetCell(style, new Rune('?'));
            Assert.Equal(questionMark, UiFont.GetCell(style, new Rune('語')));
            Assert.NotEqual(questionMark, UiFont.GetCell(style, new Rune('A')));
            _ = questionMarks.Add(questionMark);
        }

        Assert.Equal(UiTextStyles.FaceCount, questionMarks.Count);
        Assert.Equal(UiTextStyles.Count, Enum.GetValues<UiTextStyle>().Length);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenTheLabelStyleIsRead_ThenItIsTheOneThatTheWidgetsAreLaidOutFor()
    {
        Assert.Equal(UiTextStyles.LabelHeight, UiTextStyles.GetHeight(UiTextStyle.Label));
        Assert.Equal(UiTextStyles.LabelLineHeight, UiTextStyles.GetLineHeight(UiTextStyle.Label));
    }

    private static int FindLowestInkedRow(uint[] pixels)
    {
        for (var pixel = pixels.Length - 1; pixel >= 0; pixel--)
        {
            if ((pixels[pixel] & 0xFF) > MostlyInked)
            {
                return pixel / Size;
            }
        }

        return -1;
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var ui = Ui.Initialize(GpuFormat.Rgba8Unorm);
        Assert.False(ui.IsError);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        _completionValue++;
        GpuDevice.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
