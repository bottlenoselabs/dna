// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class GlowRendererTests : IDisposable
{
    private const int Size = 64;
    private const int Middle = Size / 2;
    private const int BytesPerPixel = 4;
    private const float Strength = 1;
    private const int ManySprites = 1000;
    private const int RoomForAllButTheOrder = 2048;
    private const int SmallestStep = (int)GlowRenderer.MaximumStrength;
    private const uint Black = 0xFF000000;
    private const uint White = 0xFFFFFFFF;
    private const uint Gray = 0xFF606060;
    private const uint Red = 0xFF0000FF;
    private const uint Green = 0xFF00FF00;
    private const uint Blue = 0xFFFF0000;
    private const uint HalfWhite = 0x80FFFFFF;
    private const uint HalfBlack = 0x7F000000;
    private const uint BrightestExact = 0xFF66CC33;
    private const int ShownWhite = 236;

    private readonly World _world;
    private readonly MemoryStack _stack;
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
        _stack = MemoryStack.Create(Memory.Allocator);
        Transforms.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        _stack.Destroy();
        if (DnaGpu.IsInitialized)
        {
            DnaGpu.WaitIdle();
        }

        _glowRenderer.Destroy();
        _renderer.Destroy();
        DnaGpu.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void GivenASpriteWithAGlow_WhenItIsDrawn_ThenItShinesOnWhatIsAroundItAndFades()
    {
        InitializeOrSkip();
        _ = CreateSquare(White).Set(new Glow { Strength = Strength });

        var pixels = Draw();

        var beside = RedAt(pixels, Middle + 6, Middle);
        var farther = RedAt(pixels, Middle + 9, Middle);
        Assert.InRange(RedAt(pixels, Middle, Middle), byte.MaxValue - 1, byte.MaxValue);
        Assert.True(beside > farther);
        Assert.True(farther > 0);
        Assert.Equal(0, RedAt(pixels, Middle + 20, Middle));
    }

    [Fact]
    public void GivenASpriteWithAGlow_WhenItIsDrawn_ThenItShinesTheSameOnEverySide()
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
    public void GivenAGlow_WhenItGetsStronger_ThenItIsBrighter(float strength)
    {
        InitializeOrSkip();
        var square = CreateSquare(Gray).Set(new Glow { Strength = strength / 2 });
        var weaker = RedAt(Draw(), Middle + 6, Middle);
        square.Get<Glow>().Strength = strength;

        Assert.True(RedAt(Draw(), Middle + 6, Middle) > weaker);
    }

    [Fact]
    public void GivenASpriteWithoutAGlow_WhenItIsDrawn_ThenTheImageStaysAsItIs()
    {
        InitializeOrSkip();
        _ = CreateSquare(BrightestExact);

        AssertOnlyASquare(BrightestExact, Draw());
    }

    [Fact]
    public void GivenAGlow_WhenItEnds_ThenTheImageStaysAsItIs()
    {
        InitializeOrSkip();
        var square = CreateSquare(BrightestExact).Set(new Glow { Strength = Strength });
        _ = Draw();
        square.Get<Glow>().Strength = 0;

        AssertOnlyASquare(BrightestExact, Draw());
    }

    [Fact]
    public void GivenFrameMemoryWithoutRoomForTheOrderOfTheSprites_WhenOneOfThemGlows_ThenNothingShines()
    {
        InitializeOrSkip();
        _ = CreateSquare(White).Set(new Glow { Strength = Strength });
        for (var i = 1; i < ManySprites; i++)
        {
            _ = _world.CreateEntity().Set(Transform.Identity).Set(new Sprite { Image = 1 });
        }

        var spriteBytes = ManySprites * System.Runtime.CompilerServices.Unsafe.SizeOf<SpriteInstance>();
        _commandPool.Destroy();
        _commandPool = DnaGpu.CreateCommandPool(spriteBytes + RoomForAllButTheOrder).Value;

        Assert.All(Draw(), static pixel => Assert.Equal(Black, pixel));
    }

    [Fact]
    public void GivenFrameMemoryWithoutRoomForTheGlow_WhenSpritesThatGlowAreDrawn_ThenTheyAreDrawnWithoutIt()
    {
        InitializeOrSkip();
        var square = CreateSquare(BrightestExact);
        var sprite = square.Get<Sprite>();
        _ = square.Set(new Glow { Strength = Strength });
        for (var i = 1; i < ManySprites; i++)
        {
            _ = _world.CreateEntity().Set(Transform.Identity).Set(sprite).Set(new Glow { Strength = Strength });
        }

        var spriteBytes = ManySprites * System.Runtime.CompilerServices.Unsafe.SizeOf<SpriteInstance>();
        var orderBytes = ManySprites * sizeof(uint);
        _commandPool.Destroy();
        _commandPool = DnaGpu.CreateCommandPool(spriteBytes + orderBytes + RoomForAllButTheOrder).Value;

        AssertOnlyASquare(BrightestExact, Draw());
    }

    [Fact]
    public void WhenADefaultDrawerDraws_ThenNothingIsDrawn()
    {
        InitializeOrSkip();
        var commands = _commandPool.Begin();
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = _target });
        default(GlowFrameDrawer).Blur(commands, default);
        default(GlowFrameDrawer).Draw(commands, default);
        commands.EndRenderPass();

        Assert.All(SubmitAndRead(commands), static pixel => Assert.Equal(0u, pixel));
    }

    [Fact]
    public void GivenADrawerOfAGlow_WhenTheNextFramesIsCreatedWithoutAGlowBeforeItDraws_ThenItShines()
    {
        InitializeOrSkip();
        var square = CreateSquare(White).Set(new Glow { Strength = Strength });
        _world.Progress();
        var commands = _commandPool.Begin();
        var world = CreateWorldDrawer(commands);
        square.Get<Glow>().Strength = 0;
        _world.Progress();
        _ = CreateWorldDrawer(commands);

        var pixels = DrawAndRead(commands, world);

        Assert.True(RedAt(pixels, Middle + 6, Middle) > 0);
    }

    [Fact]
    public void GivenAGlowBehindAnotherSprite_WhenItIsDrawn_ThenItIsHidden()
    {
        InitializeOrSkip();
        _ = CreateSquare(White).Set(new Glow { Strength = Strength });
        var front = CreateSquare(BrightestExact);
        front.Get<Transform>().Depth = 1;

        AssertOnlyASquare(BrightestExact, Draw());
    }

    [Fact]
    public void GivenASpriteWithoutAGlowMadeBeforeOneWithAGlow_WhenTheyAreDrawn_ThenOnlyTheSecondShines()
    {
        InitializeOrSkip();
        _ = CreateSquare(White).Set(Transform.Create(new Vector2(-20, 0)));
        _ = CreateSquare(White).Set(new Glow { Strength = Strength });

        var pixels = Draw();

        Assert.True(RedAt(pixels, Middle + 6, Middle) > 0);
        Assert.InRange(RedAt(pixels, Middle - 20, Middle), ShownWhite - 1, ShownWhite + 1);
        Assert.Equal(0, RedAt(pixels, Middle - 26, Middle));
    }

    [Fact]
    public void GivenAHalfClearSpriteWithAGlow_WhenItIsDrawn_ThenItGlowsLessThanAWholeOne()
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
    public void GivenTwoLights_WhenTheyAreDrawn_ThenTheyAreBrighterThanOne()
    {
        InitializeOrSkip();
        CreateSquare(White).Get<Sprite>().Blend = GpuBlend.Add;
        var one = RedAt(Draw(), Middle, Middle);
        CreateSquare(White).Get<Sprite>().Blend = GpuBlend.Add;

        var two = RedAt(Draw(), Middle, Middle);

        Assert.InRange(one, ShownWhite - 1, ShownWhite + 1);
        Assert.InRange(two, byte.MaxValue - 1, byte.MaxValue);
    }

    [Fact]
    public void GivenTwoRedLights_WhenTheyAreDrawn_ThenTheyAreAPalerRed()
    {
        InitializeOrSkip();
        CreateSquare(Red).Get<Sprite>().Blend = GpuBlend.Add;
        var one = GreenAt(Draw(), Middle, Middle);
        CreateSquare(Red).Get<Sprite>().Blend = GpuBlend.Add;

        var two = GreenAt(Draw(), Middle, Middle);

        Assert.InRange(one, 1, 10);
        Assert.InRange(two, 70, 82);
    }

    [Theory]
    [InlineData(Red, 0)]
    [InlineData(Green, 8)]
    [InlineData(Blue, 16)]
    public void GivenABrightColor_WhenItIsDrawn_ThenItIsAsBrightAsWhite(uint color, int shift)
    {
        InitializeOrSkip();
        _ = CreateSquare(color);

        var pixel = Draw()[(Middle * Size) + Middle];

        Assert.InRange((int)((pixel >> shift) & 0xFF), ShownWhite - 1, ShownWhite + 1);
    }

    [Fact]
    public void GivenARedSprite_WhenItGetsAGlow_ThenItIsAPalerRed()
    {
        InitializeOrSkip();
        var square = CreateSquare(Red);
        var without = GreenAt(Draw(), Middle, Middle);
        _ = square.Set(new Glow { Strength = Strength });

        Assert.True(GreenAt(Draw(), Middle, Middle) > without + SmallestStep);
    }

    [Fact]
    public void GivenTwoLightsUnderADarkGlass_WhenTheyAreDrawn_ThenTheirLightAboveWhiteIsKept()
    {
        InitializeOrSkip();
        CreateSquare(White).Get<Sprite>().Blend = GpuBlend.Add;
        CreateSquare(White).Get<Sprite>().Blend = GpuBlend.Add;
        var glass = CreateSquare(HalfBlack);
        glass.Get<Sprite>().Blend = GpuBlend.Alpha;
        glass.Get<Transform>().Depth = 1;

        var pixels = Draw();

        Assert.InRange(RedAt(pixels, Middle, Middle), ShownWhite - 1, ShownWhite + 1);
    }

    [Fact]
    public void WhenTheWorldPassIsAskedFor_ThenItsTargetIsAsLargeAsTheAreaAndKeptUntilTheAreaChanges()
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
    public void WhenAGlowRendererIsDestroyedTwice_ThenItIsNotAlive()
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

    private static int GreenAt(
        uint[] pixels,
        int x,
        int y)
    {
        return (int)((pixels[(y * Size) + x] >> 8) & 0xFF);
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
        return CreateGlowDrawer(area).WorldPass.ColorTarget;
    }

    private void InitializeOrSkip()
    {
        Assert.SkipUnless(DnaGpu.Api != GpuApi.None, "The tests run without a GPU, so nothing is drawn.");
        var initialized = DnaGpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        _pixels = DnaGpu.CreateHeap(BytesPerPixel).Value;
        _completion = DnaGpu.CreateTimeline().Value;
        _commandPool = DnaGpu.CreateCommandPool().Value;
        _target = DnaGpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        _renderer = Renderer.Create(GlowRenderer.WorldFormat).Value;
        _glowRenderer = GlowRenderer.Create(GpuPixelFormat.Rgba8Unorm).Value;
    }

    private Entity CreateSquare(uint color)
    {
        _pixels.Get<uint>(0) = color;
        var textureOptions = new GpuTextureOptions
        {
            Width = 1,
            Height = 1,
            Format = GpuPixelFormat.Rgba8Unorm
        };
        var image = DnaGpu.CreateTexture(textureOptions).Value;
        var commands = _commandPool.Begin();
        commands.CopyToTexture(_pixels, 0, image);
        Submit(commands);
        var spriteImage = Sprites.AddImage(_world, image);
        return _world.CreateEntity().Set(Transform.Identity).Set(Sprite.Create(spriteImage) with { Size = new Vector2(8) });
    }

    private uint[] Draw()
    {
        _world.Progress();
        var commands = _commandPool.Begin();
        return DrawAndRead(commands, CreateWorldDrawer(commands));
    }

    private GlowFrameDrawer CreateGlowDrawer(GpuViewport area)
    {
        return _glowRenderer.CreateFrameDrawer(
            ref _renderer,
            area,
            new Color(0, 0, 0));
    }

    private WorldFrameDrawer CreateWorldDrawer(GpuCommands commands)
    {
        return _renderer.CreateFrameDrawer(
            _world,
            new Camera { Size = new Vector2(Size) },
            1,
            new MemoryAllocatorLinearCpu(_stack),
            commands.MemoryGpu);
    }

    private uint[] DrawAndRead(GpuCommands commands, in WorldFrameDrawer world)
    {
        var glow = CreateGlowDrawer(GpuViewport.Create(_target));
        commands.BeginRenderPass(glow.WorldPass);
        world.Draw(commands);
        commands.EndRenderPass();
        glow.Blur(commands, world);
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _target,
            ClearColor = new Color(0, 0, 0)
        };
        commands.BeginRenderPass(renderPass);
        glow.Draw(commands, world);
        commands.EndRenderPass();
        return SubmitAndRead(commands);
    }

    private uint[] SubmitAndRead(GpuCommands commands)
    {
        Submit(commands);
        var bytes = new byte[Size * Size * BytesPerPixel];
        _target.ReadPixels(bytes);
        var pixels = new uint[Size * Size];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i * BytesPerPixel));
        }

        return pixels;
    }

    private void Submit(GpuCommands commands)
    {
        commands.End();
        _submitCount++;
        DnaGpu.Submit(commands, _completion, _submitCount);
        _completion.Wait(_submitCount);
        _commandPool.Reset();
        _stack.Clear();
    }
}
