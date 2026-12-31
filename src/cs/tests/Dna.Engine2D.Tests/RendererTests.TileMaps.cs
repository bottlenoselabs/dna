// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

public sealed partial class RendererTests
{
    private static readonly Vector2 BottomLeftOfTheImage = new(-Size / 2, -Size / 2);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    [InlineData(3, 3)]
    public void WhenATileIsDrawn_ThenItIsInItsCellCountedFromTheBottomLeft(int column, int row)
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(4, 4, 2, CreateImage(Red));
        tileMap.SetTile(column, row, 1);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isInCell = x / 2 == column && (Size - 1 - y) / 2 == row;
                Assert.Equal(isInCell ? Red : Black, pixels[PixelAt(x, y)]);
            }
        }
    }

    [Fact]
    public void GivenFrameMemoryWithoutRoom_WhenATileMapIsDrawn_ThenItIsLeftOut()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, Size, CreateImage(Red));
        tileMap.SetTile(0, 0, 1);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);
        Assert.All(Draw(), pixel => Assert.Equal(Red, pixel));
        _commandPool.Destroy();
        _commandPool = GpuDevice.CreateCommandPool(64).Value;

        Assert.All(Draw(), pixel => Assert.Equal(Black, pixel));
    }

    [Theory]
    [InlineData(0, -4)]
    [InlineData(0.5f, -2)]
    [InlineData(1, 0)]
    public void GivenATileMapWithAShareOfTheCamera_WhenTheCameraMoves_ThenItMovesWithItsShare(float cameraShare, int movedPixels)
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(4, 4, 2, CreateImage(Red));
        tileMap.SetTile(2, 2, 1);
        var parallax = new Parallax { CameraShare = cameraShare };
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(parallax).Set(tileMap);
        var camera = new Camera
        {
            Position = new Vector2(4, 0),
            Size = new Vector2(Size)
        };

        AssertSquareAt(4 + movedPixels, Draw(camera));
    }

    [Fact]
    public void GivenATileMapThatMoved_WhenItIsDrawnBetweenSteps_ThenItIsPartOfTheWay()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(4, 4, 2, CreateImage(Red));
        tileMap.SetTile(2, 2, 1);
        var entity = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);
        _world.Progress();
        entity.Get<Transform>().Matrix.Translation += new Vector2(-4, 0);
        _stepFraction = 0.5f;

        var pixels = Draw();

        AssertSquareAt(2, pixels);
    }

    [Fact]
    public void GivenATileMapThatLeftTheImage_WhenItIsDrawnBetweenSteps_ThenItsTilesOnTheWayAreDrawn()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(4, 4, 2, CreateImage(Red));
        tileMap.SetTile(2, 2, 1);
        var entity = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage + new Vector2(Size, 0))).Set(tileMap);
        _world.Progress();
        entity.Get<Transform>().Matrix.Translation = BottomLeftOfTheImage - new Vector2(Size, 0);
        _stepFraction = 0.5f;

        var pixels = Draw();

        AssertSquareAt(4, pixels);
    }

    [Fact]
    public void GivenATileMapWithTheWholeShare_WhenTheCameraIsFarAway_ThenItIsStillDrawnInTheImage()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(4, 4, 2, CreateImage(Red));
        tileMap.SetTile(2, 2, 1);
        var parallax = new Parallax { CameraShare = 1 };
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(parallax).Set(tileMap);
        var camera = new Camera
        {
            Position = new Vector2(1000, 0),
            Size = new Vector2(Size)
        };

        AssertSquareAt(4, Draw(camera));
    }

    [Fact]
    public void GivenATileSetOfManyTiles_WhenATileMapIsDrawn_ThenEachCellShowsTheTileOfItsNumber()
    {
        InitializeOrSkip(default);
        var tileSet = CreateImage(2, 2, [Red, Green, Blue, White]);
        var tileMap = CreateTileMap(
            2,
            2,
            4,
            tileSet,
            2,
            2);
        tileMap.SetTile(0, 0, 1);
        tileMap.SetTile(1, 0, 2);
        tileMap.SetTile(0, 1, 3);
        tileMap.SetTile(1, 1, 4);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isLeft = x < Size / 2;
                var isBottom = y >= Size / 2;
                var expected = isBottom ? (isLeft ? Red : Green) : (isLeft ? Blue : White);
                Assert.Equal(expected, pixels[PixelAt(x, y)]);
            }
        }
    }

    [Fact]
    public void WhenATileIsDrawn_ThenItIsTheRightWayUp()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, Size, CreateImage(2, 2, [Red, Green, Blue, White]));
        tileMap.SetTile(0, 0, 1);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);

        var pixels = Draw();

        Assert.Equal(Red, pixels[PixelAt(1, 1)]);
        Assert.Equal(Green, pixels[PixelAt(6, 1)]);
        Assert.Equal(Blue, pixels[PixelAt(1, 6)]);
        Assert.Equal(White, pixels[PixelAt(6, 6)]);
    }

    [Fact]
    public void GivenASpriteBehindATileMap_WhenTheyAreDrawn_ThenItShowsThroughEmptyCellsAndClearPixels()
    {
        InitializeOrSkip(default);
        var behind = Sprite.Create(AddImage(Blue)) with { Size = new Vector2(Size) };
        var tileMap = CreateTileMap(1, 2, 4, CreateImage(2, 1, [Red, Nothing]));
        tileMap.SetTile(0, 0, 1);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage) with { Depth = 1 }).Set(tileMap);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(behind);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isOpaqueHalfOfTheTile = x < 2 && y >= Size / 2;
                Assert.Equal(isOpaqueHalfOfTheTile ? Red : Blue, pixels[PixelAt(x, y)]);
            }
        }
    }

    [Theory]
    [InlineData(1, 0, Red)]
    [InlineData(0, 1, Green)]
    [InlineData(0, 0, Green)]
    public void WhenATileMapAndASpriteAreDrawn_ThenTheHigherDepthOrElseTheSpriteIsOnTop(
        int tileMapDepth,
        int spriteDepth,
        uint expected)
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, Size, CreateImage(Red));
        tileMap.SetTile(0, 0, 1);
        var sprite = Sprite.Create(AddImage(Green)) with { Size = new Vector2(Size) };
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage) with { Depth = tileMapDepth }).Set(tileMap);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = spriteDepth }).Set(sprite);

        Assert.All(Draw(), pixel => Assert.Equal(expected, pixel));
    }

    [Fact]
    public void GivenATileMapBehindABlendedSprite_WhenTheyAreDrawn_ThenTheyMix()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, Size, CreateImage(Red));
        tileMap.SetTile(0, 0, 1);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);
        _ = _world.CreateEntity().Set(Transform.Identity with { Depth = 1 }).Set(CreateGlass(HalfBlue));

        Assert.All(Draw(), static pixel => AssertNear(0xFF800080, pixel));
    }

    [Fact]
    public void GivenATileMapInFrontOfABlendedSprite_WhenTheyAreDrawn_ThenTheTileMapCoversIt()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, Size, CreateImage(Red));
        tileMap.SetTile(0, 0, 1);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage) with { Depth = 1 }).Set(tileMap);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(CreateGlass(HalfBlue));

        Assert.All(Draw(), static pixel => Assert.Equal(Red, pixel));
    }

    [Fact]
    public void GivenALinearFilter_WhenATileIsDrawn_ThenItsNeighborsInTheTileSetDoNotShowAtItsEdges()
    {
        InitializeOrSkip(new RendererOptions { Filter = GpuFilter.Linear });
        var tileSet = CreateImage(3, 1, [Green, Red, Green]);
        var tileMap = CreateTileMap(
            1,
            1,
            Size,
            tileSet,
            3,
            1);
        tileMap.SetTile(0, 0, 2);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);

        Assert.All(Draw(), static pixel => Assert.Equal(Red, pixel));
    }

    [Fact]
    public void GivenALargeTileMap_WhenItIsDrawn_ThenTheCameraShowsThePartAroundIt()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1000, 1000, 1, CreateImage(Red));
        tileMap.SetTile(700, 300, 1);
        tileMap.SetTile(0, 0, 1);
        tileMap.SetTile(999, 999, 1);
        _ = _world.CreateEntity().Set(Transform.Identity).Set(tileMap);
        var camera = new Camera
        {
            Position = new Vector2(702, 302),
            Size = new Vector2(Size)
        };

        var pixels = Draw(camera);

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(x == 2 && y == 5 ? Red : Black, pixels[PixelAt(x, y)]);
            }
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-8, 0)]
    [InlineData(0, -8)]
    [InlineData(-8, -8)]
    [InlineData(-3, -5)]
    [InlineData(-10, 2)]
    [InlineData(50, 50)]
    public void GivenATileMapAnywhereAroundTheImage_WhenItIsDrawn_ThenItIsWhereItsTransformPutsIt(int left, int bottom)
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(4, 4, 2, CreateImage(Red));
        for (var row = 0; row < tileMap.RowCount; row++)
        {
            for (var column = 0; column < tileMap.ColumnCount; column++)
            {
                tileMap.SetTile(column, row, 1);
            }
        }

        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(left, bottom))).Set(tileMap);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var worldX = x - (Size / 2);
                var worldY = (Size / 2) - 1 - y;
                var isInTheMap = worldX >= left && worldX < left + 8 && worldY >= bottom && worldY < bottom + 8;
                Assert.Equal(isInTheMap ? Red : Black, pixels[PixelAt(x, y)]);
            }
        }
    }

    [Fact]
    public void GivenATurnedAndScaledTileMap_WhenItIsDrawn_ThenItIsTurnedCounterclockwiseAndGrown()
    {
        InitializeOrSkip(default);
        var tileSet = CreateImage(2, 1, [Red, Green]);
        var tileMap = CreateTileMap(
            2,
            1,
            2,
            tileSet,
            2,
            1);
        tileMap.SetTile(0, 0, 1);
        tileMap.SetTile(1, 0, 2);
        _ = _world.CreateEntity().Set(Transform.Create(new Vector2(0, -4), QuarterTurn, 2)).Set(tileMap);

        var pixels = Draw();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var onTheLeft = y < Size / 2 ? Green : Red;
                Assert.Equal(x < Size / 2 ? onTheLeft : Black, pixels[PixelAt(x, y)]);
            }
        }
    }

    [Fact]
    public void GivenAMirroredTileMap_WhenItIsDrawn_ThenItShowsMirrored()
    {
        InitializeOrSkip(default);
        var tileSet = CreateImage(2, 1, [Red, Green]);
        var tileMap = CreateTileMap(
            2,
            1,
            4,
            tileSet,
            2,
            1);
        tileMap.SetTile(0, 0, 1);
        tileMap.SetTile(1, 0, 2);
        var mirrored = Transform.Create(new Vector2(4, -4));
        mirrored.Matrix.M11 = -1;
        mirrored.Matrix.M22 = 2;
        _ = _world.CreateEntity().Set(mirrored).Set(tileMap);

        AssertHalves(Draw(), Green, Red);
    }

    [Fact]
    public void GivenATileMapOnALayer_WhenTheLayerMovesAndHides_ThenTheTileMapDoesToo()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, 4, CreateImage(Red));
        tileMap.SetTile(0, 0, 1);
        var layer = _world.CreateEntity().Set(Transform.Create(new Vector2(-4, 0)));
        _ = _world.CreateEntity().Set(CreateTwiceAsHigh(new Vector2(0, -4))).Set(tileMap).Add<ChildOf>(layer);

        AssertHalves(Draw(), Red, Black);

        layer.Get<Transform>().Matrix.Translation = Vector2.Zero;

        AssertHalves(Draw(), Black, Red);

        _ = layer.Add<Hidden>();

        AssertHalves(Draw(), Black, Black);
    }

    [Fact]
    public void WhenATileChanges_ThenItIsDrawnInTheNextFrame()
    {
        InitializeOrSkip(default);
        var tileSet = CreateImage(2, 1, [Red, Green]);
        var tileMap = CreateTileMap(
            2,
            1,
            4,
            tileSet,
            2,
            1);
        _ = _world.CreateEntity().Set(CreateTwiceAsHigh(BottomLeftOfTheImage)).Set(tileMap);

        AssertHalves(Draw(), Black, Black);

        tileMap.SetTile(0, 0, 1);

        AssertHalves(Draw(), Red, Black);
        AssertHalves(Draw(), Red, Black);

        tileMap.SetTile(0, 0, 2);
        tileMap.SetTile(1, 0, 1);

        AssertHalves(Draw(), Green, Red);

        tileMap.SetTile(0, 0, 0);

        AssertHalves(Draw(), Black, Red);
    }

    [Fact]
    public void GivenADrawer_WhenTheNextFramesIsCreatedWithTheTileMapHiddenBeforeItDraws_ThenItDrawsTheTileMap()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, Size, CreateImage(Red));
        tileMap.SetTile(0, 0, 1);
        var ground = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);
        var camera = new Camera { Size = new Vector2(Size) };
        _world.Progress();
        var commands = _commandPool.Begin();
        var drawer = CreateDrawer(commands, ref _renderer, camera);
        _ = ground.Add<Hidden>();
        _world.Progress();
        _ = CreateDrawer(commands, ref _renderer, camera);

        Assert.All(DrawAndRead(commands, drawer), static pixel => Assert.Equal(Red, pixel));
    }

    [Fact]
    public void WhenATileMapIsDestroyed_ThenItIsNoLongerDrawn()
    {
        InitializeOrSkip(default);
        var tileMap = CreateTileMap(1, 1, Size, CreateImage(Red));
        tileMap.SetTile(0, 0, 1);
        _ = _world.CreateEntity().Set(Transform.Create(BottomLeftOfTheImage)).Set(tileMap);

        Assert.All(Draw(), static pixel => Assert.Equal(Red, pixel));

        tileMap.Destroy();

        Assert.All(Draw(), static pixel => Assert.Equal(Black, pixel));
    }

    [Fact]
    public void GivenMoreTileMapsThanAFrameHolds_WhenTheyAreDrawn_ThenThosePastTheMostAreLeftOut()
    {
        InitializeOrSkip(default);
        var red = CreateImage(Red);
        var green = CreateImage(Green);
        for (var i = 0; i < Renderer.MaximumTileMapCount; i++)
        {
            var tileMap = CreateTileMap(1, 1, 4, red);
            tileMap.SetTile(0, 0, 1);
            _ = _world.CreateEntity().Set(CreateTwiceAsHigh(BottomLeftOfTheImage)).Set(tileMap);
        }

        var oneTooMany = CreateTileMap(1, 1, 4, green);
        oneTooMany.SetTile(0, 0, 1);
        _ = _world.CreateEntity().Set(CreateTwiceAsHigh(new Vector2(0, -4))).Set(oneTooMany);

        AssertHalves(Draw(), Red, Black);
    }

    private static Transform CreateTwiceAsHigh(Vector2 position)
    {
        var transform = Transform.Create(position);
        transform.Matrix.M22 = 2;
        return transform;
    }

    private static TileMap CreateTileMap(
        int columnCount,
        int rowCount,
        float tileSize,
        GpuTexture tileSet)
    {
        return CreateTileMap(
            columnCount,
            rowCount,
            tileSize,
            tileSet,
            1,
            1);
    }

    private static TileMap CreateTileMap(
        int columnCount,
        int rowCount,
        float tileSize,
        GpuTexture tileSet,
        int tileSetColumnCount,
        int tileSetRowCount)
    {
        var options = new TileMapOptions
        {
            ColumnCount = columnCount,
            RowCount = rowCount,
            TileSize = new Vector2(tileSize),
            TileSet = tileSet,
            TileSetColumnCount = tileSetColumnCount,
            TileSetRowCount = tileSetRowCount
        };
        return TileMap.Create(options).Value;
    }
}
