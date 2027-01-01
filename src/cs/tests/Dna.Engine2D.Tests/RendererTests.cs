// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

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
    private const uint HalfRed = 0x800000FF;
    private const uint HalfGreen = 0x8000FF00;
    private const uint HalfBlue = 0x80FF0000;
    private const uint Nothing = 0x00000000;

    private readonly World _world;
    private readonly MemoryStack _stack;
    private GpuHeap _pixels;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;
    private Renderer _renderer;
    private long _pixelsOffset;
    private ulong _submitCount;
    private float _stepFraction = 1;

    public RendererTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Sprites"u8);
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

        _renderer.Destroy();
        DnaGpu.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void WhenASpriteIsDrawn_ThenItIsAroundWhereItsTransformPutsIt()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with { Size = new Vector2(2, 2) };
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
    public void GivenSpritesWithDifferentImages_WhenTheyAreDrawn_ThenEachShowsItsOwn()
    {
        InitializeOrSkip(default);
        var half = new Vector2(4, 8);
        var left = Sprite.Create(AddImage(Red)) with { Size = half };
        var right = Sprite.Create(AddImage(Green)) with { Size = half };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(left);
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(2, 0))).Set(right);

        AssertHalves(Draw(), Red, Green);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenSpritesWithDifferentDepths_WhenTheyAreDrawn_ThenTheHigherIsOnTop(bool isNearMadeFirst)
    {
        InitializeOrSkip(default);
        var far = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var near = Sprite.Create(AddImage(Green)) with { Size = new Vector2(Size) };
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
    public void GivenDepthsAtTheEndsOfTheirRange_WhenSpritesAreDrawn_ThenTheHigherIsOnTop(int farDepth, int nearDepth)
    {
        InitializeOrSkip(default);
        var far = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var near = Sprite.Create(AddImage(Green)) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = nearDepth }).Set(near);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = farDepth }).Set(far);

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenAChildOfADeepLayer_WhenItIsDrawn_ThenItsDepthIsOnTopOfItsParents()
    {
        InitializeOrSkip(default);
        var back = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var front = Sprite.Create(AddImage(Green)) with { Size = new Vector2(Size) };
        var layer = _world.CreateEntity().Set(Transform.Identity with { Depth = 10 });
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(front).Add<ChildOf>(layer);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 5 }).Set(back);

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenACutOutSpriteWithClearPixels_WhenItIsDrawn_ThenTheyShowWhatIsBehind()
    {
        InitializeOrSkip(default);
        var behind = Sprite.Create(AddImage(Blue)) with { Size = new Vector2(Size) };
        var halfClear = Sprite.Create(AddImage(2, 1, [Red, Nothing])) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(halfClear);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(behind);

        AssertHalves(Draw(), Red, Blue);
    }

    [Fact]
    public void GivenASpriteBehindABlendedOne_WhenTheyAreDrawn_ThenTheyMix()
    {
        InitializeOrSkip(default);
        var behind = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var glass = CreateGlass(HalfBlue);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(glass);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(behind);

        Assert.All(Draw(), static pixel => AssertNear(0xFF800080, pixel));
    }

    [Fact]
    public void GivenABlendedSpriteBehindACutOutOne_WhenTheyAreDrawn_ThenItIsCovered()
    {
        InitializeOrSkip(default);
        var front = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var glass = CreateGlass(HalfBlue);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = -1 }).Set(glass);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(front);

        Assert.All(Draw(), static pixel => Assert.Equal(Red, pixel));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenBlendedSpritesAreDrawn_ThenTheyMixFromFarToNear(bool isNearMadeFirst)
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
    public void GivenTwoCutOutSpritesWithTheSameDepth_WhenTheyAreDrawn_ThenTheOneMadeLaterIsOnTop()
    {
        InitializeOrSkip(default);
        var first = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var later = Sprite.Create(AddImage(Green)) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(first);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(later);

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenTwoBlendedSpritesWithTheSameDepth_WhenTheyAreDrawn_ThenTheOneMadeLaterIsOnTop()
    {
        InitializeOrSkip(default);
        var first = CreateGlass(HalfGreen);
        var later = CreateGlass(HalfBlue);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(first);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(later);

        Assert.All(Draw(), static pixel => AssertNear(0xFF804000, pixel));
    }

    [Fact]
    public void GivenASpriteBehindOneThatAdds_WhenTheyAreDrawn_ThenItGetsBrighter()
    {
        InitializeOrSkip(default);
        var behind = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var light = CreateGlass(HalfGreen) with { Blend = GpuBlend.Add };
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(light);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(behind);

        Assert.All(Draw(), static pixel => AssertNear(0xFF0080FF, pixel));
    }

    [Fact]
    public void GivenGlassBetweenTwoLights_WhenTheyAreDrawn_ThenItDimsOnlyTheOneBehindIt()
    {
        InitializeOrSkip(default);
        var near = CreateGlass(HalfRed) with { Blend = GpuBlend.Add };
        var glass = CreateGlass(HalfBlue);
        var far = CreateGlass(HalfGreen) with { Blend = GpuBlend.Add };
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 3 }).Set(near);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 2 }).Set(glass);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(far);

        Assert.All(Draw(), static pixel => AssertNear(0xFF804080, pixel));
    }

    [Fact]
    public void GivenALightAndGlassWithTheSameDepth_WhenTheyAreDrawn_ThenTheLightIsOnTop()
    {
        InitializeOrSkip(default);
        var light = CreateGlass(HalfGreen) with { Blend = GpuBlend.Add };
        var glass = CreateGlass(HalfBlue);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(light);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(glass);

        Assert.All(Draw(), static pixel => AssertNear(0xFF808000, pixel));
    }

    [Fact]
    public void WhenASpriteIsHiddenAndShownAgain_ThenItAndWhatIsUnderItAreDrawnOnlyWhenShown()
    {
        InitializeOrSkip(default);
        var body = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        var hat = Sprite.Create(AddImage(Green)) with { Size = new Vector2(Size) };
        var character = _world.CreateEntity().Set(Transform.Identity).Set(body).Add<Hidden>();
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(hat).Add<ChildOf>(character);

        Assert.All(Draw(), static pixel => Assert.Equal(Black, pixel));

        character.Remove<Hidden>();

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void WhenAWholeImageIsDrawn_ThenItIsTheRightWayUp()
    {
        InitializeOrSkip(default);
        var quarters = Sprite.Create(AddImage(2, 2, [Red, Green, Blue, White])) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(quarters);

        var pixels = Draw();

        Assert.Equal(Red, pixels[PixelAt(1, 1)]);
        Assert.Equal(Green, pixels[PixelAt(6, 1)]);
        Assert.Equal(Blue, pixels[PixelAt(1, 6)]);
        Assert.Equal(White, pixels[PixelAt(6, 6)]);
    }

    [Fact]
    public void GivenASpriteOfAPartOfAnImage_WhenItIsDrawn_ThenItShowsOnlyThatPart()
    {
        InitializeOrSkip(default);
        var image = AddImage(2, 2, [Red, Green, Blue, White]);
        var bottomLeft = Sprite.Create(image, new Vector2(0, 1), new Vector2(1, 1));
        Assert.Equal(new Vector2(1, 1), bottomLeft.Size);
        bottomLeft.Size = new Vector2(Size);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(bottomLeft);

        Assert.All(Draw(), static pixel => Assert.Equal(Blue, pixel));
    }

    [Fact]
    public void GivenASpriteWithoutASize_WhenItIsDrawn_ThenItIsAsLargeAsItsImage()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(4, 2, [Red, Red, Red, Red, Red, Red, Red, Red]));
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
    public void GivenATurnedAndScaledSprite_WhenItIsDrawn_ThenItIsTurnedCounterclockwiseAndGrown()
    {
        InitializeOrSkip(default);
        var leftAndRight = Sprite.Create(AddImage(2, 1, [Red, Green])) with { Size = new Vector2(4, 4) };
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
    public void GivenAMirroredSprite_WhenItIsDrawn_ThenItShowsMirrored()
    {
        InitializeOrSkip(default);
        var leftAndRight = Sprite.Create(AddImage(2, 1, [Red, Green])) with { Size = new Vector2(Size) };
        var mirrored = Transform.Identity;
        mirrored.Matrix.M11 = -1;
        _ = _world.CreateEntity().Set(mirrored).Set(leftAndRight);

        AssertHalves(Draw(), Green, Red);
    }

    [Fact]
    public void GivenACameraInTheWorld_WhenTheWorldIsDrawn_ThenItShowsThePartAroundIt()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with { Size = new Vector2(50, 100) };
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
    public void GivenASpriteWithAShareOfTheCamera_WhenTheCameraMoves_ThenItMovesWithItsShare(float cameraShare, int movedPixels)
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with { Size = new Vector2(2, 2) };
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
    public void GivenASpriteAtTheWorldPositionOfAPixel_WhenItIsDrawn_ThenItIsOnThatPixel()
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
        var sprite = Sprite.Create(AddImage(Red)) with { Size = camera.Size / Size };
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
    public void WhenASpriteMovesAndIsDestroyed_ThenTheNextFrameShowsIt()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with { Size = new Vector2(4, 8) };
        var entity = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(sprite);

        AssertHalves(Draw(), Red, Black);

        entity.Get<Transform>().Matrix.Translation = new Vector2(2, 0);

        AssertHalves(Draw(), Black, Red);
        AssertHalves(Draw(), Black, Red);

        entity.Destroy();

        AssertHalves(Draw(), Black, Black);
    }

    [Fact]
    public void GivenASpriteThatMoved_WhenItIsDrawnBetweenSteps_ThenItIsPartOfTheWay()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with { Size = new Vector2(4, 8) };
        var entity = _world.CreateEntity().Set(Transform.Create(new Vector2(-6, 0))).Set(sprite);
        _world.Progress();
        entity.Get<Transform>().Matrix.Translation = new Vector2(2, 0);
        _stepFraction = 0.5f;

        var pixels = Draw();

        AssertHalves(pixels, Red, Black);
    }

    [Fact]
    public void GivenTwoRenderers_WhenBothDrawInAFrame_ThenEachShowsItsOwnView()
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size / 2, Size) };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(sprite);
        var secondTarget = DnaGpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var secondRenderer = Renderer.Create(GpuPixelFormat.Rgba8Unorm).Value;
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
    public void WhenARendererDrawsThreeViewsInAFrame_ThenEachShowsItsOwn()
    {
        InitializeOrSkip(default);
        var square = Sprite.Create(AddImage(Red)) with { Size = new Vector2(2) };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(1, 1))).Set(square);
        _world.Progress();
        var targets = new GpuTexture[3];
        var commands = _commandPool.Begin();
        for (var view = 0; view < targets.Length; view++)
        {
            targets[view] = DnaGpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
            var camera = new Camera
            {
                Position = new Vector2(view - 1, 0),
                Size = new Vector2(Size)
            };
            DrawView(
                commands,
                ref _renderer,
                targets[view],
                camera);
        }

        Submit(commands);

        for (var view = 0; view < targets.Length; view++)
        {
            AssertSquareAt((Size / 2) + 1 - view, ReadPixels(targets[view]));
        }
    }

    [Fact]
    public void GivenADrawer_WhenTheNextFramesIsCreatedBeforeItDraws_ThenItDrawsTheWorldAsItWas()
    {
        InitializeOrSkip(default);
        var half = new Vector2(Size / 2, Size);
        var left = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(Sprite.Create(AddImage(Red)) with { Size = half });
        var right = _world.CreateEntity().Set(Transform.Create(new Vector2(2, 0))).Set(Sprite.Create(AddImage(Green)) with { Size = half });
        var camera = new Camera { Size = new Vector2(Size) };
        _world.Progress();
        var commands = _commandPool.Begin();
        var drawer = CreateDrawer(commands, ref _renderer, camera);
        left.Get<Transform>().Depth = 1;
        right.Get<Transform>().Matrix.Translation = new Vector2(-2, 0);
        _world.Progress();
        _ = CreateDrawer(commands, ref _renderer, camera);

        AssertHalves(DrawAndRead(commands, drawer), Red, Green);
    }

    [Theory]
    [InlineData(GpuBlend.None)]
    [InlineData(GpuBlend.Alpha)]
    public void GivenSpritesOnTopOfEachOther_WhenADrawerDrawsTwice_ThenTheyKeepTheirOrder(GpuBlend blend)
    {
        InitializeOrSkip(default);
        ReadOnlySpan<int> depths = [1, 2, 0];
        ReadOnlySpan<uint> colors = [Red, Green, Blue];
        for (var i = 0; i < depths.Length; i++)
        {
            var sprite = Sprite.Create(AddImage(colors[i]));
            sprite.Size = new Vector2(Size);
            sprite.Blend = blend;
            _ = _world.CreateEntity().Set(Transform.Create(Vector2.Zero) with { Depth = depths[i] }).Set(sprite);
        }

        _world.Progress();
        var commands = _commandPool.Begin();
        var drawer = CreateDrawer(commands, ref _renderer, new Camera { Size = new Vector2(Size) });

        var pixels = DrawAndRead(commands, drawer, drawer);

        Assert.All(pixels, static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void WhenADefaultDrawerDraws_ThenNothingIsDrawn()
    {
        InitializeOrSkip(default);

        var pixels = DrawAndRead(_commandPool.Begin(), default(WorldFrameDrawer));

        Assert.All(pixels, static pixel => Assert.Equal(Black, pixel));
    }

    [Theory]
    [InlineData(256, Black)]
    [InlineData(512, Black)]
    [InlineData(1024, Red)]
    public void GivenFrameMemoryWithRoomForAPart_WhenASpriteIsDrawn_ThenItShowsOnlyWhenAllOfItFits(int frameMemoryBytes, uint color)
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Create(Vector2.Zero)).Set(sprite);
        _commandPool.Destroy();
        _commandPool = DnaGpu.CreateCommandPool(frameMemoryBytes).Value;

        Assert.All(Draw(), pixel => Assert.Equal(color, pixel));
    }

    [Fact]
    public void GivenFrameMemoryWithoutRoom_WhenSpritesAreDrawn_ThenTheyAreLeftOut()
    {
        InitializeOrSkip(default);
        var image = AddImage(Red);
        for (var i = 0; i < 100; i++)
        {
            _ = _world.CreateEntity().Set(Transform.Create(Vector2.Zero)).Set(Sprite.Create(image));
        }

        _commandPool.Destroy();
        _commandPool = DnaGpu.CreateCommandPool(1024).Value;

        Assert.All(Draw(), pixel => Assert.Equal(Black, pixel));
    }

    [Fact]
    public void GivenMoreSpritesThanARendererWasMadeFor_WhenTheyAreDrawn_ThenTheRestAreLeftOut()
    {
        InitializeOrSkip(new RendererOptions { MaximumSpriteCount = 1 });
        Assert.Equal(1, _renderer.MaximumSpriteCount);
        var half = new Vector2(4, 8);
        var left = Sprite.Create(AddImage(Red)) with { Size = half };
        var right = Sprite.Create(AddImage(Green)) with { Size = half };
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(-2, 0))).Set(left);
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(2, 0))).Set(right);

        AssertHalves(Draw(), Red, Black);
    }

    [Fact]
    public void GivenASpriteWithoutAnImage_WhenItIsDrawn_ThenItIsLeftOut()
    {
        InitializeOrSkip(default);
        var sprite = new Sprite { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(sprite);

        Assert.All(Draw(), static pixel => Assert.Equal(Black, pixel));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(Sprites.MaximumImageCount + 1)]
    public void GivenASpriteWithAnImageThatItsWorldDoesNotHave_WhenItIsDrawn_ThenItIsLeftOut(int image)
    {
        InitializeOrSkip(default);
        var sprite = Sprite.Create(AddImage(Red)) with
        {
            Image = image,
            Size = new Vector2(Size)
        };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(sprite);

        Assert.All(Draw(), static pixel => Assert.Equal(Black, pixel));
    }

    [Fact]
    public void GivenASpriteWithoutAnImage_WhenItIsDrawnWithAnother_ThenItTakesNoRoomInTheRenderer()
    {
        InitializeOrSkip(new RendererOptions { MaximumSpriteCount = 1 });
        var shown = Sprite.Create(AddImage(Red)) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(shown with { Image = 0 });
        _ = _world.CreateEntity().Set(Transform.Identity).Set(shown);

        Assert.All(Draw(), static pixel => Assert.Equal(Red, pixel));
    }

    [Fact]
    public void GivenTwoWorldsWithDifferentTextures_WhenImagesAreAddedInTheSameOrder_ThenTheirNumbersAreTheSame()
    {
        InitializeOrSkip(default);
        var other = World.Create("Other"u8);

        var first = AddImage(Red);
        var second = AddImage(Green);
        var otherFirst = Sprites.AddImage(other, CreateImage(Blue));
        var otherSecond = Sprites.AddImage(other, CreateImage(White));

        Assert.Equal(first.Number, otherFirst.Number);
        Assert.Equal(second.Number, otherSecond.Number);
        Assert.NotEqual(first.Number, second.Number);
        other.Destroy();
    }

    [Fact]
    public void GivenAWorldWithAllTheImagesItCanHave_WhenItsLastOneIsDrawn_ThenItIsShown()
    {
        InitializeOrSkip(default);
        var texture = CreateImage(Red);
        for (var i = 1; i < Sprites.MaximumImageCount; i++)
        {
            _ = Sprites.AddImage(_world, texture);
        }

        var last = AddImage(Green);
        Assert.Equal(Sprites.MaximumImageCount, last.Number);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(Sprite.Create(last) with { Size = new Vector2(Size) });

        Assert.All(Draw(), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenAnImageAddedAfterASave_WhenTheWorldIsRestored_ThenASpriteCanStillShowIt()
    {
        InitializeOrSkip(default);
        _ = AddImage(Red);
        var copy = WorldCopy.Create(Memory.Allocator);
        _world.Save(copy);
        var added = AddImage(Green);

        _world.Restore(copy);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(Sprite.Create(added) with { Size = new Vector2(Size) });
        var pixels = Draw();
        copy.Destroy();

        Assert.All(pixels, static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenALinearFilter_WhenAnImageIsDrawn_ThenItsPixelsBlend()
    {
        InitializeOrSkip(new RendererOptions { Filter = GpuFilter.Linear });
        var blackAndWhite = Sprite.Create(AddImage(2, 1, [Black, White])) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Identity).Set(blackAndWhite);

        var pixels = Draw();

        var nearTheMiddle = pixels[PixelAt(3, 4)] & 0xFF;
        Assert.InRange(nearTheMiddle, 1u, 254u);
    }

    [Fact]
    public void WhenARendererIsMadeForFewerThanOneSprite_ThenItIsAnError()
    {
        InitializeGpuOrSkip();

        var result = Renderer.Create(GpuPixelFormat.Rgba8Unorm, new RendererOptions { MaximumSpriteCount = -1 });

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenARendererIsDestroyedTwice_ThenItIsNotAlive()
    {
        InitializeGpuOrSkip();
        var renderer = Renderer.Create(GpuPixelFormat.Rgba8Unorm).Value;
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
        var initialized = DnaGpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
    }

    private void InitializeOrSkip(RendererOptions options)
    {
        Assert.SkipUnless(DnaGpu.Api != GpuApi.None, "The tests run without a GPU, so nothing is drawn.");
        InitializeGpuOrSkip();
        _pixels = DnaGpu.CreateHeap(HeapSize).Value;
        _completion = DnaGpu.CreateTimeline().Value;
        _commandPool = DnaGpu.CreateCommandPool().Value;
        _target = DnaGpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        _renderer = Renderer.Create(GpuPixelFormat.Rgba8Unorm, options).Value;
    }

    private GpuTexture CreateImage(uint color)
    {
        return CreateImage(1, 1, [color]);
    }

    private SpriteImage AddImage(uint color)
    {
        return AddImage(1, 1, [color]);
    }

    private SpriteImage AddImage(
        int width,
        int height,
        uint[] colors)
    {
        return Sprites.AddImage(_world, CreateImage(width, height, colors));
    }

    private Sprite CreateGlass(uint color)
    {
        var glass = Sprite.Create(AddImage(color));
        glass.Size = new Vector2(Size);
        glass.Blend = GpuBlend.Alpha;
        return glass;
    }

    private GpuTexture CreateImage(
        int width,
        int height,
        uint[] colors)
    {
        colors.AsSpan().CopyTo(_pixels.GetSpan<uint>(_pixelsOffset, colors.Length));
        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = GpuPixelFormat.Rgba8Unorm
        };
        var image = DnaGpu.CreateTexture(textureOptions).Value;
        var commands = _commandPool.Begin();
        commands.CopyToTexture(_pixels, _pixelsOffset, image);
        Submit(commands);
        _pixelsOffset += colors.Length * BytesPerPixel;
        return image;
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
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i * BytesPerPixel));
        }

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
        var drawer = CreateDrawer(commands, ref renderer, camera);
        commands.BeginRenderPass(GetRenderPass(ref renderer, target));
        drawer.Draw(commands);
        commands.EndRenderPass();
    }

    private static GpuRenderPass GetRenderPass(ref Renderer renderer, GpuTexture target)
    {
        return new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = new Color(0, 0, 0),
            DepthTarget = renderer.GetDepthTarget(target)
        };
    }

    private uint[] DrawAndRead(GpuCommands commands, params ReadOnlySpan<WorldFrameDrawer> drawers)
    {
        foreach (ref readonly var drawer in drawers)
        {
            commands.BeginRenderPass(GetRenderPass(ref _renderer, _target));
            drawer.Draw(commands);
            commands.EndRenderPass();
        }

        Submit(commands);
        return ReadPixels(_target);
    }

    private WorldFrameDrawer CreateDrawer(
        GpuCommands commands,
        ref Renderer renderer,
        Camera camera)
    {
        return renderer.CreateFrameDrawer(
            _world,
            camera,
            _stepFraction,
            new MemoryAllocatorLinearCpu(_stack),
            commands.MemoryGpu);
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
