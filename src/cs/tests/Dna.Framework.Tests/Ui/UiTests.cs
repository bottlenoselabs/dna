// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiTests : IDisposable
{
    private const int Size = 16;
    private const int BytesPerPixel = 4;
    private const uint Red = 0xFF0000FF;
    private const uint White = 0xFFFFFFFF;
    private const uint Black = 0xFF000000;

    private static readonly Vector4 RedColor = new(1, 0, 0, 1);
    private static readonly Vector4 WhiteColor = new(1, 1, 1, 1);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;

    public UiTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void ARectangleFillsItsPixels()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);

        var rectangle = new UiRectangle
        {
            Position = new Vector2(2, 3),
            Size = new Vector2(4, 5)
        };
        Ui.AddRectangle(rectangle, RedColor);

        var pixels = DrawAndRead();
        AssertPixels(pixels, (x, y) => x is >= 2 and < 6 && y is >= 3 and < 8 ? Red : Black);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TextDrawsTheFontsPixelsAtTheScale(int scale)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, scale);

        Ui.AddText(new Vector2(1, 0), "H"u8, WhiteColor);

        var glyph = UiFont.GetGlyph(new System.Text.Rune('H'));
        var pixels = DrawAndRead();
        AssertPixels(pixels, (x, y) =>
        {
            var column = (x / scale) - 1;
            var row = y / scale;
            var isLetter = UiFont.IsFilled(glyph, column, row);
            return isLetter ? White : Black;
        });
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AClipLeavesOutWhatIsOutsideIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);

        var outer = new UiRectangle
        {
            Position = new Vector2(2, 2),
            Size = new Vector2(10, 10)
        };
        var inner = new UiRectangle
        {
            Position = new Vector2(6, 0),
            Size = new Vector2(10, 4)
        };
        var everything = new UiRectangle { Size = new Vector2(Size, Size) };
        Ui.PushClip(outer);
        Ui.PushClip(inner);
        Ui.AddRectangle(everything, RedColor);
        Ui.PopClip();
        Ui.PopClip();

        var pixels = DrawAndRead();
        AssertPixels(pixels, (x, y) => x is >= 6 and < 12 && y is >= 2 and < 4 ? Red : Black);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void TextIsMeasuredInItsColumnsAndLines()
    {
        Assert.Equal(new Vector2(11, 28), Ui.MeasureText("Ab\nc"u8));
        Assert.Equal(new Vector2(5, 12), Ui.MeasureText("x"u8));
        Assert.Equal(Vector2.Zero, Ui.MeasureText(default));
    }

    [Fact]
    public void EveryPrintableCharacterHasItsOwnGlyph()
    {
        Assert.False(UiFont.Load("Dna/Ui/Monogram.font"u8).IsError);
        var unknown = UiFont.GetGlyph(new System.Text.Rune('?'));
        for (var character = ' '; character <= '~'; character++)
        {
            var glyph = UiFont.GetGlyph(new System.Text.Rune(character));
            Assert.True(character == '?' || glyph != unknown, $"'{character}' has no glyph.");
            Assert.True(character == ' ' || !UiFont.IsBlank(glyph), $"'{character}' has no pixels.");
        }

        Assert.NotEqual(unknown, UiFont.GetGlyph(new System.Text.Rune('°')));
        Assert.NotEqual(unknown, UiFont.GetGlyph(new System.Text.Rune('µ')));
        Assert.NotEqual(unknown, UiFont.GetGlyph(new System.Text.Rune('²')));
        Assert.NotEqual(unknown, UiFont.GetGlyph(new System.Text.Rune('₂')));
        Assert.Equal(unknown, UiFont.GetGlyph(new System.Text.Rune('≈')));
        UiFont.Unload();
    }

    [Fact]
    public void PoppingAClipThatWasntPushedIsAProblem()
    {
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);

        Ui.PopClip();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void ShapesPastTheMostAreLeftOutWithAWarning()
    {
        InitializeOrSkip();
        Ui.BeginFrame(Size, Size, 1);

        var pixel = new UiRectangle { Size = Vector2.One };
        for (var i = 0; i <= Ui.MaximumQuadCount + 1; i++)
        {
            Ui.AddRectangle(pixel, RedColor);
        }

        _ = DrawAndRead();
        _ = Assert.Single(LogMessages.Messages);
    }

    private static void AssertPixels(uint[] pixels, Func<int, int, uint> expected)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.True(expected(x, y) == pixels[(y * Size) + x], $"The pixel at {x}, {y} is {pixels[(y * Size) + x]:X8}, not {expected(x, y):X8}.");
            }
        }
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
        GpuDevice.Submit(commands, _completion, 1);
        _completion.Wait(1);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
