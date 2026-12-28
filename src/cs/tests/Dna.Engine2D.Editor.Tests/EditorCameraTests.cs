// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

public sealed class EditorCameraTests
{
    private readonly GpuViewport _gameArea = new()
    {
        Position = new Vector2(100, 50),
        Size = new Vector2(400, 200)
    };

    private readonly Camera _gameCamera = new()
    {
        Position = new Vector2(30, 20),
        Size = new Vector2(200, 100)
    };

    private readonly Aabb _area = Aabb.Create(Vector2.Zero, new Vector2(500, 100));
    private EditorCamera _camera;

    public EditorCameraTests()
    {
        Update(true, 0);
    }

    private Camera View => _camera.GetCamera(_gameCamera);

    [Fact]
    public void GivenACameraThatMoved_WhenEditingStopsAndStartsAgain_ThenItIsWhereTheGamesCameraIs()
    {
        Assert.Equal(_gameCamera.Position, View.Position);
        Press(Key.D);
        Update(true, 0.5f);
        Assert.NotEqual(_gameCamera.Position, View.Position);

        Update(false, 0.5f);
        Assert.Equal(_gameCamera.Position, View.Position);
        Update(true, 0.5f);

        Assert.Equal(_gameCamera.Position, View.Position);
        Assert.Equal(_gameCamera.Size, View.Size);
    }

    [Theory]
    [InlineData(Key.A, -50, 0)]
    [InlineData(Key.RightArrow, 50, 0)]
    [InlineData(Key.W, 0, 50)]
    [InlineData(Key.DownArrow, 0, -50)]
    public void WhenAMoveKeyIsHeld_ThenTheCameraMovesUntilItIsReleased(
        Key key,
        float x,
        float y)
    {
        Press(key);
        Update(true, 0.5f);
        Send(InputEventType.KeyUp, key);
        Update(true, 0.5f);

        AssertNear(_gameCamera.Position + new Vector2(x, y), View.Position);
    }

    [Fact]
    public void WhenKeysForTheUiAndShortcutsArePressed_ThenTheCameraDoesNotMove()
    {
        _ = _camera.HandleEvent(CreateKeyDown(Key.A), true);
        Press(Key.D);
        Press(Key.LeftSuper);
        Press(Key.S);
        Update(true, 0.5f);

        Assert.Equal(_gameCamera.Position, View.Position);
    }

    [Theory]
    [InlineData(MouseButton.Middle, false)]
    [InlineData(MouseButton.Left, true)]
    public void WhenTheMouseDragsTheCamera_ThenTheWorldStaysUnderTheMouse(MouseButton button, bool isSpaceHeld)
    {
        if (isSpaceHeld)
        {
            Press(Key.Space);
        }

        var before = GetWorldPosition(new Vector2(300, 150));
        Assert.True(SendMouse(InputEventType.MouseButtonDown, button, new Vector2(300, 150)));
        Assert.False(SendMouse(InputEventType.MouseMove, MouseButton.None, new Vector2(260, 170)));
        Assert.True(SendMouse(InputEventType.MouseButtonUp, button, new Vector2(260, 170)));
        Assert.False(SendMouse(InputEventType.MouseMove, MouseButton.None, new Vector2(200, 100)));
        Update(true, 0);

        AssertNear(before, GetWorldPosition(new Vector2(260, 170)));
        AssertNear(new Vector2(50, 30), View.Position);
    }

    [Fact]
    public void GivenSpaceIsNotHeld_WhenTheLeftButtonIsPressed_ThenItIsLeftForTheTools()
    {
        Assert.False(SendMouse(InputEventType.MouseButtonDown, MouseButton.Left, new Vector2(300, 150)));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(-1)]
    public void WhenTheWheelIsTurned_ThenTheCameraZoomsAtTheMouse(float notches)
    {
        var pointer = new Vector2(350, 120);
        var before = GetWorldPosition(pointer);

        Assert.True(Turn(notches, pointer));
        Update(true, 0);

        AssertNear(before, GetWorldPosition(pointer));
        Assert.Equal(notches > 0, View.Size.X < _gameCamera.Size.X);
    }

    [Fact]
    public void WhenTheCameraZoomsAllTheWayOutAndIn_ThenItSeesTheWholeAreaStaysInItAndStopsUpClose()
    {
        _ = Turn(-100, new Vector2(100, 50));
        Press(Key.A);
        Update(true, 100);

        AssertNear(new Vector2(1100, 550), View.Size);
        Assert.Equal(-500, View.Position.X);

        _ = Turn(100, new Vector2(100, 50));
        Update(true, 0);
        AssertNear(new Vector2(50, 25), View.Size);
    }

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, 0.01f);
        Assert.Equal(expected.Y, actual.Y, 0.01f);
    }

    private static InputEvent CreateKeyDown(Key key)
    {
        return new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
    }

    private void Update(bool isEditing, float seconds)
    {
        _camera.Update(
            isEditing,
            _gameCamera,
            _gameArea,
            _area,
            TimeSpan.FromSeconds(seconds));
    }

    private Vector2 GetWorldPosition(Vector2 mousePosition)
    {
        return View.GetWorldPosition(mousePosition - _gameArea.Position, _gameArea.Size);
    }

    private void Press(Key key)
    {
        Send(InputEventType.KeyDown, key);
    }

    private void Send(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        _ = _camera.HandleEvent(inputEvent, false);
    }

    private bool SendMouse(
        InputEventType type,
        MouseButton button,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button,
            MousePosition = position
        };
        return _camera.HandleEvent(inputEvent, false);
    }

    private bool Turn(float notches, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = new Vector2(0, notches),
            MousePosition = position
        };
        return _camera.HandleEvent(inputEvent, false);
    }
}
