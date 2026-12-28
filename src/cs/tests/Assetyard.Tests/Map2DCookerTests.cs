// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;
using bottlenoselabs.Dna.Engine2D;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class Map2DCookerTests : IDisposable
{
    private const string Tiles = """
        {
          "tiles": [
            {"name": "Wall", "shape": "Solid"},
            {"name": "Grass"},
            {"name": "Low", "shape": "GentleRisingRightLow"},
            {"name": "High", "shape": "GentleRisingRightHigh"}
          ]
        }
        """;

    private const string Map = """{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["# ", "##"]}""";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");
    private readonly string _rawFolder;
    private readonly string _cookedFolder;
    private readonly string _cookedPath;

    public Map2DCookerTests()
    {
        _rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "maps")).FullName;
        _cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "maps");
        _cookedPath = Path.Combine(_cookedFolder, "cave.map2d");
        File.WriteAllText(Path.Combine(_rawFolder, "cave.tiles.json"), Tiles);
    }

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAMapIsCooked_ThenItsRowsAreFromTheBottomUp()
    {
        WriteMap("""
            {
              "tileSet": "cave.tiles.json",
              "tiles": {"#": "Wall", ",": "Grass"},
              "rows": [
                ",  ",
                "###"
              ],
              "entities": [
                {"kind": "Player", "x": 1.5, "y": 1},
                {"kind": "Enemy", "x": 2, "y": 1},
                {"kind": "Player", "x": 3, "y": 2}
              ]
            }
            """);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        var bytes = File.ReadAllBytes(_cookedPath);
        Assert.Equal([Map2DCooker.CookedVersion, 3, 2, 4, 2, 3], Enumerable.Range(0, 6).Select(index => ReadInteger(bytes, index * sizeof(int))));
        Assert.Equal([1, 0, 4, 5], bytes.AsSpan(Map2DCooker.HeaderSize, 4).ToArray());
        var cellsOffset = Map2DCooker.HeaderSize + 4;
        Assert.Equal([1, 1, 1, 2, 0, 0], Enumerable.Range(0, 6).Select(index => (int)BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(cellsOffset + (index * sizeof(ushort))))));
        var symbolsOffset = cellsOffset + (6 * sizeof(ushort));
        Assert.Equal(['#', ',', '\0', '\0'], Enumerable.Range(0, 4).Select(index => (char)BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(symbolsOffset + (index * sizeof(ushort))))));
        var entitiesOffset = symbolsOffset + (4 * sizeof(ushort));
        Assert.Equal([0, 1, 0], Enumerable.Range(0, 3).Select(index => ReadInteger(bytes, entitiesOffset + (index * Map2DCooker.EntitySize))));
        Assert.Equal(1.5f, BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(entitiesOffset + 4)));
        Assert.Equal(1, BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(entitiesOffset + 8)));
        var namesOffset = entitiesOffset + (3 * Map2DCooker.EntitySize);
        Assert.Equal(6, ReadInteger(bytes, namesOffset));
        Assert.Equal("Player", Encoding.UTF8.GetString(bytes, namesOffset + 4, 6));
        Assert.Equal("Enemy", Encoding.UTF8.GetString(bytes, namesOffset + 14, 5));
        Assert.Equal("Wall", Encoding.UTF8.GetString(bytes, namesOffset + 23, 4));
        Assert.Equal(namesOffset + 19 + (4 * sizeof(int)) + "WallGrassLowHigh".Length, bytes.Length);
    }

    [Fact]
    public void GivenAMapWithATileSetFile_WhenItIsCooked_ThenTheTileSetFileIsNotCookedOnItsOwn()
    {
        WriteMap(Map);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["cave.map2d"], Directory.EnumerateFiles(_cookedFolder).Select(Path.GetFileName));
    }

    [Fact]
    public void GivenACookedMap_WhenItIsCookedWithoutAChange_ThenItIsNotCookedAgain()
    {
        WriteMap(Map);
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(_cookedPath, later);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(later, File.GetLastWriteTimeUtc(_cookedPath));
    }

    [Fact]
    public void GivenACookedMap_WhenItsTileSetChanges_ThenItIsCookedAgain()
    {
        WriteMap(Map);
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(_cookedPath, later);
        File.AppendAllText(Path.Combine(_rawFolder, "cave.tiles.json"), "\n");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.NotEqual(later, File.GetLastWriteTimeUtc(_cookedPath));
    }

    [Fact]
    public void GivenAMapThatAnOlderAssetyardCooked_WhenItIsCooked_ThenItIsCookedAgain()
    {
        WriteMap(Map);
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var cooked = File.ReadAllBytes(_cookedPath);
        File.WriteAllBytes(_cookedPath, cooked[sizeof(int)..]);
        File.SetLastWriteTimeUtc(_cookedPath, DateTime.UtcNow.AddMinutes(1));

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(cooked, File.ReadAllBytes(_cookedPath));
    }

    [Fact]
    public void WhenAMapIsCooked_ThenItHasTheHashOfItsRawFile()
    {
        WriteMap(Map);
        var raw = File.ReadAllBytes(Path.Combine(_rawFolder, "cave.map2d.json"));

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(FileHash.Create(raw), BinaryPrimitives.ReadUInt64LittleEndian(File.ReadAllBytes(_cookedPath).AsSpan(24)));
    }

    [Theory]
    [InlineData("Not JSON.")]
    [InlineData("""[]""")]
    [InlineData("""{"tiles": {"#": "Wall"}, "rows": ["#"]}""")]
    [InlineData("""{"tileSet": "other.tiles.json", "tiles": {"#": "Wall"}, "rows": ["#"]}""")]
    [InlineData("""{"tileSet": "Cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["#"]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": []}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["##", "#"]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["#?"]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": [1]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Water"}, "rows": ["# ", "##"]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"##": "Wall"}, "rows": ["# ", "##"]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {" ": "Wall"}, "rows": ["# ", "##"]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"u": "Low", "U": "High"}, "rows": ["u "]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"u": "Low", "U": "High"}, "rows": ["Uu"]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["# ", "##"], "size": 2}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["# ", "##"], "entities": {}}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["# ", "##"], "entities": [{"kind": "Player", "x": 1}]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["# ", "##"], "entities": [{"kind": "Player", "x": 3, "y": 0}]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["# ", "##"], "entities": [{"kind": "", "x": 1, "y": 0}]}""")]
    [InlineData("""{"tileSet": "cave.tiles.json", "tiles": {"#": "Wall"}, "rows": ["# ", "##"], "entities": [{"kind": "Player", "x": 1, "y": 0, "health": 5}]}""")]
    public void GivenAMapThatCannotBeCooked_WhenItIsCooked_ThenTheCookFails(string map)
    {
        WriteMap(map);

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(_cookedPath));
    }

    [Theory]
    [InlineData("""{"tiles": []}""")]
    [InlineData("""{"names": []}""")]
    [InlineData("""{"tiles": [{"shape": "Solid"}]}""")]
    [InlineData("""{"tiles": [{"name": "Wall"}, {"name": "Wall"}]}""")]
    [InlineData("""{"tiles": [{"name": "Wall", "shape": "Round"}]}""")]
    public void GivenATileSetFileThatCannotBeRead_WhenAMapIsCooked_ThenTheCookFails(string tiles)
    {
        File.WriteAllText(Path.Combine(_rawFolder, "cave.tiles.json"), tiles);
        WriteMap(Map);

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    private static int ReadInteger(byte[] bytes, int offset)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));
    }

    private void WriteMap(string map)
    {
        File.WriteAllText(Path.Combine(_rawFolder, "cave.map2d.json"), map);
    }

    private CookOptions CreateOptions()
    {
        return new CookOptions
        {
            Folder = _folder.FullName,
            GpuApi = GpuApi.None,
            SlangCompiler = "slangc",
            DnaAssetsFolder = null
        };
    }
}
