// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class TextureTests : IDisposable
{
    private const int Size = 4;
    private const int PixelCount = Size * Size;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 4096;
    private const long PixelsOffset = 1024;
    private const long SecondArgumentsOffset = 256;

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private GpuSampler _pixelated;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;

    public TextureTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenPixelsAreCopiedToATexture_ThenAShaderSamplesThem()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(GpuFormat.Rgba8Unorm);
        var pixels = WritePixels();
        var texture = CreateTexture(GpuFormat.Rgba8Unorm, hasMipmaps: false);

        var commands = _commandPool.Begin();
        commands.CopyToTexture(_heap, PixelsOffset, texture);
        Draw(commands, _target, texture, 0, 0);

        Assert.Equal(pixels, Finish(commands));
    }

    [Fact]
    public void GivenAnSrgbTextureAndTarget_WhenPixelsAreDrawn_ThenTheirColorsStayTheSame()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(GpuFormat.Rgba8Srgb);
        var pixels = WritePixels();
        var texture = CreateTexture(GpuFormat.Rgba8Srgb, hasMipmaps: false);
        Assert.Equal(GpuFormat.Rgba8Srgb, texture.Format);

        var commands = _commandPool.Begin();
        commands.CopyToTexture(_heap, PixelsOffset, texture);
        Draw(commands, _target, texture, 0, 0);

        Assert.Equal(pixels, Finish(commands));
    }

    [Fact]
    public void WhenMipmapsAreGenerated_ThenTheSmallestIsTheAverage()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(GpuFormat.Rgba8Unorm);
        var pixels = _heap.GetSpan<uint>(PixelsOffset, PixelCount);
        for (var i = 0; i < PixelCount; i++)
        {
            var isInTheMiddle = i % Size is 1 or 2 && i / Size is 1 or 2;
            pixels[i] = isInTheMiddle ? 0xFFFFFFFF : 0xFF000000;
        }

        var texture = CreateTexture(GpuFormat.Rgba8Unorm, hasMipmaps: true);
        Assert.Equal(3, texture.MipmapCount);

        var commands = _commandPool.Begin();
        commands.CopyToTexture(_heap, PixelsOffset, texture);
        commands.GenerateMipmaps(texture);
        Draw(commands, _target, texture, 2, 0);

        Assert.All(Finish(commands), static pixel =>
        {
            Assert.InRange(pixel & 0xFF, 63u, 64u);
            Assert.Equal(0xFFu, pixel >> 24);
        });
    }

    [Fact]
    public void GivenAnSrgbTexture_WhenMipmapsAreGenerated_ThenTheyAverageTheLightOfItsColors()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(GpuFormat.Rgba8Srgb);
        var pixels = _heap.GetSpan<uint>(PixelsOffset, PixelCount);
        for (var i = 0; i < PixelCount; i++)
        {
            pixels[i] = (i & 1) == 0 ? 0xFFFFFFFF : 0xFF000000;
        }

        var texture = CreateTexture(GpuFormat.Rgba8Srgb, hasMipmaps: true);

        var commands = _commandPool.Begin();
        commands.CopyToTexture(_heap, PixelsOffset, texture);
        commands.GenerateMipmaps(texture);
        Draw(commands, _target, texture, 1, 0);

        Assert.All(Finish(commands), static pixel => Assert.InRange(pixel & 0xFF, 187u, 188u));
    }

    [Fact]
    public void GivenATextureThatWasDrawnTo_WhenAShaderSamplesIt_ThenItHasWhatWasDrawn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(GpuFormat.Rgba8Unorm);
        var pixels = WritePixels();
        var texture = CreateTexture(GpuFormat.Rgba8Unorm, hasMipmaps: false);
        var middle = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;

        var commands = _commandPool.Begin();
        commands.CopyToTexture(_heap, PixelsOffset, texture);
        Draw(commands, middle, texture, 0, 0);
        Draw(commands, _target, middle, 0, SecondArgumentsOffset);

        Assert.Equal(pixels, Finish(commands));
    }

    [Fact]
    public void WhenCopiesAndMipmapsThatCannotWorkAreMade_ThenEachIsAProblem()
    {
        InitializeOrSkip(GpuFormat.Rgba8Unorm);
        _ = WritePixels();
        var texture = CreateTexture(GpuFormat.Rgba8Unorm, hasMipmaps: false);

        var commands = _commandPool.Begin();
        commands.CopyToTexture(_heap, HeapSize - BytesPerPixel, texture);
        commands.CopyToTexture(_heap, -BytesPerPixel, texture);
        commands.CopyToTexture(_heap, 1, texture);
        commands.GenerateMipmaps(texture);
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = _target });
        commands.CopyToTexture(_heap, PixelsOffset, texture);
        commands.EndRenderPass();
        _ = Finish(commands);

        Assert.Equal(5, LogMessages.Messages.Count);
    }

    [Theory]
    [InlineData(0, 4, GpuFormat.Rgba8Unorm, ErrorCode.OutOfRange)]
    [InlineData(4, -1, GpuFormat.Rgba8Unorm, ErrorCode.OutOfRange)]
    [InlineData(20000, 4, GpuFormat.Rgba8Unorm, ErrorCode.OutOfRange)]
    [InlineData(4, 4, GpuFormat.None, ErrorCode.NotSupported)]
    public void WhenATextureIsMadeWithoutASizeOrAFormatThatWorks_ThenItIsAnError(
        int width,
        int height,
        GpuFormat format,
        ErrorCode expected)
    {
        InitializeOrSkip(GpuFormat.Rgba8Unorm);

        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = format
        };
        var texture = GpuDevice.CreateTexture(textureOptions);

        Assert.True(texture.IsError);
        Assert.Equal(expected, texture.Error.Code);
    }

    private static GpuTexture CreateTexture(GpuFormat format, bool hasMipmaps)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = Size,
            Height = Size,
            Format = format,
            HasMipmaps = hasMipmaps
        };
        return GpuDevice.CreateTexture(textureOptions).Value;
    }

    private void InitializeOrSkip(GpuFormat format)
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _heap = GpuDevice.CreateHeap(HeapSize).Value;
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _target = GpuDevice.CreateRenderTexture(Size, Size, format).Value;
        var shader = Shaders.Image;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = format
        };
        _pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var samplerOptions = new GpuSamplerOptions
        {
            Filter = GpuFilter.Nearest,
            MipmapFilter = GpuMipmapFilter.Nearest
        };
        _pixelated = GpuDevice.CreateSampler(samplerOptions).Value;
    }

    private uint[] WritePixels()
    {
        var pixels = _heap.GetSpan<uint>(PixelsOffset, PixelCount);
        for (var i = 0; i < PixelCount; i++)
        {
            pixels[i] = 0xFF000000 | ((uint)i * 0x0F0A05);
        }

        return pixels.ToArray();
    }

    private void Draw(
        GpuCommands commands,
        GpuTexture target,
        GpuTexture image,
        float mipmap,
        long argumentsOffset)
    {
        _heap.Get<Image>(argumentsOffset) = new Image
        {
            Texture = image.GpuId,
            Pixelated = _pixelated.GpuId,
            Mipmap = mipmap
        };
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = new ColorSrgb(255, 255, 255)
        };
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(_pipeline);
        commands.Draw(_heap.GpuAddressAt(argumentsOffset), 3);
        commands.EndRenderPass();
    }

    private uint[] Finish(GpuCommands commands)
    {
        commands.End();
        GpuDevice.Submit(commands, _completion, 1);
        _completion.Wait(1);
        var pixels = new byte[PixelCount * BytesPerPixel];
        _target.ReadPixels(pixels);
        var result = new uint[PixelCount];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
