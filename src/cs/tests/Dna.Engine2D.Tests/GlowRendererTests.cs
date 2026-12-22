// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class GlowRendererTests : IDisposable
{
    private const int Size = 64;
    private const int Middle = Size / 2;
    private const int BytesPerPixel = 4;
    private const float Strength = 1;
    private const int SmallestStep = (int)GlowRenderer.MaximumStrength;
    private const uint Black = 0xFF000000;
    private const uint White = 0xFFFFFFFF;
    private const uint Gray = 0xFF606060;
    private const uint Red = 0xFF0000FF;
    private const uint HalfWhite = 0x80FFFFFF;

    private readonly World _world;
    private GpuHeap _pixels;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;
    private Renderer _renderer;
    private GlowRenderer _glowRenderer;
    private ulong _submitCount;

    public GlowRendererTests()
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

        _glowRenderer.Destroy();
        _renderer.Destroy();
        GpuDevice.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void AnEntityWithAGlowShinesOnWhatIsAroundIt()
    {
        InitializeOrSkip();
        _ = CreateSquare(White).Set(new Glow { Strength = Strength });

        var pixels = Draw();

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
        _ = CreateSquare(White).Set(new Glow { Strength = Strength });

        var pixels = Draw();

        var right = RedAt(pixels, Middle + 6, Middle);
        Assert.InRange(RedAt(pixels, Middle - 7, Middle), right - SmallestStep, right + SmallestStep);
        Assert.InRange(RedAt(pixels, Middle, Middle + 6), right - SmallestStep, right + SmallestStep);
        Assert.InRange(RedAt(pixels, Middle, Middle - 7), right - SmallestStep, right + SmallestStep);
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(GlowRenderer.MaximumStrength)]
    public void AStrongerGlowIsBrighter(float strength)
    {
        InitializeOrSkip();
        var square = CreateSquare(Gray).Set(new Glow { Strength = strength / 2 });
        var weaker = RedAt(Draw(), Middle + 6, Middle);
        square.Get<Glow>().Strength = strength;

        Assert.True(RedAt(Draw(), Middle + 6, Middle) > weaker);
    }

    [Fact]
    public void WithoutAGlowThePictureStaysAsItIs()
    {
        InitializeOrSkip();
        _ = CreateSquare(White);

        AssertOnlyASquare(White, Draw());
    }

    [Fact]
    public void AGlowThatEndsLeavesThePictureAsItIs()
    {
        InitializeOrSkip();
        var square = CreateSquare(White).Set(new Glow { Strength = Strength });
        _ = Draw();
        square.Get<Glow>().Strength = 0;

        AssertOnlyASquare(White, Draw());
    }

    [Fact]
    public void AGlowBehindAnotherSpriteIsHidden()
    {
        InitializeOrSkip();
        _ = CreateSquare(White).Set(new Glow { Strength = Strength });
        var front = CreateSquare(Red);
        front.Get<Transform>().Depth = 1;

        AssertOnlyASquare(Red, Draw());
    }

    [Fact]
    public void ABlendedSpriteGlowsAsMuchAsItIsSeen()
    {
        InitializeOrSkip();
        var square = CreateSquare(White).Set(new Glow { Strength = Strength });
        square.Get<Sprite>().Blend = GpuBlend.Alpha;
        var whole = RedAt(Draw(), Middle + 6, Middle);
        square.Destroy();
        var glass = CreateSquare(HalfWhite).Set(new Glow { Strength = Strength });
        glass.Get<Sprite>().Blend = GpuBlend.Alpha;

        Assert.InRange(RedAt(Draw(), Middle + 6, Middle), 1, whole - 1);
    }

    [Fact]
    public void ItsWorldPassIsAsLargeAsTheArea()
    {
        InitializeOrSkip();

        var target = GetWorldTarget(30, 20);
        var sameTarget = GetWorldTarget(30, 20);
        var width = target.Width;
        var height = target.Height;
        var widerTarget = GetWorldTarget(40, 20);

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

        Assert.True(_glowRenderer.IsAlive);
        _glowRenderer.Destroy();
        _glowRenderer.Destroy();

        Assert.False(_glowRenderer.IsAlive);
        default(GlowRenderer).Destroy();
    }

    private static int RedAt(
        uint[] pixels,
        int x,
        int y)
    {
        return (int)(pixels[(y * Size) + x] & 0xFF);
    }

    private static void AssertOnlyASquare(uint color, uint[] pixels)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isInSquare = x is >= Middle - 4 and < Middle + 4 && y is >= Middle - 4 and < Middle + 4;
                Assert.Equal(isInSquare ? color : Black, pixels[(y * Size) + x]);
            }
        }
    }

    private GpuTexture GetWorldTarget(int width, int height)
    {
        var area = new GpuViewport { Size = new Vector2(width, height) };
        return _glowRenderer.GetWorldPass(
            ref _renderer,
            area,
            default).ColorTarget;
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
        _glowRenderer = GlowRenderer.Create(GpuFormat.Rgba8Unorm).Value;
    }

    private Entity CreateSquare(uint color)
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
        return _world.CreateEntity().Set(Transform.Identity).Set(Sprite.Create(picture) with { Size = new Vector2(8) });
    }

    private uint[] Draw()
    {
        _world.Progress();
        var commands = _commandPool.Begin();
        var worldPass = _glowRenderer.GetWorldPass(
            ref _renderer,
            GpuViewport.Create(_target),
            new Vector4(0, 0, 0, 1));
        commands.BeginRenderPass(worldPass);
        _renderer.Draw(commands, _world, new Camera { Size = new Vector2(Size) });
        commands.EndRenderPass();
        _glowRenderer.Blur(commands, ref _renderer);
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = _target });
        _glowRenderer.Draw(commands);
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
