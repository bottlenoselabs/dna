// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

[Collection(nameof(Memory))]
public sealed class MapPlacingTests : IDisposable
{
    private const float TileSize = 10;
    private const int Player = 0;
    private const int Enemy = 1;
    private const int Coin = 2;

    private readonly string _name = $"placed-{Guid.NewGuid():N}.map2d";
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

    public MapPlacingTests()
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
        var options = new MapKindOptions { Box = Aabb.Create(new Vector2(0, 5), new Vector2(4, 5)) };
        MapEditor.AddKind(ref _editing, "Player"u8, options with { IsOnlyOne = true });
        MapEditor.AddKind(ref _editing, "Enemy"u8, options);
        MapEditor.AddKind(ref _editing, "Coin"u8, options);
        Editing.Tool = MapTool.Entity;
        Editing.Kind = Enemy;
        Editing.IsShown = true;
        Editing.IsEditing = true;
    }

    private ref MapEditing Editing => ref _editing;

    private ReadOnlySpan<MapEntity> Entities => _world.Get<Map>().Entities;

    public void Dispose()
    {
        Multiplayer.IsClient = false;
        MapEditor.Destroy(ref _editing);
        Maps.Destroy(_world);
        _world.Destroy();
        Memory.Shutdown();
        File.Delete(_cookedPath);
        File.Delete(_rawPath);
    }

    [Fact]
    public void WhenAnEmptyPlaceIsClicked_ThenTheChosenKindIsPlacedThere()
    {
        Assert.True(Click(MouseButton.Left, 5.1f, 3.7f));

        Assert.Equal(4, Entities.Length);
        AssertEntity(3, "Enemy", 5, 3);
        Assert.True(Editing.History.IsChanged);
    }

    [Fact]
    public void GivenAKindThatTheMapHasNoneOf_WhenAnEmptyPlaceIsClicked_ThenItIsPlacedThere()
    {
        Editing.Kind = Coin;

        Assert.True(Click(MouseButton.Left, 5.4f, 3.5f));

        AssertEntity(3, "Coin", 5.5f, 3);
        AssertEntity(1, "Enemy", 8, 1);
        Assert.True(_world.Get<Map>().GetTileName(1) == "Wall"u8);
    }

    [Fact]
    public void WhenAnEntityIsDragged_ThenItMovesAndItsKindIsChosen()
    {
        Editing.Kind = Coin;

        Assert.True(Drag(MouseButton.Left, 8.2f, 1.9f, 6.2f, 3.9f));

        Assert.Equal(3, Entities.Length);
        AssertEntity(1, "Enemy", 6, 3);
        Assert.Equal(Enemy, Editing.Kind);
    }

    [Fact]
    public void WhenAnEntityIsClicked_ThenItStaysWhereItIs()
    {
        Assert.False(Click(MouseButton.Left, 8.3f, 1.8f));

        AssertEntity(1, "Enemy", 8, 1);
        Assert.False(Editing.History.IsChanged);
    }

    [Fact]
    public void WhenAnEntityIsRightClicked_ThenItIsDeleted()
    {
        Assert.True(Click(MouseButton.Right, 8, 1.5f));

        Assert.Equal(2, Entities.Length);
        AssertEntity(1, "Player", 9, 1);
    }

    [Fact]
    public void WhenATileIsRightClicked_ThenItIsNotDeleted()
    {
        Assert.False(Click(MouseButton.Right, 13.5f, 2.5f));

        Assert.Equal(1, _world.Get<Map>().GetTile(13, 2));
    }

    [Fact]
    public void GivenAKindWithOnlyOne_WhenItIsRightClicked_ThenItIsNotDeleted()
    {
        Editing.Kind = Player;

        Assert.False(Click(MouseButton.Right, 1.5f, 2.5f));

        Assert.Equal(3, Entities.Length);
    }

    [Fact]
    public void GivenAKindWithOnlyOne_WhenAnEmptyPlaceIsClicked_ThenItIsMovedThere()
    {
        Editing.Kind = Player;

        Assert.True(Click(MouseButton.Left, 5, 3.5f));

        Assert.Equal(3, Entities.Length);
        AssertEntity(0, "Player", 5, 3);
    }

    [Theory]
    [InlineData(12.9f, 3.5f)]
    [InlineData(12.6f, 1.5f)]
    [InlineData(0.1f, 3.5f)]
    [InlineData(4.5f, 0.5f)]
    [InlineData(3.5f, 2.4f)]
    public void WhenATileOrOutsideTheMapIsClicked_ThenNothingIsPlaced(float x, float y)
    {
        Assert.False(Click(MouseButton.Left, x, y));

        Assert.Equal(3, Entities.Length);
        Assert.False(Editing.History.IsChanged);
    }

    [Fact]
    public void GivenThreeChanges_WhenTheyAreUndoneAndRedone_ThenEachIsOneStep()
    {
        Assert.True(Click(MouseButton.Left, 5, 3.5f));
        Assert.True(Drag(MouseButton.Left, 5, 3.5f, 7, 3.5f));
        Assert.True(Click(MouseButton.Right, 8, 1.5f));
        AssertEntity(2, "Enemy", 7, 3);

        Editing.IsUndoAsked = true;
        Assert.True(Edit());
        AssertEntity(1, "Enemy", 8, 1);
        Editing.IsUndoAsked = true;
        Assert.True(Edit());
        AssertEntity(3, "Enemy", 5, 3);
        Editing.IsUndoAsked = true;
        Assert.True(Edit());
        Assert.Equal(3, Entities.Length);
        Assert.False(Editing.History.IsChanged);

        for (var i = 0; i < 3; i++)
        {
            Editing.IsRedoAsked = true;
            Assert.True(Edit());
        }

        Assert.Equal(3, Entities.Length);
        AssertEntity(2, "Enemy", 7, 3);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void GivenAMapWithChangedEntities_WhenItIsSaved_ThenOnlyThoseAreWritten(string lineEnd)
    {
        var raw = _raw.ReplaceLineEndings("\n");
        File.WriteAllText(_rawPath, raw.ReplaceLineEndings(lineEnd));
        Assert.True(Click(MouseButton.Left, 5.6f, 3.5f));
        Assert.True(Click(MouseButton.Right, 8, 1.5f));

        Assert.False(MapRawFile.SaveOver(ref _world.Get<Map>()).IsError);

        var expected = raw
            .Replace("    { \"kind\": \"Enemy\", \"x\": 8, \"y\": 1 },\n", string.Empty, StringComparison.Ordinal)
            .Replace("\"x\": 9, \"y\": 1 }", "\"x\": 9, \"y\": 1 },\n    { \"kind\": \"Enemy\", \"x\": 5.5, \"y\": 3 }", StringComparison.Ordinal);
        Assert.Equal(expected.ReplaceLineEndings(lineEnd), File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAFileWithoutEntities_WhenAMapIsSavedOverIt_ThenTheyAreAdded()
    {
        File.WriteAllText(_rawPath, "{\n  \"rows\": []\n}\n");

        Assert.False(MapRawFile.SaveOver(ref _world.Get<Map>()).IsError);

        Assert.EndsWith("  ],\n  \"entities\": [\n    { \"kind\": \"Player\", \"x\": 1.5, \"y\": 2 },\n    { \"kind\": \"Enemy\", \"x\": 8, \"y\": 1 },\n    { \"kind\": \"Player\", \"x\": 9, \"y\": 1 }\n  ]\n}\n", File.ReadAllText(_rawPath), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFileWhoseEntitiesAreNotAList_WhenAMapIsSavedOverIt_ThenTheFileStaysAsItWas()
    {
        const string raw = """{"rows": [], "entities": {}}""";
        File.WriteAllText(_rawPath, raw);

        Assert.Equal(ErrorCode.FileDamaged, MapRawFile.SaveOver(ref _world.Get<Map>()).Error.Code);

        Assert.Equal(raw, File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenACookedMapWhoseEntitiesChanged_WhenItIsReloaded_ThenItHasThemAndItsKinds()
    {
        var cooked = File.ReadAllBytes(_cookedPath);
        var place = cooked.AsSpan().IndexOf([.. BitConverter.GetBytes(8f), .. BitConverter.GetBytes(1f)]);
        BitConverter.GetBytes(7f).CopyTo(cooked, place);
        File.WriteAllText(_rawPath, _raw);
        File.WriteAllBytes(_cookedPath, cooked);
        _world.Get<MapWatch>().CookedCount--;

        Assert.True(Maps.Reload(_world));

        AssertEntity(1, "Enemy", 7, 1);
        Editing.Kind = Coin;
        _ = Click(MouseButton.None, 5, 3.5f);
        Assert.True(Click(MouseButton.Left, 5, 3.5f));
        AssertEntity(3, "Coin", 5, 3);
    }

    [Fact]
    public void GivenAnEntityThatWasPlaced_WhenItIsUndoneWithKeys_ThenItIsGone()
    {
        Assert.True(Click(MouseButton.Left, 5.1f, 3.7f));

        PressKey(Key.LeftControl);
        PressKey(Key.Z);

        Assert.True(Edit());
        Assert.Equal(3, Entities.Length);
    }

    [Fact]
    public void GivenAnEntityThatWasPlaced_WhenAClientUndoesIt_ThenItStaysAlsoWhenThePlayerIsNoLongerAClient()
    {
        Assert.True(Click(MouseButton.Left, 5.1f, 3.7f));
        Multiplayer.IsClient = true;

        PressKey(Key.LeftControl);
        PressKey(Key.Z);
        Assert.False(Edit());
        Multiplayer.IsClient = false;

        Assert.False(Edit());
        Assert.Equal(4, Entities.Length);
    }

    [Fact]
    public void WhenAClientClicksAnEmptyPlace_ThenNothingIsPlacedThere()
    {
        Multiplayer.IsClient = true;

        Assert.False(Click(MouseButton.Left, 5.1f, 3.7f));

        Assert.Equal(3, Entities.Length);
    }

    [Fact]
    public void GivenACookedMapWhereOnlyAnEntitysKindChanged_WhenItIsReloaded_ThenTheEntityHasTheNewKind()
    {
        var cooked = File.ReadAllBytes(_cookedPath);
        var kind = _world.Get<Map>().Entities[0].Kind;
        var place = cooked.AsSpan().IndexOf([.. BitConverter.GetBytes(8f), .. BitConverter.GetBytes(1f)]);
        BitConverter.GetBytes(kind).CopyTo(cooked, place - sizeof(int));
        File.WriteAllText(_rawPath, _raw);
        File.WriteAllBytes(_cookedPath, cooked);
        _world.Get<MapWatch>().CookedCount--;

        Assert.True(Maps.Reload(_world));

        AssertEntity(1, "Player", 8, 1);
    }

    private void AssertEntity(
        int index,
        string kind,
        float x,
        float y)
    {
        Assert.Equal(kind, Encoding.UTF8.GetString(_world.Get<Map>().GetKindName(Entities[index].Kind).AsUtf8()));
        Assert.Equal(new Vector2(x, y), Entities[index].Position);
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

    private bool Click(
        MouseButton button,
        float x,
        float y)
    {
        return Drag(
            button,
            x,
            y,
            x,
            y);
    }

    private bool Drag(
        MouseButton button,
        float fromX,
        float fromY,
        float toX,
        float toY)
    {
        Handle(InputEventType.MouseButtonDown, button, fromX, fromY);
        var isChanged = Edit();
        Handle(InputEventType.MouseMove, MouseButton.None, toX, toY);
        Handle(InputEventType.MouseButtonUp, button, toX, toY);
        isChanged |= Edit();
        return isChanged;
    }

    private bool Edit()
    {
        return MapEditor.Edit(_world, ref _editing, _camera, _gameArea, default);
    }

    private void Handle(
        InputEventType type,
        MouseButton button,
        float x,
        float y)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button,
            MousePosition = _gameArea.Position + new Vector2(x * TileSize, 50 - (y * TileSize))
        };
        MapEditor.HandleEvent(ref _editing, inputEvent, false);
    }
}
