// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class MapTests : IDisposable
{
    private const float TileSize = 10;
    private const int HeaderBytes = 32;
    private const int TileCount = 8;
    private const int CellCount = 14 * 5;

    private static readonly Vector2 BottomLeft = new(-70, -25);

    private readonly string _name = $"damaged-{Guid.NewGuid():N}.map2d";
    private readonly string _damagedPath;
    private readonly byte[] _hills;

    public MapTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var cookedFolder = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        _damagedPath = Path.Combine(cookedFolder, "maps", _name);
        _hills = File.ReadAllBytes(Path.Combine(cookedFolder, "maps", "hills.map2d"));
    }

    public void Dispose()
    {
        Memory.Shutdown();
        File.Delete(_damagedPath);
    }

    [Fact]
    public void WhenACookedMapIsRead_ThenItHasItsTilesWithRowZeroAtTheBottom()
    {
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;

        Assert.Equal(14, map.ColumnCount);
        Assert.Equal(5, map.RowCount);
        Assert.Equal(TileCount, map.TileCount);
        Assert.Equal(1, map.GetTile(0, 0));
        Assert.Equal(5, map.GetTile(0, 1));
        Assert.Equal(TileShape.GentleRisingRightLow, map.GetShape(0, 1));
        Assert.Equal(TileShape.Solid, map.GetShape(2, 4));
        Assert.Equal(0, map.GetTile(0, 4));
        Assert.Equal(TileShape.None, map.GetShape(0, 4));
        map.Destroy();
        Assert.False(map.IsAlive);
    }

    [Fact]
    public void GivenACopyOfAMap_WhenTheMapIsDestroyed_ThenTheCopyIsNotAliveAndAllItsMemoryIsFreed()
    {
        var first = Map.ReadFromFile("maps/hills.map2d"u8).Value;
        first.Destroy();
        var liveCount = Memory.Allocator.LiveCount;
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;
        var copy = map;

        map.Destroy();

        Assert.False(copy.IsAlive);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void WhenACookedMapWithoutTilesOrEntitiesIsRead_ThenItIsEmpty()
    {
        File.WriteAllBytes(_damagedPath, CreateCooked(1, [], [0, 0]));

        var map = Map.ReadFromFile(System.Text.Encoding.UTF8.GetBytes($"maps/{_name}")).Value;

        Assert.True(map.IsAlive);
        Assert.Equal(0, map.TileCount);
        Assert.Equal(TileShape.None, map.GetShape(1, 0));
        Assert.True(map.Entities.IsEmpty);
        var shapes = MapShapes.Create(map, BottomLeft, TileSize);
        Assert.True(shapes.Boxes.IsEmpty);
        shapes.Destroy();
        map.Destroy();
    }

    [Fact]
    public void WhenATileOutsideTheMapIsAskedFor_ThenThereIsNone()
    {
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;

        Assert.Equal(0, map.GetTile(-1, 0));
        Assert.Equal(0, map.GetTile(14, 0));
        Assert.Equal(0, map.GetTile(0, -1));
        Assert.Equal(0, map.GetTile(0, 5));
        map.Destroy();
    }

    [Fact]
    public void WhenACookedMapIsRead_ThenItsEntitiesHaveAKindAndAPlace()
    {
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;

        Assert.Equal(3, map.Entities.Length);
        Assert.Equal(new Vector2(1.5f, 2), map.Entities[0].Position);
        Assert.True(map.GetKindName(map.Entities[0].Kind) == "Player"u8);
        Assert.True(map.GetKindName(map.Entities[1].Kind) == "Enemy"u8);
        Assert.Equal(map.Entities[0].Kind, map.Entities[2].Kind);
        map.Destroy();
    }

    [Fact]
    public void WhenAMapIsEditedAndTheEditIsUndone_ThenItsHashIsDifferentAndThenTheSame()
    {
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;
        var hash = map.GetHash();
        var entity = map.Entities[0];
        MapEntity[] changedEntities =
        [
            entity with { Kind = 1 - entity.Kind },
            entity with { Position = entity.Position + Vector2.UnitX },
            entity with { Position = entity.Position + Vector2.UnitY }
        ];

        map.SetTile(0, 4, 1);
        Assert.NotEqual(hash, map.GetHash());
        map.SetTile(0, 4, 0);
        foreach (var changed in changedEntities)
        {
            map.SetEntity(0, changed);
            Assert.NotEqual(hash, map.GetHash());
        }

        map.SetEntity(0, entity);

        Assert.Equal(hash, map.GetHash());
        map.Destroy();
    }

    [Fact]
    public void WhenAMapHasAnotherShapeOrSize_ThenItsHashIsDifferent()
    {
        var hash = GetHash(_hills);
        var withAnotherShape = _hills.ToArray();
        withAnotherShape[HeaderBytes] = (byte)TileShape.GentleRisingRightLow;
        var withAnotherSize = _hills.ToArray();
        _hills.AsSpan(4, sizeof(int)).CopyTo(withAnotherSize.AsSpan(8));
        _hills.AsSpan(8, sizeof(int)).CopyTo(withAnotherSize.AsSpan(4));

        Assert.Equal(hash, GetHash(_hills));
        Assert.NotEqual(hash, GetHash(withAnotherShape));
        Assert.NotEqual(hash, GetHash(withAnotherSize));
    }

    [Fact]
    public void WhenAMapsTilesLookLikeAnotherMapsShapes_ThenTheirHashesAreDifferent()
    {
        var oneRow = CreateCooked(1, [1, 1, 0, 0], [1, 1]);
        var twoRows = CreateCooked(2, [0, 0], [1, 1, 1, 1]);
        var twoColumns = CreateCooked(1, [0], [0, 0]);
        var threeColumns = CreateCooked(1, [], [0, 0, 0]);

        Assert.NotEqual(GetHash(oneRow), GetHash(twoRows));
        Assert.NotEqual(GetHash(twoColumns), GetHash(threeColumns));
    }

    [Fact]
    public void GivenAMapWhoseLastTileHasASymbol_WhenItIsLookedForByItsShape_ThenItIsFound()
    {
        var cooked = CreateCooked(1, [(byte)TileShape.Solid, (byte)TileShape.SteepRisingRight], [0]);
        cooked[HeaderBytes + 2 + (2 * sizeof(ushort))] = (byte)'/';
        File.WriteAllBytes(_damagedPath, cooked);
        var map = Map.ReadFromFile(System.Text.Encoding.UTF8.GetBytes($"maps/{_name}")).Value;

        var steep = map.FindTile(TileShape.SteepRisingRight);
        var solid = map.FindTile(TileShape.Solid);

        map.Destroy();
        Assert.Equal(2, steep);
        Assert.Equal(0, solid);
    }

    [Fact]
    public void GivenTilesSideBySide_WhenAMapsShapesAreMade_ThenTheyAreOneBox()
    {
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;
        var shapes = MapShapes.Create(map, BottomLeft, TileSize);

        Assert.Equal(
            [
                CreateBox(0, 0, 14, 1),
                CreateBox(4, 1, 4, 1),
                CreateBox(12, 1, 2, 4),
                CreateBox(4, 2, 1, 1),
                CreateBox(2, 4, 2, 1)
            ],
            shapes.Boxes.ToArray());
        shapes.Destroy();
        map.Destroy();
    }

    [Fact]
    public void GivenTilesOfASlope_WhenAMapsShapesAreMade_ThenTheyAreOneSlopeWithTheGroundUnderIt()
    {
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;
        var shapes = MapShapes.Create(map, BottomLeft, TileSize);

        Assert.Contains(CreateSlope(CreateBox(0, 1, 4, 2), isRisingRight: true), shapes.Slopes.ToArray());
        Assert.Contains(CreateSlope(CreateBox(5, 2, 1, 1), isRisingRight: false), shapes.Slopes.ToArray());
        shapes.Destroy();
        map.Destroy();
    }

    [Fact]
    public void GivenASlopeWithNothingUnderAPart_WhenAMapsShapesAreMade_ThenTheSlopeEndsThere()
    {
        var map = Map.ReadFromFile("maps/hills.map2d"u8).Value;
        var shapes = MapShapes.Create(map, BottomLeft, TileSize);

        Assert.Contains(CreateSlope(CreateBox(9, 1, 1, 1), isRisingRight: true), shapes.Slopes.ToArray());
        Assert.Contains(CreateSlope(CreateBox(10, 2, 1, 1), isRisingRight: true), shapes.Slopes.ToArray());
        Assert.Equal(4, shapes.Slopes.Length);
        shapes.Destroy();
        map.Destroy();
    }

    [Fact]
    public void WhenAMapThatIsNotCookedIsRead_ThenItIsAnError()
    {
        Assert.Equal(ErrorCode.FileMissing, Map.ReadFromFile("maps/missing.map2d"u8).Error.Code);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(4, 0)]
    [InlineData(4, Map.LargestColumnOrRowCount)]
    [InlineData(8, 6)]
    [InlineData(12, -1)]
    [InlineData(16, 3)]
    [InlineData(20, 1_000_000)]
    public void WhenACookedMapWithAWrongCountIsRead_ThenItIsAnError(int offset, int count)
    {
        BinaryPrimitives.WriteInt32LittleEndian(_hills.AsSpan(offset), count);

        AssertDamaged(_hills);
    }

    [Theory]
    [InlineData(HeaderBytes)]
    [InlineData(HeaderBytes + TileCount)]
    [InlineData(HeaderBytes + TileCount + ((CellCount + TileCount) * sizeof(ushort)))]
    public void WhenACookedMapWithAShapeATileOrAKindThatIsNotThereIsRead_ThenItIsAnError(int offset)
    {
        _hills[offset] = 200;

        AssertDamaged(_hills);
    }

    [Fact]
    public void WhenACookedMapThatIsCutShortIsRead_ThenItIsAnError()
    {
        AssertDamaged(_hills[..^1]);
        AssertDamaged(_hills[..(HeaderBytes - 1)]);
    }

    private static Aabb CreateBox(
        int column,
        int row,
        int columnCount,
        int rowCount)
    {
        var minimum = BottomLeft + (new Vector2(column, row) * TileSize);
        return new Aabb
        {
            Minimum = minimum,
            Maximum = minimum + (new Vector2(columnCount, rowCount) * TileSize)
        };
    }

    private static Slope CreateSlope(in Aabb box, bool isRisingRight)
    {
        return new Slope
        {
            Box = box,
            IsRisingRight = isRisingRight
        };
    }

    private byte[] CreateCooked(
        int rowCount,
        byte[] shapes,
        ushort[] tiles)
    {
        var symbolsAndNames = new byte[shapes.Length * (sizeof(ushort) + sizeof(int))];
        var header = _hills[..HeaderBytes];
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4), tiles.Length / rowCount);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(8), rowCount);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(12), shapes.Length);
        header.AsSpan(16).Clear();
        return [.. header, .. shapes, .. tiles.SelectMany(BitConverter.GetBytes), .. symbolsAndNames];
    }

    private ulong GetHash(byte[] bytes)
    {
        File.WriteAllBytes(_damagedPath, bytes);
        var map = Map.ReadFromFile(System.Text.Encoding.UTF8.GetBytes($"maps/{_name}")).Value;
        var hash = map.GetHash();
        map.Destroy();
        return hash;
    }

    private void AssertDamaged(byte[] bytes)
    {
        File.WriteAllBytes(_damagedPath, bytes);

        var result = Map.ReadFromFile(System.Text.Encoding.UTF8.GetBytes($"maps/{_name}"));

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.FileDamaged, result.Error.Code);
    }
}
