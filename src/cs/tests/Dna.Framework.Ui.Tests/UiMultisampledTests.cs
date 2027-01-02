// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class UiMultisampledTests : IDisposable
{
    private const int Size = 48;
    private const int LargestDifference = 1;

    public UiMultisampledTests()
    {
        TestGpu.SkipUnlessItDraws();
        LogMessages.Capture();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    public void Dispose()
    {
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenTextAndAnIconAreDrawn_ThenTheyLookLikeInARenderPassThatIsNotMultisampled()
    {
        var expected = Draw(isMultisampled: false);

        var pixels = Draw(isMultisampled: true);

        for (var i = 0; i < pixels.Length; i++)
        {
            Assert.InRange(pixels[i], expected[i] - LargestDifference, expected[i] + LargestDifference);
        }

        Assert.Contains(pixels, static value => value is > 20 and < 235);
        Assert.Empty(LogMessages.Messages);
    }

    private static byte[] Draw(bool isMultisampled)
    {
        var target = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var multisampledTarget = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm, isMultisampled: true).Value;
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm, new UiOptions { IsMultisampled = isMultisampled }).IsError);
        UiTestFrame.Begin(Size, Size, 1);
        Ui.AddText(
            new Vector2(2, 2),
            "Hgase&"u8,
            UiTextStyle.Value,
            new Color(255, 255, 255));
        var iconRectangle = new UiRectangle
        {
            Position = new Vector2(2, 24),
            Size = new Vector2(16, 16)
        };
        Ui.AddIcon(iconRectangle, UiIcon.Check, new Color(255, 255, 255));

        var completion = Gpu.CreateTimeline().Value;
        var commands = Gpu.CreateCommandPool().Value.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = isMultisampled ? multisampledTarget : target,
            ClearColor = new Color(0, 0, 0),
            ResolveTarget = isMultisampled ? target : default
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);
        Ui.Shutdown();

        var pixels = new byte[Size * Size * 4];
        target.ReadPixels(pixels);
        return pixels;
    }
}
