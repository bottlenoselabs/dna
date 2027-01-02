// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GpuSharedTexturesTests : IDisposable
{
    private const int Width = 13;
    private const int Height = 7;
    private const int BytesPerPixel = 4;

    private GpuSharedTextures _shared;
    private GpuSharedTextures _lent;

    public GpuSharedTexturesTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuSharedTextures.StopLending();
        _lent.Destroy();
        _shared.Destroy();
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenLentTextures_WhenEachIsDrawnIn_ThenTheOtherSideHasItsPixels()
    {
        CreateOrSkip();
        Assert.True(_shared.LendToNextProgram());
        Assert.False(GpuSharedTextures.OpenLent(out _lent).IsError);

        for (var i = 0; i < GpuSharedTextures.Count; i++)
        {
            Clear(_lent[i], new Color(GetByte(i % 2), GetByte(i / 2 % 2), GetByte(i / 4)));
        }

        for (var i = 0; i < GpuSharedTextures.Count; i++)
        {
            var pixels = new byte[Width * Height * BytesPerPixel];
            _shared[i].ReadPixels(pixels);
            byte[] color = [GetByte(i / 4), GetByte(i / 2 % 2), GetByte(i % 2), 255];
            for (var start = 0; start < pixels.Length; start += BytesPerPixel)
            {
                Assert.Equal(color, pixels[start..(start + BytesPerPixel)]);
            }
        }

        Assert.Equal((Width, Height), (_lent[0].Width, _lent[0].Height));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenLentTextures_WhenTheLendingStops_ThenTheyCanNotBeOpened()
    {
        CreateOrSkip();
        Assert.True(_shared.LendToNextProgram());

        GpuSharedTextures.StopLending();

        Assert.Equal(ErrorCode.NotFound, GpuSharedTextures.OpenLent(out _lent).Error.Code);
        Assert.False(_lent.IsAlive);
    }

    [Fact]
    public void GivenOpenedTextures_WhenBothSidesAreDestroyed_ThenTheirMemoryIsNotKept()
    {
        CreateOrSkip();
        if (!TargetPlatform.IsMacOS)
        {
            return;
        }

        Assert.True(_shared.LendToNextProgram());
        Assert.False(GpuSharedTextures.OpenLent(out _lent).IsError);
        var port = SharedSurfaces.GetLent();
        SharedSurfaces.DestroyPort(port);
        GpuSharedTextures.StopLending();

        _lent.Destroy();
        _shared.Destroy();

        Assert.NotEqual(0U, port);
        Assert.Equal(0, SharedSurfaces.FindByPort(port));
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(8, 0)]
    [InlineData(-1, 8)]
    public void WhenTexturesWithoutPixelsAreCreated_ThenItIsAnError(int width, int height)
    {
        InitializeOrSkip();

        var created = GpuSharedTextures.Create(width, height, out _shared);

        Assert.True(created.IsError);
        Assert.False(_shared.IsAlive);
    }

    [Fact]
    public void GivenNoGpu_WhenTexturesAreCreated_ThenItIsNotSupported()
    {
        Assert.False(Gpu.Initialize(new GpuOptions { IsWithoutGpu = true }).IsError);

        var created = GpuSharedTextures.Create(Width, Height, out _shared);

        Assert.False(GpuSharedTextures.IsSupported);
        Assert.Equal(ErrorCode.NotSupported, created.Error.Code);
    }

    [Fact]
    public void WhenTexturesThatAreNotAliveAreDestroyed_ThenNothingHappens()
    {
        GpuSharedTextures textures = default;

        textures.Destroy();

        Assert.False(textures.IsAlive);
        Assert.False(textures.LendToNextProgram());
        Assert.Empty(LogMessages.Messages);
    }

    private static byte GetByte(int value)
    {
        return (byte)(value * 255);
    }

    private static void Clear(GpuTexture texture, Color color)
    {
        var completion = Gpu.CreateTimeline().Value;
        var commandPool = Gpu.CreateCommandPool().Value;
        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = texture,
            ClearColor = color
        };
        commands.BeginRenderPass(renderPass);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);
        commandPool.Destroy();
        completion.Destroy();
    }

    private static void InitializeOrSkip()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Textures are only shared between programs on a Mac.");
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.SkipUnless(GpuSharedTextures.IsSupported, "Textures are only shared between programs with Metal.");
    }

    private void CreateOrSkip()
    {
        InitializeOrSkip();
        Assert.False(GpuSharedTextures.Create(Width, Height, out _shared).IsError);
    }
}
