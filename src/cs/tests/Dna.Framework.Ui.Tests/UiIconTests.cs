// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiIconTests : IDisposable
{
    private const int Size = 16;
    private const int BytesPerPixel = 4;
    private const uint Red = 0xFF0000FF;
    private const uint White = 0xFFFFFFFF;
    private const uint Black = 0xFF000000;

    private static readonly ColorSrgb RedColor = new(255, 0, 0);
    private static readonly ColorSrgb WhiteColor = new(255, 255, 255);
    private static readonly UiRectangle Everything = new() { Size = new Vector2(Size, Size) };

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public UiIconTests()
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
    public void WhenTheIconsAreListed_ThenTheyAreTheFilesInTheOrderTheyAreCooked()
    {
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Ui.icons"), "*.svg");
        var names = files.Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal).Select(GetIconName);

        Assert.Equal(names.Prepend(nameof(UiIcon.None)), Enum.GetNames<UiIcon>());
    }

    [Fact]
    public void WhenAnIconIsDrawn_ThenItHasInkOnItsPathAndNoneAwayFromIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.AddIcon(Everything, UiIcon.Close, WhiteColor);

        var pixels = DrawAndRead();
        for (var along = 5; along <= 10; along++)
        {
            Assert.Equal(White, pixels[(along * Size) + along]);
            Assert.Equal(White, pixels[(along * Size) + (Size - 1 - along)]);
        }

        Assert.Equal(Black, pixels[0]);
        Assert.Equal(Black, pixels[(2 * Size) + 8]);
        Assert.Equal(Black, pixels[(8 * Size) + 2]);
        Assert.Equal(Black, pixels[(8 * Size) + 13]);
        Assert.Equal(Black, pixels[(13 * Size) + 8]);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAnIconIsDrawn_ThenItIsTheRightWayAround()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.AddIcon(Everything, UiIcon.Check, WhiteColor);

        var pixels = DrawAndRead();
        Assert.InRange(pixels[(11 * Size) + 6] & 0xFF, 100u, 255u);
        Assert.InRange(pixels[(4 * Size) + 12] & 0xFF, 100u, 255u);
        Assert.Equal(Black, pixels[(4 * Size) + 6]);
        Assert.Equal(Black, pixels[(4 * Size) + 3]);
    }

    [Fact]
    public void GivenAnIconWithAnEdgeBetweenTwoPixels_WhenItIsDrawn_ThenEachIsCoveredByHowMuchOfItIsInked()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.AddIcon(Everything, UiIcon.Add, WhiteColor);

        var pixels = DrawAndRead();
        Assert.Equal(Black, pixels[(5 * Size) + 6]);
        Assert.InRange(pixels[(5 * Size) + 7] & 0xFF, 150u, 168u);
        Assert.InRange(pixels[(5 * Size) + 8] & 0xFF, 150u, 168u);
        Assert.Equal(Black, pixels[(5 * Size) + 9]);
    }

    [Fact]
    public void WhenAnIconIsDrawnInAColor_ThenItHasThatColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.AddIcon(Everything, UiIcon.Close, RedColor);

        var pixels = DrawAndRead();
        Assert.Equal(Red, pixels[(7 * Size) + 7]);
    }

    [Fact]
    public void WhenAnIconIsDrawnInARectangle_ThenItIsAsLargeAsTheRectangle()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var bottomRight = new UiRectangle
        {
            Position = new Vector2(8, 8),
            Size = new Vector2(8, 8)
        };
        Ui.AddIcon(bottomRight, UiIcon.Close, WhiteColor);

        var pixels = DrawAndRead();
        Assert.InRange(pixels[(11 * Size) + 11] & 0xFF, 185u, 215u);
        Assert.InRange(pixels[(12 * Size) + 12] & 0xFF, 185u, 215u);
        Assert.Equal(Black, pixels[(9 * Size) + 12]);
        Assert.Equal(Black, pixels[(4 * Size) + 4]);
    }

    [Fact]
    public void GivenAScale_WhenAnIconIsDrawn_ThenItGrowsWithTheScale()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 2);

        var half = new UiRectangle { Size = new Vector2(Size / 2, Size / 2) };
        Ui.AddIcon(half, UiIcon.Close, WhiteColor);

        var pixels = DrawAndRead();
        Assert.Equal(White, pixels[(5 * Size) + 5]);
        Assert.Equal(White, pixels[(10 * Size) + 10]);
        Assert.Equal(Black, pixels[(2 * Size) + 8]);
    }

    [Fact]
    public void GivenAClip_WhenAnIconIsDrawn_ThenItIsLeftOutOutsideTheClip()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        var topHalf = new UiRectangle { Size = new Vector2(Size, Size / 2) };
        Ui.PushClip(topHalf);
        Ui.AddIcon(Everything, UiIcon.Close, WhiteColor);
        Ui.PopClip();

        var pixels = DrawAndRead();
        Assert.Equal(White, pixels[(7 * Size) + 7]);
        Assert.Equal(Black, pixels[(8 * Size) + 8]);
    }

    [Fact]
    public void WhenEachIconIsDrawn_ThenItHasInk()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        foreach (var icon in Enum.GetValues<UiIcon>())
        {
            UiTestFrame.Begin(Size, Size, 1);
            Ui.AddIcon(Everything, icon, WhiteColor);
            var inkedCount = DrawAndRead().Count(pixel => (pixel & 0xFF) > 127);

            Assert.True(icon == UiIcon.None ? inkedCount == 0 : inkedCount >= 6, $"The icon {icon} has ink on {inkedCount} pixels.");
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAnIconThatWasNotCookedIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Ui.AddIcon(Everything, (UiIcon)1000, WhiteColor);

        _ = Assert.Single(LogMessages.Messages);
    }

    private static string GetIconName(string? fileName)
    {
        var words = fileName!.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word[1..]);
        return string.Concat(words);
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
            ClearColor = new ColorSrgb(0, 0, 0)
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
