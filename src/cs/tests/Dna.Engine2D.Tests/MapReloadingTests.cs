// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class MapReloadingTests : IDisposable
{
    private const int ColumnCountOffset = 4;
    private const int RowCountOffset = 8;
    private const int TileCountOffset = 12;
    private const int HeaderBytes = 24;
    private const int TileCount = 8;
    private const int CellsOffset = HeaderBytes + TileCount;
    private const int EntitiesOffset = CellsOffset + (14 * 5 * sizeof(ushort));

    private readonly string _name = $"reloaded-{Guid.NewGuid():N}.map2d";
    private readonly string _cookedPath;
    private readonly byte[] _hills;
    private readonly World _world;

    public MapReloadingTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var cookedFolder = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        _cookedPath = Path.Combine(cookedFolder, "maps", _name);
        _hills = System.IO.File.ReadAllBytes(Path.Combine(cookedFolder, "maps", "hills.map2d"));
        System.IO.File.WriteAllBytes(_cookedPath, _hills);
        _world = World.Create("Maps"u8);
        Maps.Add(_world, Map.ReadFromFile(Encoding.UTF8.GetBytes($"maps/{_name}")).Value);
    }

    public void Dispose()
    {
        Maps.Destroy(_world);
        _world.Destroy();
        Memory.Shutdown();
        System.IO.File.Delete(_cookedPath);
    }

    [Theory]
    [InlineData(HeaderBytes)]
    [InlineData(CellsOffset)]
    [InlineData(EntitiesOffset)]
    public void GivenAMapWithAnotherShapeTileOrEntity_WhenItIsReloaded_ThenItIsReadAgain(int offset)
    {
        var hash = GetHash();
        CookWithChange(offset);

        var isReloaded = Maps.Reload(_world);

        Assert.True(isReloaded);
        Assert.NotEqual(hash, GetHash());
    }

    [Fact]
    public void GivenAMapThatDidNotChange_WhenItIsReloaded_ThenItStaysAsItWas()
    {
        Cook(_hills);

        Assert.False(Maps.Reload(_world));
    }

    [Fact]
    public void GivenAReloadedMap_WhenItIsReloadedAgain_ThenItsFileIsNotRead()
    {
        CookWithChange(CellsOffset);
        Assert.True(Maps.Reload(_world));
        System.IO.File.WriteAllBytes(_cookedPath, _hills);

        Assert.False(Maps.Reload(_world));
    }

    [Theory]
    [InlineData(5, 14, 0)]
    [InlineData(14, 5, 1)]
    public void GivenAMapWithAnotherSizeOrTileCount_WhenItIsReloaded_ThenItStaysAsItWas(
        int columnCount,
        int rowCount,
        int addedTileCount)
    {
        var hash = GetHash();
        CookWithSize(columnCount, rowCount, addedTileCount);

        var isReloaded = Maps.Reload(_world);

        Assert.False(isReloaded);
        Assert.Equal(hash, GetHash());
    }

    [Fact]
    public void GivenAnotherSizeThatWasUndone_WhenAMapIsReloaded_ThenItStaysAsItWas()
    {
        CookWithSize(5, 14, 0);
        Assert.False(Maps.Reload(_world));
        Cook(_hills);

        Assert.False(Maps.Reload(_world));
    }

    private ulong GetHash()
    {
        return _world.Get<Map>().GetHash();
    }

    private void CookWithChange(int offset)
    {
        var changed = _hills.ToArray();
        changed[offset] ^= 1;
        Cook(changed);
    }

    private void CookWithSize(
        int columnCount,
        int rowCount,
        int addedTileCount)
    {
        byte[] changed = [.. _hills[..HeaderBytes], .. new byte[addedTileCount], .. _hills[HeaderBytes..]];
        BinaryPrimitives.WriteInt32LittleEndian(changed.AsSpan(ColumnCountOffset), columnCount);
        BinaryPrimitives.WriteInt32LittleEndian(changed.AsSpan(RowCountOffset), rowCount);
        BinaryPrimitives.WriteInt32LittleEndian(changed.AsSpan(TileCountOffset), TileCount + addedTileCount);
        Cook(changed);
    }

    private void Cook(byte[] map)
    {
        System.IO.File.WriteAllBytes(_cookedPath, map);
        _world.Get<MapWatch>().AssetChangeCount = HotReload.AssetChangeCount - 1;
    }
}
