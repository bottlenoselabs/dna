// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class ClearTests : IDisposable
{
    private const int BytesPerPixel = 4;
    private const int ColorCount = 64;

    public void Dispose()
    {
        Gpu.Shutdown();
    }

    [Theory]
    [InlineData(GpuPixelFormat.Rgba8Unorm)]
    [InlineData(GpuPixelFormat.Rgba8Srgb)]
    [InlineData(GpuPixelFormat.Bgra8Srgb)]
    public void GivenAColorOfAnyBytes_WhenATextureIsCleared_ThenItsPixelsHaveTheSameBytes(GpuPixelFormat format)
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        var completion = Gpu.CreateTimeline().Value;
        var commandPool = Gpu.CreateCommandPool().Value;
        var targets = new GpuTexture[ColorCount];
        var commands = commandPool.Begin();
        for (var i = 0; i < ColorCount; i++)
        {
            targets[i] = Gpu.CreateRenderTexture(1, 1, format).Value;
            var renderPass = new GpuRenderPass
            {
                ColorTarget = targets[i],
                ClearColor = GetColor(i)
            };
            commands.BeginRenderPass(renderPass);
            commands.EndRenderPass();
        }

        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);

        for (var i = 0; i < ColorCount; i++)
        {
            var pixel = new byte[BytesPerPixel];
            targets[i].ReadPixels(pixel);
            var color = GetColor(i);
            byte[] expected = format == GpuPixelFormat.Bgra8Srgb ? [color.B, color.G, color.R, color.A] : [color.R, color.G, color.B, color.A];
            Assert.Equal(expected, pixel);
        }
    }

    private static Color GetColor(int index)
    {
        var first = index * 4;
        return new Color((byte)first, (byte)(first + 1), (byte)(first + 2), (byte)(first + 3));
    }
}
