// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class ClearTests : IDisposable
{
    private const int BytesPerPixel = 4;
    private const int ColorCount = 64;

    public void Dispose()
    {
        GpuDevice.Shutdown();
    }

    [Theory]
    [InlineData(GpuFormat.Rgba8Unorm)]
    [InlineData(GpuFormat.Rgba8Srgb)]
    [InlineData(GpuFormat.Bgra8Srgb)]
    public void GivenAColorOfAnyBytes_WhenATextureIsCleared_ThenItsPixelsHaveTheSameBytes(GpuFormat format)
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        var completion = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;
        var targets = new GpuTexture[ColorCount];
        var commands = commandPool.Begin();
        for (var i = 0; i < ColorCount; i++)
        {
            targets[i] = GpuDevice.CreateRenderTexture(1, 1, format).Value;
            var renderPass = new GpuRenderPass
            {
                ColorTarget = targets[i],
                ClearColor = GetColor(i)
            };
            commands.BeginRenderPass(renderPass);
            commands.EndRenderPass();
        }

        commands.End();
        GpuDevice.Submit(commands, completion, 1);
        completion.Wait(1);

        for (var i = 0; i < ColorCount; i++)
        {
            var pixel = new byte[BytesPerPixel];
            targets[i].ReadPixels(pixel);
            var color = GetColor(i);
            byte[] expected = format == GpuFormat.Bgra8Srgb ? [color.B, color.G, color.R, color.A] : [color.R, color.G, color.B, color.A];
            Assert.Equal(expected, pixel);
        }
    }

    private static ColorSrgb GetColor(int index)
    {
        var first = index * 4;
        return new ColorSrgb((byte)first, (byte)(first + 1), (byte)(first + 2), (byte)(first + 3));
    }
}
