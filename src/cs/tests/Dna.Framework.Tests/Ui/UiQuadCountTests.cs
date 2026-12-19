// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiQuadCountTests : IDisposable
{
    private const int Size = 128;
    private const int BytesPerPixel = 4;
    private const int MoreThanTheDefault = 10_000;
    private const int Few = 100;
    private const int OneMoreThanTheLargest = (int.MaxValue / 92) + 1;
    private const uint Red = 0xFF0000FF;
    private const uint White = 0xFFFFFFFF;
    private const uint Black = 0xFF000000;

    private static readonly Vector4 RedColor = new(1, 0, 0, 1);
    private static readonly Vector4 WhiteColor = new(1, 1, 1, 1);

    private static ReadOnlySpan<byte> FirstCharacters => "!\"#$%&'("u8;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuCommandPool _nextCommandPool;
    private GpuTexture _color;
    private GpuTexture _nextColor;
    private ulong _completionValue;

    public UiQuadCountTests()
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
    public void WithoutACountAUiHasTheDefault()
    {
        InitializeGpuOrSkip();
        Assert.Equal(0, Ui.MaximumQuadCount);

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);

        Assert.Equal(Ui.DefaultMaximumQuadCount, Ui.MaximumQuadCount);
    }

    [Fact]
    public void AUiHasTheCountItWasInitializedWithUntilItIsShutDown()
    {
        InitializeGpuOrSkip();

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, MoreThanTheDefault).IsError);
        Assert.Equal(MoreThanTheDefault, Ui.MaximumQuadCount);
        Ui.Shutdown();

        Assert.Equal(0, Ui.MaximumQuadCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(OneMoreThanTheLargest)]
    public void ACountOutOfRangeIsAnError(int maximumQuadCount)
    {
        InitializeGpuOrSkip();

        var initialized = Ui.Initialize(GpuFormat.Rgba8Unorm, maximumQuadCount);

        Assert.True(initialized.IsError);
        Assert.Equal(ErrorCode.OutOfRange, initialized.Error.Code);
        Assert.Contains("shapes in a frame", Utf8Strings.ToString(initialized.Error), StringComparison.Ordinal);
        Assert.False(Ui.IsInitialized);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AShapeTakesItsBytesOfTheGpuHeapForEachFrameInFlight()
    {
        InitializeGpuOrSkip();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, Few).IsError);
        var sizeWithFew = Ui.State.Heap.Size;
        Ui.Shutdown();

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, MoreThanTheDefault).IsError);

        var bytesPerShape = Unsafe.SizeOf<UiQuad>() * GpuDevice.FramesInFlight;
        Assert.Equal((MoreThanTheDefault - Few) * bytesPerShape, Ui.State.Heap.Size - sizeWithFew);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void MoreShapesThanTheDefaultAreAllDrawn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(MoreThanTheDefault);
        Assert.True(MoreThanTheDefault > Ui.DefaultMaximumQuadCount);
        Ui.BeginFrame(Size, Size, 1);

        AddPixels(MoreThanTheDefault, RedColor);

        var pixels = DrawAndRead();
        AssertTheFirstPixels(pixels, MoreThanTheDefault, Red);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ShapesPastTheCountAreLeftOutWithOneWarningThatSaysTheCount()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        Ui.BeginFrame(Size, Size, 1);

        AddPixels(Few + 50, RedColor);

        var pixels = DrawAndRead();
        AssertTheFirstPixels(pixels, Few, Red);
        Assert.Contains("100 shapes", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void TheFrameAfterAFullOneDrawsItsOwnShapes()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        Ui.BeginFrame(Size, Size, 1);
        AddPixels(Few + 50, RedColor);
        _ = DrawAndRead();

        Ui.BeginFrame(Size, Size, 1);
        AddPixels(Few, WhiteColor);

        var pixels = DrawAndRead();
        AssertTheFirstPixels(pixels, Few, White);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void TwoFramesInFlightEachKeepAllOfTheirShapes()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(MoreThanTheDefault);

        Ui.BeginFrame(Size, Size, 1);
        AddPixels(MoreThanTheDefault, RedColor);
        var first = Record(_commandPool, _color);
        Ui.BeginFrame(Size, Size, 1);
        AddPixels(MoreThanTheDefault, WhiteColor);
        var second = Record(_nextCommandPool, _nextColor);
        Submit(first);
        Submit(second);
        _completion.Wait(_completionValue);

        AssertTheFirstPixels(Read(_color), MoreThanTheDefault, Red);
        AssertTheFirstPixels(Read(_nextColor), MoreThanTheDefault, White);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void TheFontsFirstCharactersAreItsPixelsInEachFrameInFlight()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        Assert.Equal(1, UiFont.GetGlyph(new System.Text.Rune((char)FirstCharacters[0])));

        for (var frame = 0; frame < GpuDevice.FramesInFlight; frame++)
        {
            Ui.BeginFrame(Size, Size, 1);
            Ui.AddText(Vector2.Zero, FirstCharacters, WhiteColor);

            AssertTheFirstCharacters(DrawAndRead());
        }

        Assert.Empty(LogMessages.Messages);
    }

    private static void AddPixels(int count, Vector4 color)
    {
        for (var i = 0; i < count; i++)
        {
            var pixel = new UiRectangle
            {
                Position = new Vector2(i % Size, i / Size),
                Size = Vector2.One
            };
            Ui.AddRectangle(pixel, color);
        }
    }

    private static void AssertTheFirstPixels(
        uint[] pixels,
        int count,
        uint color)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var expected = i < count ? color : Black;
            Assert.True(expected == pixels[i], $"The pixel {i} is {pixels[i]:X8}, not {expected:X8}.");
        }
    }

    private static void AssertTheFirstCharacters(uint[] pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var x = i % Size;
            var y = i / Size;
            var expected = IsInAFirstCharacter(x, y) ? White : Black;
            Assert.True(expected == pixels[i], $"The pixel at {x}, {y} is {pixels[i]:X8}, not {expected:X8}.");
        }
    }

    private static bool IsInAFirstCharacter(int x, int y)
    {
        for (var i = 0; i < FirstCharacters.Length; i++)
        {
            var glyph = UiFont.GetGlyph(new System.Text.Rune((char)FirstCharacters[i]));
            if (UiFont.IsFilled(glyph, x - (i * UiFont.Advance), y))
            {
                return true;
            }
        }

        return false;
    }

    private static GpuCommands Record(GpuCommandPool commandPool, GpuTexture color)
    {
        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = color,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        return commands;
    }

    private static uint[] Read(GpuTexture color)
    {
        var pixels = new byte[Size * Size * BytesPerPixel];
        color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }

    private void InitializeGpuOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private void InitializeOrSkip(int maximumQuadCount)
    {
        InitializeGpuOrSkip();
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _nextCommandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        _nextColor = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, maximumQuadCount).IsError);
    }

    private void Submit(GpuCommands commands)
    {
        _completionValue++;
        GpuDevice.Submit(commands, _completion, _completionValue);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        Submit(Record(_commandPool, _color));
        _completion.Wait(_completionValue);
        return Read(_color);
    }
}
