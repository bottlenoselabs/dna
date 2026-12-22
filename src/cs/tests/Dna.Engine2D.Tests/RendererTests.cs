// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed partial class RendererTests : IDisposable
{
    private const int Size = 8;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 4096;
    private const float QuarterTurn = MathF.PI / 2;
    private const uint Black = 0xFF000000;
    private const uint Red = 0xFF0000FF;
    private const uint Green = 0xFF00FF00;
    private const uint Blue = 0xFFFF0000;
    private const uint White = 0xFFFFFFFF;
    private const uint HalfGreen = 0x8000FF00;
    private const uint HalfBlue = 0x80FF0000;
    private const uint Nothing = 0x00000000;

    private readonly World _world;
    private GpuHeap _pixels;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;
    private Renderer _renderer;
    private long _pixelsOffset;
    private ulong _submitCount;

    public RendererTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Sprites"u8);
        Transforms.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        if (GpuDevice.IsInitialized)
        {
            GpuDevice.WaitIdle();
        }

        _renderer.Destroy();
        GpuDevice.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void ASpriteIsDrawnAroundWhereItsTransformPutsIt()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(2, 2) };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-3, 3))).Set(sprite);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(x < 2 && y < 2 ? Red : Black, pixels[(y * Size) + x]);
            }
        }
    }

    [Fact]
    public void SpritesWithDifferentPicturesAreDrawnTogether()
    {
        InitializeOrSkip(default);
        var half = new Vector2(4, 8);
        var left = Sprite.Create(CreatePicture(Red)) with { Size = half };
        var right = Sprite.Create(CreatePicture(Green)) with { Size = half };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(left);
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(2, 0))).Set(right);

        AssertHalves(Draw(), Red, Green);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSpriteWithTheHigherDepthIsOnTop(bool isNearMadeFirst)
    {
        InitializeOrSkip(default);
        var far = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size) };
        var near = Sprite.Create(CreatePicture(Green)) with { Size = new Vector2(Size) };
        if (isNearMadeFirst)
        {
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 2 }).Set(near);
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(far);
        }
        else
        {
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(far);
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 2 }).Set(near);
        }

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Theory]
    [InlineData(int.MinValue, -8_388_607)]
    [InlineData(-1, 0)]
    [InlineData(8_388_606, 8_388_607)]
    [InlineData(8_388_606, int.MaxValue)]
    public void DepthsThatAreOneApartAreToldApart(int farDepth, int nearDepth)
    {
        InitializeOrSkip(default);
        var far = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size) };
        var near = Sprite.Create(CreatePicture(Green)) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = nearDepth }).Set(near);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = farDepth }).Set(far);

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void AChildsDepthIsOnTopOfItsParents()
    {
        InitializeOrSkip(default);
        var back = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size) };
        var front = Sprite.Create(CreatePicture(Green)) with { Size = new Vector2(Size) };
        var layer = _world.CreateEntity().Set(Transform.Identity with { Depth = 10 });
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(front).Add<ChildOf>(layer);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 5 }).Set(back);

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void ACutOutSpriteLeavesOutItsClearPixels()
    {
        InitializeOrSkip(default);
        var behind = Sprite.Create(CreatePicture(Blue)) with { Size = new Vector2(Size) };
        var halfClear = Sprite.Create(CreatePicture(2, 1, [Red, Nothing])) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(halfClear);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(behind);

        AssertHalves(Draw(), Red, Blue);
    }

    [Fact]
    public void ABlendedSpriteMixesWithWhatIsBehindIt()
    {
        InitializeOrSkip(default);
        var behind = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size) };
        var glass = CreateGlass(HalfBlue);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(glass);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(behind);

        Assert.All(Draw(), static pixel => AssertNear(0xFF800080, pixel));
    }

    [Fact]
    public void ABlendedSpriteBehindACutOutOneIsCovered()
    {
        InitializeOrSkip(default);
        var front = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size) };
        var glass = CreateGlass(HalfBlue);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = -1 }).Set(glass);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(front);

        Assert.All(Draw(), static pixel => Assert.Equal(Red, pixel));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BlendedSpritesAreDrawnFromFarToNear(bool isNearMadeFirst)
    {
        InitializeOrSkip(default);
        var far = CreateGlass(HalfGreen);
        var near = CreateGlass(HalfBlue);
        if (isNearMadeFirst)
        {
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 2 }).Set(near);
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(far);
        }
        else
        {
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(far);
            _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 2 }).Set(near);
        }

        Assert.All(Draw(), static pixel => AssertNear(0xFF804000, pixel));
    }

    [Fact]
    public void OfTwoCutOutSpritesWithTheSameDepthTheOneMadeLaterIsOnTop()
    {
        InitializeOrSkip(default);
        var first = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size) };
        var later = Sprite.Create(CreatePicture(Green)) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(first);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(later);

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void OfTwoBlendedSpritesWithTheSameDepthTheOneMadeLaterIsOnTop()
    {
        InitializeOrSkip(default);
        var first = CreateGlass(HalfGreen);
        var later = CreateGlass(HalfBlue);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(first);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(later);

        Assert.All(Draw(), static pixel => AssertNear(0xFF804000, pixel));
    }

    [Fact]
    public void AHiddenSpriteAndWhatIsUnderItArentDrawn()
    {
        InitializeOrSkip(default);
        var body = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size) };
        var hat = Sprite.Create(CreatePicture(Green)) with { Size = new Vector2(Size) };
        var character = _world.CreateEntity().Set(Transform.Identity).Set(body).Add<Hidden>();
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(hat).Add<ChildOf>(character);

        Assert.All(Draw(), static pixel => Assert.Equal(Black, pixel));

        character.Remove<Hidden>();

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void AWholePictureIsDrawnTheRightWayUp()
    {
        InitializeOrSkip(default);
        var quarters = Sprite.Create(CreatePicture(2, 2, [Red, Green, Blue, White])) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(quarters);

        var pixels = Draw();

        Assert.Equal(Red, pixels[PixelAt(1, 1)]);
        Assert.Equal(Green, pixels[PixelAt(6, 1)]);
        Assert.Equal(Blue, pixels[PixelAt(1, 6)]);
        Assert.Equal(White, pixels[PixelAt(6, 6)]);
    }

    [Fact]
    public void ASpriteShowsThePartOfItsPictureThatItsSourceIs()
    {
        InitializeOrSkip(default);
        var picture = CreatePicture(2, 2, [Red, Green, Blue, White]);
        var bottomLeft = Sprite.Create(picture, new Vector2(0, 1), new Vector2(1, 1));
        Assert.Equal(new Vector2(1, 1), bottomLeft.Size);
        bottomLeft.Size = new Vector2(Size);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(bottomLeft);

        Assert.All(Draw(), static pixel => Assert.Equal(Blue, pixel));
    }

    [Fact]
    public void ASpriteIsAsLargeAsItsPictureUnlessItSaysOtherwise()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(CreatePicture(4, 2, [Red, Red, Red, Red, Red, Red, Red, Red]));
        Assert.Equal(new Vector2(4, 2), sprite.Size);
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 3))).Set(sprite);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(x < 4 && y < 2 ? Red : Black, pixels[(y * Size) + x]);
            }
        }
    }

    [Fact]
    public void ASpriteTurnsCounterclockwiseAndGrowsWithItsTransform()
    {
        InitializeOrSkip(default);
        var leftAndRight = Sprite.Create(CreatePicture(2, 1, [Red, Green])) with { Size = new Vector2(4, 4) };
        _ = _world.CreateEntity().Set(Transform.Create(Vector2.Zero, QuarterTurn, 2)).Set(leftAndRight);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(y < Size / 2 ? Green : Red, pixels[(y * Size) + x]);
            }
        }
    }

    [Fact]
    public void ASpriteThatIsMirroredIsStillDrawn()
    {
        InitializeOrSkip(default);
        var leftAndRight = Sprite.Create(CreatePicture(2, 1, [Red, Green])) with { Size = new Vector2(Size) };
        var mirrored = Transform.Identity;
        mirrored.Matrix.M11 = -1;
        _ = _world.CreateEntity().Set(mirrored).Set(leftAndRight);

        AssertHalves(Draw(), Green, Red);
    }

    [Fact]
    public void TheCameraShowsThePartOfTheWorldAroundIt()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(50, 100) };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(1000 - 25, 500))).Set(sprite);
        var camera = new Camera
        {
            Position = new Vector2(1000, 500),
            Size = new Vector2(100, 100)
        };

        AssertHalves(Draw(camera), Red, Black);
    }

    [Theory]
    [InlineData(0, -4)]
    [InlineData(0.5f, -2)]
    [InlineData(1, 0)]
    public void ASpriteMovesWithItsShareOfTheCamera(float cameraShare, int movedPixels)
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(2, 2) };
        var layer = _world.CreateEntity().Set(Transform.Identity).Set(new Parallax { CameraShare = cameraShare });
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(1, 1))).Set(sprite).Add<ChildOf>(layer);
        var camera = new Camera
        {
            Position = new Vector2(4, 0),
            Size = new Vector2(Size)
        };

        AssertSquareAt(4 + movedPixels, Draw(camera));
    }

    [Fact]
    public void ASpriteAtTheWorldPositionOfAPixelIsDrawnOnThatPixel()
    {
        InitializeOrSkip(default);
        const int pixelX = 2;
        const int pixelY = 5;
        var camera = new Camera
        {
            Position = new Vector2(1000, 500),
            Size = new Vector2(80, 40)
        };
        var middleOfPixel = new Vector2(pixelX + 0.5f, pixelY + 0.5f);
        var position = camera.GetWorldPosition(middleOfPixel, new Vector2(Size));
        var sprite = Sprite.Create(CreatePicture(Red)) with { Size = camera.Size / Size };
        _ = _world.CreateEntity().Set(Transform.Create(position)).Set(sprite);

        var pixels = Draw(camera);

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(x == pixelX && y == pixelY ? Red : Black, pixels[(y * Size) + x]);
            }
        }
    }

    [Fact]
    public void WhatWasDrawnChangesWithTheNextFrame()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(4, 8) };
        var entity = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(sprite);

        AssertHalves(Draw(), Red, Black);

        entity.Get<Transform>().Matrix.Translation = new Vector2(2, 0);

        AssertHalves(Draw(), Black, Red);
        AssertHalves(Draw(), Black, Red);

        entity.Destroy();

        AssertHalves(Draw(), Black, Black);
    }

    [Fact]
    public void ASecondRendererDrawsAnotherViewInTheSameFrame()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(CreatePicture(Red)) with { Size = new Vector2(Size / 2, Size) };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(sprite);
        var secondTarget = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var secondRenderer = Renderer.Create(GpuFormat.Rgba8Unorm).Value;
        var camera = new Camera { Size = new Vector2(Size) };
        var secondCamera = new Camera
        {
            Position = new Vector2(-4, 0),
            Size = new Vector2(Size)
        };
        _world.Progress();

        var commands = _commandPool.Begin();
        DrawView(
            commands,
            ref _renderer,
            _target,
            camera);
        DrawView(
            commands,
            ref secondRenderer,
            secondTarget,
            secondCamera);
        Submit(commands);
        var pixels = ReadPixels(_target);
        var secondPixels = ReadPixels(secondTarget);
        secondRenderer.Destroy();

        AssertHalves(pixels, Red, Black);
        AssertHalves(secondPixels, Black, Red);
    }

    [Fact]
    public void SpritesPastTheMostItWasMadeForAreLeftOut()
    {
        InitializeOrSkip(new RendererOptions { MaximumSpriteCount = 1 });
        Assert.Equal(1, _renderer.MaximumSpriteCount);
        var half = new Vector2(4, 8);
        var left = Sprite.Create(CreatePicture(Red)) with { Size = half };
        var right = Sprite.Create(CreatePicture(Green)) with { Size = half };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(left);
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(2, 0))).Set(right);

        AssertHalves(Draw(), Red, Black);
    }

    [Fact]
    public void ASpriteWithoutAPictureIsLeftOut()
    {
        InitializeOrSkip(default);
        var sprite = new Sprite { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(sprite);

        Assert.All(Draw(), static pixel => Assert.Equal(Black, pixel));
    }

    [Fact]
    public void ALinearFilterBlendsThePixelsOfAPicture()
    {
        InitializeOrSkip(new RendererOptions { Filter = GpuFilter.Linear });
        var blackAndWhite = Sprite.Create(CreatePicture(2, 1, [Black, White])) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(blackAndWhite);

        var pixels = Draw();

        var nearTheMiddle = pixels[PixelAt(3, 4)] & 0xFF;
        Assert.InRange(nearTheMiddle, 1u, 254u);
    }

    [Fact]
    public void ItCantBeMadeForFewerThanOneSprite()
    {
        InitializeGpuOrSkip();

        var result = Renderer.Create(GpuFormat.Rgba8Unorm, new RendererOptions { MaximumSpriteCount = -1 });

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void ItIsAliveUntilItIsDestroyed()
    {
        InitializeGpuOrSkip();
        var renderer = Renderer.Create(GpuFormat.Rgba8Unorm).Value;
        Assert.True(renderer.IsAlive);
        Assert.Equal(Renderer.DefaultMaximumSpriteCount, renderer.MaximumSpriteCount);

        renderer.Destroy();
        renderer.Destroy();

        Assert.False(renderer.IsAlive);
        Assert.False(default(Renderer).IsAlive);
        default(Renderer).Destroy();
    }

    private static int PixelAt(int x, int y)
    {
        return (y * Size) + x;
    }

    private static void AssertHalves(
        uint[] pixels,
        uint left,
        uint right)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(x < Size / 2 ? left : right, pixels[(y * Size) + x]);
            }
        }
    }

    private static void AssertSquareAt(int left, uint[] pixels)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isInSquare = x >= left && x < left + 2 && y is 2 or 3;
                Assert.Equal(isInSquare ? Red : Black, pixels[PixelAt(x, y)]);
            }
        }
    }

    private static void AssertNear(uint expected, uint actual)
    {
        for (var shift = 0; shift < 32; shift += 8)
        {
            var expectedPart = (int)((expected >> shift) & 0xFF);
            var actualPart = (int)((actual >> shift) & 0xFF);
            Assert.InRange(actualPart, expectedPart - 1, expectedPart + 1);
        }
    }

    private static void InitializeGpuOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
    }

    private void InitializeOrSkip(RendererOptions options)
    {
        Assert.SkipUnless(GpuDevice.Api != GpuApi.None, "Built without a GPU, so nothing is drawn.");
        InitializeGpuOrSkip();
        _pixels = GpuDevice.CreateHeap(HeapSize).Value;
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        _renderer = Renderer.Create(GpuFormat.Rgba8Unorm, options).Value;
    }

    private GpuTexture CreatePicture(uint color)
    {
        return CreatePicture(1, 1, [color]);
    }

    private Sprite CreateGlass(uint color)
    {
        var glass = Sprite.Create(CreatePicture(color));
        glass.Size = new Vector2(Size);
        glass.Blend = GpuBlend.Alpha;
        return glass;
    }

    private GpuTexture CreatePicture(
        int width,
        int height,
        uint[] colors)
    {
        colors.CopyTo(_pixels.GetSpan<uint>(_pixelsOffset, colors.Length));
        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = GpuFormat.Rgba8Unorm
        };
        var picture = GpuDevice.CreateTexture(textureOptions).Value;
        var commands = _commandPool.Begin();
        commands.CopyToTexture(_pixels, _pixelsOffset, picture);
        Submit(commands);
        _pixelsOffset += colors.Length * BytesPerPixel;
        return picture;
    }

    private uint[] Draw()
    {
        var camera = new Camera { Size = new Vector2(Size) };
        return Draw(camera);
    }

    private static uint[] ReadPixels(GpuTexture target)
    {
        var bytes = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(bytes);
        var pixels = new uint[Size * Size];
        Buffer.BlockCopy(bytes, 0, pixels, 0, bytes.Length);
        return pixels;
    }

    private uint[] Draw(Camera camera)
    {
        _world.Progress();
        var commands = _commandPool.Begin();
        DrawView(
            commands,
            ref _renderer,
            _target,
            camera);
        Submit(commands);
        return ReadPixels(_target);
    }

    private void DrawView(
        GpuCommands commands,
        ref Renderer renderer,
        GpuTexture target,
        Camera camera)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = new Vector4(0, 0, 0, 1),
            DepthTarget = renderer.GetDepthTarget(target)
        };
        commands.BeginRenderPass(renderPass);
        renderer.Draw(commands, _world, camera);
        commands.EndRenderPass();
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
