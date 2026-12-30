// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

[Collection(nameof(Memory))]
public sealed class MapPaintingTests : IDisposable
{
    private const float TileSize = 10;
    private const int Wall = 1;
    private const int Grass = 2;
    private const int RawHashOffset = 24;
    private const int FirstShapeOffset = 32;

    private readonly string _name = $"painted-{Guid.NewGuid():N}.map2d";
    private readonly string _cookedPath;
    private readonly string _rawPath;
    private readonly string _raw;
    private readonly GpuViewport _gameArea = new()
    {
        Position = new Vector2(20, 30),
        Size = new Vector2(140, 50)
    };

    private readonly Camera _camera = new()
    {
        Position = new Vector2(70, 25),
        Size = new Vector2(140, 50)
    };

    private readonly World _world;
    private MapEditing _editing;

    public MapPaintingTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var cookedFolder = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        var rawFolder = Path.GetFullPath(Path.Combine(cookedFolder, "..", "raw", "maps"));
        _cookedPath = Path.Combine(cookedFolder, "maps", _name);
        _rawPath = Path.Combine(rawFolder, _name + ".json");
        _raw = File.ReadAllText(Path.Combine(rawFolder, "hills.map2d.json"));
        File.Copy(Path.Combine(cookedFolder, "maps", "hills.map2d"), _cookedPath, true);
        _world = World.Create("Map"u8);
        Maps.Add(_world, Map.ReadFromFile(Encoding.UTF8.GetBytes("maps/" + _name)).Value);
        _editing = MapEditor.Create(Vector2.Zero, TileSize);
        Editing.IsShown = true;
        Editing.IsEditing = true;
    }

    private ref MapEditing Editing => ref _editing;

    public void Dispose()
    {
        MapEditor.Destroy(ref _editing);
        Maps.Destroy(_world);
        _world.Destroy();
        Memory.Shutdown();
        File.Delete(_cookedPath);
        File.Delete(_rawPath);
    }

    [Fact]
    public void WhenTheMouseIsDragged_ThenEveryTileOnItsWayIsPainted()
    {
        Assert.True(Drag(MouseButton.Left, 3, 4, 8, 4));

        for (var column = 2; column <= 8; column++)
        {
            Assert.Equal(Wall, GetTile(column, 4));
        }

        Assert.Equal(0, GetTile(9, 4));
    }

    [Fact]
    public void WhenTheMouseIsDraggedWithItsRightButton_ThenTheTilesOnItsWayAreErased()
    {
        Assert.True(Drag(MouseButton.Right, 12, 2, 12, 4));

        Assert.Equal(0, GetTile(12, 2));
        Assert.Equal(0, GetTile(12, 4));
        Assert.Equal(Wall, GetTile(13, 3));
    }

    [Fact]
    public void GivenADrag_WhenItIsUndoneAndRedone_ThenItIsOneStep()
    {
        var before = GetTiles();
        Assert.True(Drag(MouseButton.Left, 4, 4, 8, 4));
        var after = GetTiles();

        PressUndo();
        Assert.True(Paint());
        Assert.Equal(before, GetTiles());
        Assert.False(Editing.History.IsChanged);
        Assert.False(Editing.History.CanUndo);

        PressKey(Key.LeftShift);
        PressUndo();
        Assert.True(Paint());
        Assert.Equal(after, GetTiles());
    }

    [Fact]
    public void WhenAMapIsEditedAndSaved_ThenItHasUnsavedEditsOnlyInBetweenAndIfItCanBeSaved()
    {
        Editing.CanSave = true;
        Assert.False(HasUnsavedEdits());

        Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        Assert.True(HasUnsavedEdits());
        Editing.CanSave = false;
        Assert.False(HasUnsavedEdits());

        Editing.CanSave = true;
        Editing.History.SetSaved();
        Assert.False(HasUnsavedEdits());
    }

    [Fact]
    public void GivenUnsavedEdits_WhenTheEditorStartsAgain_ThenTheyAreStillUnsavedUntilTheMapIsSaved()
    {
        Editing.CanSave = true;
        Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        Editing.History.Destroy();

        Assert.True(HasUnsavedEdits());
        Assert.True(Editing.History.IsChanged);
        Assert.False(Editing.History.CanUndo);

        Editing.History.SetSaved();
        _world.Get<Map>().HasUnsavedEdits = false;
        Assert.False(HasUnsavedEdits());
    }

    [Fact]
    public void GivenAnUndo_WhenATileIsPainted_ThenWhatWasUndoneIsForgottenAndTheMapIsChanged()
    {
        Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        Editing.History.SetSaved();
        PressUndo();
        Assert.True(Paint());

        Assert.True(Drag(MouseButton.Left, 6, 4, 6, 4));

        Assert.False(Editing.History.CanRedo);
        Assert.True(Editing.History.IsChanged);
    }

    [Theory]
    [InlineData(4, 2, 7, 3, 4, true)]
    [InlineData(7, 3, 4, 2, 4, true)]
    [InlineData(7, 2, 4, 3, 7, false)]
    [InlineData(4, 3, 7, 2, 7, false)]
    public void WhenASlopeIsDragged_ThenItGoesTheWayItIsDragged(
        int fromColumn,
        int fromRow,
        int toColumn,
        int toRow,
        int lowColumn,
        bool isRisingRight)
    {
        var slope = MapPainting.GetSlope(
            _world.Get<Map>(),
            CreateCell(fromColumn, fromRow),
            CreateCell(toColumn, toRow),
            false);

        Assert.Equal(2, slope.RowCount);
        Assert.Equal(2, slope.BottomRow);
        Assert.Equal(lowColumn, slope.LowColumn);
        Assert.Equal(isRisingRight, slope.IsRisingRight);
    }

    [Fact]
    public void WhenASteepSlopeIsDragged_ThenItHasSolidTilesUnderItAndIsUndoneAsOne()
    {
        Editing.Tool = MapTool.SteepSlope;

        Assert.True(Drag(MouseButton.Left, 5, 2, 7, 4));

        Assert.Equal(TileShape.SteepRisingRight, GetShape(5, 2));
        Assert.Equal(TileShape.Solid, GetShape(6, 2));
        Assert.Equal(TileShape.SteepRisingRight, GetShape(6, 3));
        Assert.Equal(TileShape.Solid, GetShape(7, 3));
        Assert.Equal(TileShape.SteepRisingRight, GetShape(7, 4));
        PressUndo();
        Assert.True(Paint());
        Assert.Equal(TileShape.None, GetShape(7, 4));
    }

    [Fact]
    public void WhenASlopeIsDraggedPastTheMapsEdge_ThenItStopsThere()
    {
        var slope = MapPainting.GetSlope(
            _world.Get<Map>(),
            CreateCell(10, 3),
            CreateCell(40, 90),
            true);

        Assert.Equal(2, slope.RowCount);
    }

    [Fact]
    public void GivenAGentleSlope_WhenHalfOfItIsErased_ThenItsOtherHalfIsToo()
    {
        Assert.Equal(TileShape.GentleRisingRightHigh, GetShape(1, 1));

        Assert.True(Drag(MouseButton.Right, 1, 1, 1, 1));

        Assert.Equal(0, GetTile(0, 1));
        Assert.Equal(0, GetTile(1, 1));
    }

    [Fact]
    public void GivenAPlaceThatIsKeptClear_WhenSolidTilesArePainted_ThenItStaysClear()
    {
        var box = Aabb.Create(new Vector2(55, 45), new Vector2(3));

        Assert.True(Drag(MouseButton.Left, 4, 4, 6, 4, box));
        Assert.Equal(Wall, GetTile(4, 4));
        Assert.Equal(0, GetTile(5, 4));
        Assert.Equal(Wall, GetTile(6, 4));
    }

    [Fact]
    public void GivenAPlaceThatIsKeptClear_WhenGrassIsPainted_ThenItHasGrass()
    {
        var box = Aabb.Create(new Vector2(55, 45), new Vector2(3));
        Editing.Tile = Grass;

        Assert.True(Drag(MouseButton.Left, 5, 4, 5, 4, box));
        Assert.Equal(Grass, GetTile(5, 4));
    }

    [Fact]
    public void GivenAPlaceThatIsKeptClear_WhenASlopeIsDraggedOverIt_ThenNothingIsPainted()
    {
        Editing.Tool = MapTool.SteepSlope;
        var before = GetTiles();

        Assert.False(Drag(MouseButton.Left, 5, 3, 6, 4, Aabb.Create(new Vector2(65, 35), new Vector2(3))));

        Assert.Equal(before, GetTiles());
    }

    [Fact]
    public void GivenAGameInPlay_WhenTheMouseIsPressed_ThenNothingIsPainted()
    {
        Editing.IsEditing = false;

        Handle(InputEventType.MouseButtonDown, MouseButton.Left, 4, 4);

        Assert.False(Paint());
        Assert.Equal(0, GetTile(4, 4));
    }

    [Fact]
    public void GivenAWindowThatIsNotShown_WhenTheMouseIsPressed_ThenNothingIsPainted()
    {
        Editing.IsEditing = true;
        Editing.IsShown = false;

        Handle(InputEventType.MouseButtonDown, MouseButton.Left, 4, 4);

        Assert.False(Paint());
        Assert.Equal(0, GetTile(4, 4));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void GivenAnUnchangedMap_WhenItIsSaved_ThenItsFileStaysAsItWas(string lineEnd)
    {
        var raw = _raw.ReplaceLineEndings(lineEnd);
        File.WriteAllText(_rawPath, raw);

        Assert.False(MapRawFile.SaveOver(ref _world.Get<Map>()).IsError);

        Assert.Equal(raw, File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAMapWithAChangedRow_WhenItIsSaved_ThenOnlyThatRowIsWritten()
    {
        File.WriteAllText(_rawPath, _raw);
        Assert.True(Drag(MouseButton.Left, 4, 4, 6, 4));

        Assert.False(MapRawFile.Save(ref _world.Get<Map>()).IsError);

        Assert.Equal(_raw.Replace("  ##        ##", "  #####     ##", StringComparison.Ordinal), File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAFileThatCannotBeWritten_WhenItsMapIsSaved_ThenTheOldFileStays()
    {
        File.WriteAllText(_rawPath, _raw);
        Assert.True(Drag(MouseButton.Left, 4, 4, 6, 4));
        var folder = Directory.CreateDirectory(_rawPath + ".writing");

        var saved = MapRawFile.Save(ref _world.Get<Map>());
        folder.Delete();

        Assert.Equal(ErrorCode.FileUnwritable, saved.Error.Code);
        Assert.Equal(_raw, File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAMapWhoseRawFileChanged_WhenItIsSaved_ThenTheFileStays()
    {
        var changed = _raw.Replace("\"x\": 8", "\"x\": 7", StringComparison.Ordinal);
        Assert.NotEqual(_raw, changed);
        Assert.True(Drag(MouseButton.Left, 4, 4, 6, 4));
        File.WriteAllText(_rawPath, changed);

        Assert.Equal(ErrorCode.FileChanged, MapRawFile.Save(ref _world.Get<Map>()).Error.Code);
        Assert.Equal(changed, File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAMapWhoseRawFileChanged_WhenItIsSavedOverIt_ThenTheFileHasTheMap()
    {
        var changed = _raw.Replace("\"x\": 8", "\"x\": 7", StringComparison.Ordinal);
        Assert.NotEqual(_raw, changed);
        Assert.True(Drag(MouseButton.Left, 4, 4, 6, 4));
        File.WriteAllText(_rawPath, changed);
        Assert.Equal(ErrorCode.FileChanged, MapRawFile.Save(ref _world.Get<Map>()).Error.Code);

        Assert.False(MapRawFile.SaveOver(ref _world.Get<Map>()).IsError);
        Assert.Equal(_raw.Replace("  ##        ##", "  #####     ##", StringComparison.Ordinal), File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAMapThatWasSavedAndNotCooked_WhenItIsSavedAgain_ThenTheFileHasItsLastEdits()
    {
        File.WriteAllText(_rawPath, _raw);
        Assert.True(Drag(MouseButton.Left, 4, 4, 5, 4));
        Assert.False(MapRawFile.Save(ref _world.Get<Map>()).IsError);
        Assert.True(Drag(MouseButton.Left, 6, 4, 6, 4));

        Assert.False(MapRawFile.Save(ref _world.Get<Map>()).IsError);

        Assert.Equal(_raw.Replace("  ##        ##", "  #####     ##", StringComparison.Ordinal), File.ReadAllText(_rawPath));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenAMapThatWasCookedAgain_WhenItIsSaved_ThenItsFileIsWrittenOnlyIfTheMapWasReloaded(bool hasEdits)
    {
        var changed = _raw + "\n";
        File.WriteAllText(_rawPath, changed);
        if (hasEdits)
        {
            Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        }

        CookWithATileErased(changed);
        Assert.Equal(!hasEdits, Maps.Reload(_world));

        var saved = MapRawFile.Save(ref _world.Get<Map>());

        Assert.Equal(hasEdits ? ErrorCode.FileChanged : ErrorCode.None, saved.IsError ? saved.Error.Code : ErrorCode.None);
    }

    [Fact]
    public void GivenACookedMapWithAnotherSize_WhenTheOldMapIsSaved_ThenItIsAnErrorAndTheFileStaysAsItWas()
    {
        const int columnCountOffset = 4;
        const int rowCountOffset = 8;
        var changed = _raw + "\n";
        File.WriteAllText(_rawPath, changed);
        var cooked = File.ReadAllBytes(_cookedPath);
        (cooked[columnCountOffset], cooked[rowCountOffset]) = (cooked[rowCountOffset], cooked[columnCountOffset]);
        BinaryPrimitives.WriteUInt64LittleEndian(cooked.AsSpan(RawHashOffset), FileHash.Create(Encoding.UTF8.GetBytes(changed)));
        File.WriteAllBytes(_cookedPath, cooked);
        _world.Get<MapWatch>().CookedCount--;
        Assert.False(Maps.Reload(_world));

        Assert.Equal(ErrorCode.FileChanged, MapRawFile.Save(ref _world.Get<Map>()).Error.Code);
        Assert.Equal(changed, File.ReadAllText(_rawPath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("""{"rows": {}}""")]
    [InlineData("""{"rows": ["##" """)]
    public void GivenARawFileThatIsNotAMap_WhenAMapIsSavedOverIt_ThenTheFileStaysAsItWas(string raw)
    {
        File.WriteAllText(_rawPath, raw);

        var saved = MapRawFile.SaveOver(ref _world.Get<Map>());

        Assert.Equal(ErrorCode.FileDamaged, saved.Error.Code);
        Assert.Equal(raw, File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAMapThatWasCookedAgain_WhenItIsReloaded_ThenItHasTheNewTiles()
    {
        Assert.False(Maps.Reload(_world));
        CookWithATileErased(_raw);

        Assert.True(Maps.Reload(_world));

        Assert.Equal(0, GetTile(0, 0));
    }

    [Fact]
    public void GivenAMapWhoseTileGotAnotherShape_WhenItIsReloaded_ThenItHasTheNewShape()
    {
        CookWith(FirstShapeOffset, (byte)TileShape.SteepRisingRight, _raw);

        Assert.True(Maps.Reload(_world));

        Assert.Equal(TileShape.SteepRisingRight, GetShape(0, 0));
    }

    [Fact]
    public void GivenAMapWithEditsThatAreNotSaved_WhenItIsReloaded_ThenItKeepsThem()
    {
        Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        CookWithATileErased(_raw);

        Assert.False(Maps.Reload(_world));

        Assert.Equal(Wall, GetTile(0, 0));
        Assert.Equal(Wall, GetTile(4, 4));
    }

    [Fact]
    public void GivenAnEditedMapThatWasCookedAgain_WhenItsEditsAreUndone_ThenItIsReloadedOnce()
    {
        Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        CookWithATileErased(_raw);
        Assert.False(Maps.Reload(_world));
        PressUndo();
        Assert.True(Paint());

        Assert.True(Maps.Reload(_world));

        Assert.Equal(0, GetTile(0, 0));
        Assert.Equal(0, GetTile(4, 4));
        Assert.False(Maps.Reload(_world));
    }

    [Fact]
    public void GivenASavedMap_WhenItIsReloaded_ThenWhatWasCookedBeforeItDoesNotReplaceIt()
    {
        Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        CookWithATileErased(_raw + "\n");
        Assert.False(Maps.Reload(_world));
        Assert.False(MapRawFile.SaveOver(ref _world.Get<Map>()).IsError);
        Editing.History.SetSaved();

        Assert.False(Maps.Reload(_world));
        _world.Get<MapWatch>().CookedCount--;
        Assert.False(Maps.Reload(_world));

        Assert.Equal(Wall, GetTile(0, 0));
        Assert.Equal(Wall, GetTile(4, 4));
        Assert.True(Editing.History.CanUndo);
    }

    [Fact]
    public void GivenAMapThatWasNeverEdited_WhenARedoIsAskedFor_ThenThereIsNone()
    {
        PressKey(Key.LeftShift);
        PressUndo();

        Assert.False(Paint());
        Assert.False(Editing.History.CanRedo);
    }

    [Fact]
    public void GivenAMapWithSavedEdits_WhenItIsReloaded_ThenThereIsNothingToUndo()
    {
        Assert.True(Drag(MouseButton.Left, 4, 4, 4, 4));
        Editing.History.SetSaved();
        Assert.False(HasUnsavedEdits());
        CookWithATileErased(_raw);

        Assert.True(Maps.Reload(_world));

        Assert.False(Paint());
        Assert.False(Editing.History.CanUndo);
        Assert.False(Editing.History.IsChanged);
    }

    [Fact]
    public void GivenAMapSavedDuringADrag_WhenTheRestOfTheDragIsUndone_ThenTheMapIsAsItWasSaved()
    {
        Handle(InputEventType.MouseButtonDown, MouseButton.Left, 4, 4);
        Assert.True(Paint());
        Editing.History.SetSaved();
        Handle(InputEventType.MouseMove, MouseButton.None, 6, 4);
        Handle(InputEventType.MouseButtonUp, MouseButton.Left, 6, 4);
        Assert.True(Paint());

        PressUndo();
        Assert.True(Paint());

        Assert.False(Editing.History.IsChanged);
        Assert.Equal(Wall, GetTile(4, 4));
        Assert.Equal(0, GetTile(6, 4));
    }

    private bool HasUnsavedEdits()
    {
        _ = Paint();
        return _world.Get<Map>().HasUnsavedEdits;
    }

    private static MapCell CreateCell(int column, int row)
    {
        return new MapCell
        {
            Column = column,
            Row = row
        };
    }

    private void CookWithATileErased(string raw)
    {
        CookWith(FirstShapeOffset + 8, 0, raw);
    }

    private void CookWith(
        int offset,
        byte value,
        string raw)
    {
        File.WriteAllText(_rawPath, raw);
        var cooked = File.ReadAllBytes(_cookedPath);
        cooked[offset] = value;
        BinaryPrimitives.WriteUInt64LittleEndian(cooked.AsSpan(RawHashOffset), FileHash.Create(Encoding.UTF8.GetBytes(raw)));
        File.WriteAllBytes(_cookedPath, cooked);
        _world.Get<MapWatch>().CookedCount--;
    }

    private bool Drag(
        MouseButton button,
        int fromColumn,
        int fromRow,
        int toColumn,
        int toRow,
        params ReadOnlySpan<Aabb> keptClear)
    {
        Handle(InputEventType.MouseButtonDown, button, fromColumn, fromRow);
        var isChanged = MapEditor.Edit(_world, ref _editing, _camera, _gameArea, keptClear);
        Handle(InputEventType.MouseMove, MouseButton.None, toColumn, toRow);
        Handle(InputEventType.MouseButtonUp, button, toColumn, toRow);
        isChanged |= MapEditor.Edit(_world, ref _editing, _camera, _gameArea, keptClear);
        return isChanged;
    }

    private void Handle(
        InputEventType type,
        MouseButton button,
        int column,
        int row)
    {
        var inImage = new Vector2((column + 0.5f) * TileSize, 50 - ((row + 0.5f) * TileSize));
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button,
            MousePosition = _gameArea.Position + inImage
        };
        MapEditor.HandleEvent(ref _editing, inputEvent, false);
    }

    private bool Paint()
    {
        return MapEditor.Edit(_world, ref _editing, _camera, _gameArea, default);
    }

    private void PressUndo()
    {
        PressKey(Key.LeftSuper);
        PressKey(Key.Z);
    }

    private void PressKey(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        MapEditor.HandleEvent(ref _editing, inputEvent, false);
    }

    private int GetTile(int column, int row)
    {
        return _world.Get<Map>().GetTile(column, row);
    }

    private TileShape GetShape(int column, int row)
    {
        return _world.Get<Map>().GetShape(column, row);
    }

    private List<int> GetTiles()
    {
        var tiles = new List<int>();
        for (var row = 0; row < 5; row++)
        {
            for (var column = 0; column < 14; column++)
            {
                tiles.Add(GetTile(column, row));
            }
        }

        return tiles;
    }
}
