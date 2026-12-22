// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class GlowTests : IDisposable
{
    private const int Size = 64;
    private const int Middle = Size / 2;
    private const int BytesPerPixel = 4;
    private const float LeastBrightness = 0.5f;
    private const uint Black = 0xFF000000;
    private const uint White = 0xFFFFFFFF;
    private const uint Gray = 0xFF606060;

    private readonly World _world;
    private GpuHeap _pixels;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;
    private Renderer _renderer;
    private Glow _glow;
    private ulong _submitCount;

    public GlowTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Glow"u8);
        Transforms.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        if (GpuDevice.IsInitialized)
        {
            GpuDevice.WaitIdle();
        }

        _glow.Destroy();
        _renderer.Destroy();
        GpuDevice.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void WhatIsBrightShinesOnWhatIsAroundIt()
    {
        InitializeOrSkip();
        CreateSquare(White);

        var pixels = Draw(1);

        var beside = RedAt(pixels, Middle + 6, Middle);
        var farther = RedAt(pixels, Middle + 9, Middle);
        Assert.Equal(byte.MaxValue, RedAt(pixels, Middle, Middle));
        Assert.True(beside > farther);
        Assert.True(farther > 0);
        Assert.Equal(0, RedAt(pixels, Middle + 20, Middle));
    }

    [Fact]
    public void ItShinesAsFarOnEverySide()
    {
        InitializeOrSkip();
        CreateSquare(White);

        var pixels = Draw(1);

        var right = RedAt(pixels, Middle + 6, Middle);
        Assert.InRange(RedAt(pixels, Middle - 7, Middle), right - 1, right + 1);
        Assert.InRange(RedAt(pixels, Middle, Middle + 6), right - 1, right + 1);
        Assert.InRange(RedAt(pixels, Middle, Middle - 7), right - 1, right + 1);
    }

    [Theory]
    [InlineData(Gray, 1)]
    [InlineData(White, 0)]
    public void WithoutAnythingBrightOrAnyStrengthThePictureStaysAsItIs(uint color, float strength)
    {
        InitializeOrSkip();
        CreateSquare(color);

        var pixels = Draw(strength);

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isInSquare = x is >= Middle - 4 and < Middle + 4 && y is >= Middle - 4 and < Middle + 4;
                Assert.Equal(isInSquare ? color : Black, pixels[(y * Size) + x]);
            }
        }
    }

    [Fact]
    public void ItsWorldTargetIsAsLargeAsTheArea()
    {
        InitializeOrSkip();

        var target = _glow.GetWorldTarget(new GpuViewport { Size = new Vector2(30, 20) });
        var sameTarget = _glow.GetWorldTarget(new GpuViewport { Size = new Vector2(30, 20) });
        var width = target.Width;
        var height = target.Height;
        var widerTarget = _glow.GetWorldTarget(new GpuViewport { Size = new Vector2(40, 20) });

        Assert.Equal(30, width);
        Assert.Equal(20, height);
        Assert.Equal(target, sameTarget);
        Assert.Equal(40, widerTarget.Width);
        Assert.False(target.IsAlive);
    }

    [Fact]
    public void ItIsAliveUntilItIsDestroyed()
    {
        InitializeOrSkip();

        Assert.True(_glow.IsAlive);
        _glow.Destroy();
        _glow.Destroy();

        Assert.False(_glow.IsAlive);
        default(Glow).Destroy();
    }

    private static int RedAt(
        uint[] pixels,
        int x,
        int y)
    {
        return (int)(pixels[(y * Size) + x] & 0xFF);
    }

    private void InitializeOrSkip()
    {
        Assert.SkipUnless(GpuDevice.Api != GpuApi.None, "Built without a GPU, so nothing is drawn.");
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        _pixels = GpuDevice.CreateHeap(BytesPerPixel).Value;
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        _renderer = Renderer.Create(GpuFormat.Rgba8Unorm).Value;
        _glow = Glow.Create(GpuFormat.Rgba8Unorm).Value;
    }

    private void CreateSquare(uint color)
    {
        _pixels.Get<uint>(0) = color;
        var textureOptions = new GpuTextureOptions
        {
            Width = 1,
            Height = 1,
            Format = GpuFormat.Rgba8Unorm
        };
        var picture = GpuDevice.CreateTexture(textureOptions).Value;
        var commands = _commandPool.Begin();
        commands.CopyToTexture(_pixels, 0, picture);
        Submit(commands);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(Sprite.Create(picture) with { Size = new Vector2(8) });
    }

    private uint[] Draw(float strength)
    {
        _world.Progress();
        var commands = _commandPool.Begin();
        var worldTarget = _glow.GetWorldTarget(GpuViewport.Create(_target));
        var worldPass = new GpuRenderPass
        {
            ColorTarget = worldTarget,
            ClearColor = new Vector4(0, 0, 0, 1),
            DepthTarget = _renderer.GetDepthTarget(worldTarget)
        };
        commands.BeginRenderPass(worldPass);
        _renderer.Draw(commands, _world, new Camera { Size = new Vector2(Size) });
        commands.EndRenderPass();
        _glow.Blur(commands, LeastBrightness);
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = _target });
        _glow.Draw(commands, strength);
        commands.EndRenderPass();
        Submit(commands);

        var bytes = new byte[Size * Size * BytesPerPixel];
        _target.ReadPixels(bytes);
        var pixels = new uint[Size * Size];
        Buffer.BlockCopy(bytes, 0, pixels, 0, bytes.Length);
        return pixels;
    }

    private void Submit(GpuCommands commands)
    {
        commands.End();
        _submitCount++;
        GpuDevice.Submit(commands, _completion, _submitCount);
        _completion.Wait(_submitCount);
        _commandPool.Reset();
    }
}
