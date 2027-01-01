// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputGamepadTests : IDisposable
{
    private readonly MemoryStack _stack;

    public InputGamepadTests()
    {
        LogMessages.Capture();
        Assert.False(Input.Initialize().IsError);
        _stack = MemoryStack.Create(Memory.Allocator);
    }

    public void Dispose()
    {
        _stack.Destroy();
        Input.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAButtonIsReadTwice_ThenItIsPressedOnce()
    {
        var reading = default(GamepadReading);
        reading.Buttons.Hold((int)GamepadButton.South);

        Input.UpdateGamepad(2, reading);
        Input.UpdateGamepad(2, reading);

        Assert.Equal([CreateButton(InputEventType.GamepadButtonDown, 2, GamepadButton.South)], TakeEvents());
    }

    [Fact]
    public void GivenAPressedTrigger_WhenItIsLetGo_ThenItIsReleased()
    {
        Input.UpdateGamepad(1, new GamepadReading { RightTrigger = 0.9f });
        Input.UpdateGamepad(1, new GamepadReading { RightTrigger = 0.25f });
        InputEvent[] pressed = TakeEvents();

        Input.UpdateGamepad(1, default);

        Assert.Equal([CreateButton(InputEventType.GamepadButtonDown, 1, GamepadButton.RightTrigger)], pressed);
        Assert.Equal([CreateButton(InputEventType.GamepadButtonUp, 1, GamepadButton.RightTrigger)], TakeEvents());
    }

    [Fact]
    public void WhenTheLeftTriggerIsPressed_ThenItsButtonIsPressed()
    {
        Input.UpdateGamepad(1, new GamepadReading { LeftTrigger = 0.9f });

        Assert.Equal([CreateButton(InputEventType.GamepadButtonDown, 1, GamepadButton.LeftTrigger)], TakeEvents());
    }

    [Fact]
    public void WhenASticksReadingStaysTheSame_ThenItMovesOnce()
    {
        var reading = new GamepadReading { LeftStick = new Vector2(0, 1) };

        Input.UpdateGamepad(1, reading);
        Input.UpdateGamepad(1, reading);

        Assert.Equal([CreateStickMove(1, GamepadStick.Left, new Vector2(0, 1))], TakeEvents());
    }

    [Fact]
    public void GivenAStickOutOfTheMiddle_WhenItGoesBackToTheDeadZone_ThenItMovesToZero()
    {
        Input.UpdateGamepad(1, new GamepadReading { RightStick = new Vector2(-1, 0) });
        _ = TakeEvents();

        Input.UpdateGamepad(1, new GamepadReading { RightStick = new Vector2(-0.1f, 0.05f) });

        Assert.Equal([CreateStickMove(1, GamepadStick.Right, Vector2.Zero)], TakeEvents());
    }

    [Fact]
    public void WhenAGamepadIsAdded_ThenTheGameGetsItsNumber()
    {
        var added = new InputEvent
        {
            Type = InputEventType.GamepadAdded,
            Gamepad = 3
        };

        Push(added);

        Assert.Equal([added], TakeEvents());
    }

    [Fact]
    public void GivenTwoGamepads_WhenOneIsRemoved_ThenOnlyItsButtonsAndSticksAreReleasedFirst()
    {
        Push(CreateButton(InputEventType.GamepadButtonDown, 1, GamepadButton.East));
        Push(CreateButton(InputEventType.GamepadButtonDown, 2, GamepadButton.Menu));
        Push(CreateStickMove(2, GamepadStick.Left, new Vector2(0.5f, 0)));
        _ = TakeEvents();

        Push(CreateRemoved(2));

        InputEvent[] expected =
        [
            CreateButton(InputEventType.GamepadButtonUp, 2, GamepadButton.Menu),
            CreateStickMove(2, GamepadStick.Left, Vector2.Zero),
            CreateRemoved(2)
        ];
        Assert.Equal(expected, TakeEvents());
    }

    [Fact]
    public void GivenAHeldButtonAndStick_WhenEverythingIsReleased_ThenBothAreReleased()
    {
        Push(CreateButton(InputEventType.GamepadButtonDown, 4, GamepadButton.RightArrow));
        Push(CreateStickMove(4, GamepadStick.Right, new Vector2(0, -1)));
        _ = TakeEvents();

        Input.ReleaseAll();

        InputEvent[] expected =
        [
            CreateButton(InputEventType.GamepadButtonUp, 4, GamepadButton.RightArrow),
            CreateStickMove(4, GamepadStick.Right, Vector2.Zero)
        ];
        Assert.Equal(expected, TakeEvents());
    }

    [Fact]
    public void GivenAReadingFromBeforeTheWindowLostFocus_WhenItArrivesAfterwards_ThenItsHeldButtonIsNotPressedAgain()
    {
        var reading = default(GamepadReading);
        reading.Buttons.Hold((int)GamepadButton.South);
        Input.UpdateGamepad(1, reading);
        Input.ReleaseKeysAndMouseButtons();

        Input.UpdateGamepad(1, reading);

        Assert.Equal([CreateButton(InputEventType.GamepadButtonDown, 1, GamepadButton.South)], TakeEvents());
    }

    [Fact]
    public void GivenAPushedButton_WhenTheWindowLosesFocus_ThenItIsReleased()
    {
        Input.ReadGamepads(true);
        Push(CreateButton(InputEventType.GamepadButtonDown, 4, GamepadButton.South));
        _ = TakeEvents();

        Input.ReadGamepads(false);

        Assert.Equal([CreateButton(InputEventType.GamepadButtonUp, 4, GamepadButton.South)], TakeEvents());
    }

    [Fact]
    public void GivenAWindowWithoutFocus_WhenAButtonIsPushed_ThenItStaysHeld()
    {
        Input.ReadGamepads(true);
        Input.ReadGamepads(false);

        Push(CreateButton(InputEventType.GamepadButtonDown, 4, GamepadButton.South));
        Input.ReadGamepads(false);

        Assert.Equal([CreateButton(InputEventType.GamepadButtonDown, 4, GamepadButton.South)], TakeEvents());
    }

    [Fact]
    public void WhenEveryButtonIsPressed_ThenEachIsItsOwn()
    {
        for (var button = GamepadButton.South; button <= GamepadButton.RightArrow; button++)
        {
            Push(CreateButton(InputEventType.GamepadButtonDown, 1, button));
        }

        var events = TakeEvents();
        Assert.Equal((int)GamepadButton.RightArrow, events.Length);
        for (var i = 0; i < events.Length; i++)
        {
            Assert.Equal((GamepadButton)(i + 1), events[i].GamepadButton);
        }
    }

    [Fact]
    public void GivenAFullQueue_WhenAHeldButtonAndStickAreReleased_ThenTheirReleasesAreNotLost()
    {
        Push(CreateButton(InputEventType.GamepadButtonDown, 1, GamepadButton.South));
        Push(CreateStickMove(1, GamepadStick.Left, Vector2.UnitX));
        for (var i = 0; i < InputQueue.Capacity; i++)
        {
            Push(CreateStickMove(1, GamepadStick.Left, i % 2 == 0 ? Vector2.UnitY : Vector2.UnitX));
        }

        Push(CreateStickMove(1, GamepadStick.Right, Vector2.UnitX));
        Input.ReleaseAll();

        var events = TakeEvents();
        Assert.Equal(InputQueue.Capacity, events.Length);
        Assert.Equal(CreateButton(InputEventType.GamepadButtonUp, 1, GamepadButton.South), events[^2]);
        Assert.Equal(CreateStickMove(1, GamepadStick.Left, Vector2.Zero), events[^1]);
    }

    [Fact]
    public void GivenAQueueWithOneFreePlace_WhenAStickLeavesTheMiddle_ThenItDoesNotMove()
    {
        PushRemovals(InputQueue.Capacity - 1);

        Push(CreateStickMove(1, GamepadStick.Left, Vector2.UnitX));

        Input.ReleaseAll();
        Assert.Equal(InputQueue.Capacity - 1, TakeEvents().Length);
    }

    [Fact]
    public void GivenAFullQueue_WhenTheRightStickGoesBack_ThenItsReturnIsNotLost()
    {
        Push(CreateStickMove(1, GamepadStick.Right, Vector2.UnitX));
        PushRemovals(InputQueue.Capacity);

        Push(CreateStickMove(1, GamepadStick.Right, Vector2.Zero));

        Assert.Equal(CreateStickMove(1, GamepadStick.Right, Vector2.Zero), TakeEvents()[^1]);
    }

    [Theory]
    [InlineData(InputEventType.GamepadButtonDown, 0, GamepadButton.South, GamepadStick.None, 0, "without its Gamepad,")]
    [InlineData(InputEventType.GamepadAdded, 0, GamepadButton.None, GamepadStick.None, 0, "without its Gamepad,")]
    [InlineData(InputEventType.GamepadRemoved, 5, GamepadButton.None, GamepadStick.None, 0, "without its Gamepad,")]
    [InlineData(InputEventType.GamepadButtonUp, 1, GamepadButton.None, GamepadStick.None, 0, "without its GamepadButton")]
    [InlineData(InputEventType.GamepadButtonDown, 1, (GamepadButton)17, GamepadStick.None, 0, "without its GamepadButton")]
    [InlineData(InputEventType.GamepadStickMove, 1, GamepadButton.None, GamepadStick.None, 0, "without its GamepadStick")]
    [InlineData(InputEventType.GamepadStickMove, 1, GamepadButton.None, (GamepadStick)3, 0, "without its GamepadStick")]
    [InlineData(InputEventType.GamepadStickMove, 1, GamepadButton.None, GamepadStick.Left, 1.1f, "longer than 1")]
    [InlineData(InputEventType.GamepadStickMove, 1, GamepadButton.None, GamepadStick.Left, float.NaN, "longer than 1")]
    public void WhenAnIncompleteEventIsPushed_ThenItIsAProblem(
        InputEventType type,
        int gamepad,
        GamepadButton button,
        GamepadStick stick,
        float x,
        string problem)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Gamepad = gamepad,
            GamepadButton = button,
            GamepadStick = stick,
            StickPosition = new Vector2(x, 0)
        };

        Push(inputEvent);

        Assert.Empty(TakeEvents());
        Assert.Contains(problem, Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoInput_WhenAGamepadsEventIsPushed_ThenItIsAProblem()
    {
        Input.Shutdown();

        Push(CreateButton(InputEventType.GamepadButtonDown, 1, GamepadButton.South));

        Assert.Contains("before the input was initialized", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAReplay_WhenAGamepadIsRead_ThenNothingHappens()
    {
        Input.BeginReplay();
        var reading = new GamepadReading
        {
            LeftStick = Vector2.UnitX,
            RightTrigger = 1
        };

        Input.AddGamepad(1);
        Input.UpdateGamepad(1, reading);
        Input.RemoveGamepad(1);

        Assert.Empty(TakeEvents());
    }

    private static void Push(in InputEvent inputEvent)
    {
        Input.PushEvent(inputEvent);
    }

    private static void PushRemovals(int count)
    {
        for (var i = 0; i < count; i++)
        {
            Push(CreateRemoved(2));
        }
    }

    private static InputEvent CreateButton(
        InputEventType type,
        int gamepad,
        GamepadButton button)
    {
        return new InputEvent
        {
            Type = type,
            Gamepad = gamepad,
            GamepadButton = button
        };
    }

    private static InputEvent CreateStickMove(
        int gamepad,
        GamepadStick stick,
        Vector2 position)
    {
        return new InputEvent
        {
            Type = InputEventType.GamepadStickMove,
            Gamepad = gamepad,
            GamepadStick = stick,
            StickPosition = position
        };
    }

    private static InputEvent CreateRemoved(int gamepad)
    {
        return new InputEvent
        {
            Type = InputEventType.GamepadRemoved,
            Gamepad = gamepad
        };
    }

    private InputEvent[] TakeEvents()
    {
        return Input.TakeEvents(_stack).AsSpan().ToArray();
    }
}
