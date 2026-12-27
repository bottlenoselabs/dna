// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class TileMapTests : IDisposable
{
    private GpuTexture _tileSet;

    public TileMapTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void WhenATileMapIsMade_ThenItHasItsColumnsRowsAndTiles()
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = 40,
            RowCount = 23,
            TileSize = new Vector2(16, 8),
            TileSet = _tileSet,
            TileSetColumnCount = 4,
            TileSetRowCount = 2
        };

        var tileMap = TileMap.Create(options).Value;

        Assert.Equal(40, tileMap.ColumnCount);
        Assert.Equal(23, tileMap.RowCount);
        Assert.Equal(8, tileMap.TileCount);
        Assert.Equal(new Vector2(16, 8), tileMap.TileSize);
    }

    [Fact]
    public void GivenNoTileSize_WhenATileMapIsMade_ThenItsTilesAreAsLargeAsTheirPixels()
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = 1,
            RowCount = 1,
            TileSet = _tileSet,
            TileSetColumnCount = 4,
            TileSetRowCount = 2
        };

        var tileMap = TileMap.Create(options).Value;

        Assert.Equal(new Vector2(16, 24), tileMap.TileSize);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 5)]
    [InlineData(TileMap.LargestColumnOrRowCount + 1, 1)]
    [InlineData(1, TileMap.LargestColumnOrRowCount + 1)]
    public void WhenATileMapIsMadeWithoutColumnsOrRowsOrWithTooMany_ThenItIsAnError(int columnCount, int rowCount)
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = columnCount,
            RowCount = rowCount,
            TileSet = _tileSet,
            TileSetColumnCount = 1,
            TileSetRowCount = 1
        };

        var result = TileMap.Create(options);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-2, -2)]
    [InlineData(256, 256)]
    public void WhenATileMapIsMadeWithoutTilesOrWithMoreThanACellCanHold_ThenItIsAnError(int tileSetColumnCount, int tileSetRowCount)
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = 1,
            RowCount = 1,
            TileSet = _tileSet,
            TileSetColumnCount = tileSetColumnCount,
            TileSetRowCount = tileSetRowCount
        };

        var result = TileMap.Create(options);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenATileMapIsMadeWithAsManyTilesAsACellCanHold_ThenItHasThemAll()
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = 1,
            RowCount = 1,
            TileSet = _tileSet,
            TileSetColumnCount = 255,
            TileSetRowCount = 257
        };

        var tileMap = TileMap.Create(options).Value;

        Assert.Equal(TileMap.LargestTileCount, tileMap.TileCount);
    }

    [Theory]
    [InlineData(-1, -1)]
    [InlineData(16, 0)]
    [InlineData(0, 16)]
    [InlineData(16, -16)]
    public void WhenATileMapIsMadeWithATileSizeThatIsNotAboveZero_ThenItIsAnError(float width, float height)
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = 1,
            RowCount = 1,
            TileSize = new Vector2(width, height),
            TileSet = _tileSet,
            TileSetColumnCount = 1,
            TileSetRowCount = 1
        };

        var result = TileMap.Create(options);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenATileMapIsMadeWithoutATileSet_ThenItIsAnError()
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = 1,
            RowCount = 1,
            TileSetColumnCount = 1,
            TileSetRowCount = 1
        };

        var result = TileMap.Create(options);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.Destroyed, result.Error.Code);
    }

    [Fact]
    public void WhenATileMapIsDestroyedTwice_ThenItAndItsCopyAreNotAlive()
    {
        InitializeOrSkip();
        var options = new TileMapOptions
        {
            ColumnCount = 3,
            RowCount = 3,
            TileSet = _tileSet,
            TileSetColumnCount = 1,
            TileSetRowCount = 1
        };
        var tileMap = TileMap.Create(options).Value;
        var copy = tileMap;
        Assert.True(tileMap.IsAlive);
        tileMap.SetTile(2, 2, 1);

        tileMap.Destroy();
        tileMap.Destroy();

        Assert.False(tileMap.IsAlive);
        Assert.False(copy.IsAlive);
        Assert.False(default(TileMap).IsAlive);
        default(TileMap).Destroy();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        var textureOptions = new GpuTextureOptions
        {
            Width = 64,
            Height = 48,
            Format = GpuFormat.Rgba8Unorm
        };
        _tileSet = GpuDevice.CreateTexture(textureOptions).Value;
    }
}
