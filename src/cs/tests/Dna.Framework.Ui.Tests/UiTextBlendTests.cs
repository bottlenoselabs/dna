// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiTextBlendTests : IDisposable
{
    private const int Size = 64;
    private const int BytesPerPixel = 4;
    private const int LargestDifference = 4;

    private static readonly Vector4 BlackColor = new(0, 0, 0, 1);
    private static readonly Vector4 WhiteColor = new(1, 1, 1, 1);
    private static readonly ColorSrgb BlackFill = new(0, 0, 0);
    private static readonly ColorSrgb WhiteFill = new(255, 255, 255);

    public UiTextBlendTests()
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
    public void GivenALightFill_WhenDarkTextAndIconsAreDrawn_ThenTheyAreAsSolidAsTheirCoverage()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var coverage = Draw(
            GpuFormat.Rgba8Unorm,
            WhiteColor,
            BlackFill);

        var drawn = Draw(
            GpuFormat.Rgba8Srgb,
            BlackColor,
            WhiteFill);

        AssertDrawn(
            coverage,
            drawn,
            covered => 1 - covered);
    }

    [Fact]
    public void GivenASelectedRowsFill_WhenItsTextAndIconsAreDrawn_ThenTheyAreAsSolidAsTheirCoverage()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var coverage = Draw(
            GpuFormat.Rgba8Unorm,
            WhiteColor,
            BlackFill);

        var fill = UiColors.ToggleOn;
        var fillBytes = fill * 255;
        var fillColor = new ColorSrgb((byte)MathF.Round(fillBytes.X), (byte)MathF.Round(fillBytes.Y), (byte)MathF.Round(fillBytes.Z));
        var drawn = Draw(
            GpuFormat.Rgba8Srgb,
            UiColors.OnToggle,
            fillColor);

        AssertDrawn(
            coverage,
            drawn,
            covered => float.Lerp(fill.Y, UiColors.OnToggle.Y, covered));
    }

    [Fact]
    public void WhenMutedAndColoredTextAndIconsAreDrawn_ThenTheyBlendInLinearLight()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var coverage = Draw(
            GpuFormat.Rgba8Unorm,
            WhiteColor,
            BlackFill);

        foreach (var color in (Vector4[])[UiColors.TextMuted, UiColors.Success])
        {
            var drawn = Draw(
                GpuFormat.Rgba8Srgb,
                color,
                BlackFill);

            var linearGreen = ToLinear(color.Y);
            AssertDrawn(
                coverage,
                drawn,
                covered => ToSrgb(covered * linearGreen));
        }
    }

    [Fact]
    public void GivenATargetWithoutSrgb_WhenDarkTextAndIconsAreDrawn_ThenTheyBlendByTheirCoverage()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var coverage = Draw(
            GpuFormat.Rgba8Unorm,
            WhiteColor,
            BlackFill);

        var drawn = Draw(
            GpuFormat.Rgba8Unorm,
            BlackColor,
            WhiteFill);

        AssertDrawn(
            coverage,
            drawn,
            covered => 1 - covered);
    }

    private static float ToSrgb(float linear)
    {
        return linear <= 0.0031308f ? linear * 12.92f : (1.055f * MathF.Pow(linear, 1 / 2.4f)) - 0.055f;
    }

    private static float ToLinear(float srgb)
    {
        return srgb <= 0.04045f ? srgb / 12.92f : MathF.Pow((srgb + 0.055f) / 1.055f, 2.4f);
    }

    private static void AssertDrawn(
        byte[] coverage,
        byte[] drawn,
        Func<float, float> getExpected)
    {
        Assert.Contains(coverage, covered => covered is > 64 and < 192);
        for (var pixel = 0; pixel < coverage.Length; pixel++)
        {
            var darkest = getExpected(Math.Max(coverage[pixel] - 1, 0) / 255f) * 255;
            var lightest = getExpected(Math.Min(coverage[pixel] + 1, 255) / 255f) * 255;
            var least = Math.Min(darkest, lightest) - LargestDifference;
            var most = Math.Max(darkest, lightest) + LargestDifference;
            Assert.True(drawn[pixel] >= least && drawn[pixel] <= most, $"The pixel at {pixel % Size}, {pixel / Size} is {drawn[pixel]}, not from {least} to {most}.");
        }

        Assert.Empty(LogMessages.Messages);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private static byte[] Draw(
        GpuFormat format,
        Vector4 color,
        ColorSrgb fill)
    {
        var completion = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;
        var target = GpuDevice.CreateRenderTexture(Size, Size, format).Value;
        var ui = Ui.Initialize(format);
        Assert.False(ui.IsError);

        UiTestFrame.Begin(Size, Size, 1);
        Ui.AddText(
            new Vector2(2, 2),
            "Hgase&"u8,
            UiTextStyle.Value,
            color);
        var iconRectangle = new UiRectangle
        {
            Position = new Vector2(2, 24),
            Size = new Vector2(16, 16)
        };
        Ui.AddIcon(iconRectangle, UiIcon.Check, color);

        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = fill
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        GpuDevice.Submit(commands, completion, 1);
        completion.Wait(1);
        var pixels = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(pixels);
        Ui.Shutdown();

        var greens = new byte[Size * Size];
        for (var pixel = 0; pixel < greens.Length; pixel++)
        {
            greens[pixel] = pixels[(pixel * BytesPerPixel) + 1];
        }

        return greens;
    }
}
