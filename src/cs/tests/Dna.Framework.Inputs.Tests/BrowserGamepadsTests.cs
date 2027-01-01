// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class BrowserGamepadsTests : IDisposable
{
    private static readonly BrowserGamepad SouthPressed = new()
    {
        IsConnected = 1,
        Buttons = BrowserGamepadButtons.South
    };

    private readonly MemoryStack _stack;

    public BrowserGamepadsTests()
    {
        Assert.False(Input.Initialize().IsError);
        _stack = MemoryStack.Create(Memory.Allocator);
    }

    public void Dispose()
    {
        BrowserGamepads.Shutdown();
        _stack.Destroy();
        Input.Shutdown();
    }

    [Theory]
    [InlineData(0, GamepadButton.South)]
    [InlineData(1, GamepadButton.East)]
    [InlineData(2, GamepadButton.West)]
    [InlineData(3, GamepadButton.North)]
    [InlineData(4, GamepadButton.LeftShoulder)]
    [InlineData(5, GamepadButton.RightShoulder)]
    [InlineData(8, GamepadButton.View)]
    [InlineData(9, GamepadButton.Menu)]
    [InlineData(10, GamepadButton.LeftStick)]
    [InlineData(11, GamepadButton.RightStick)]
    [InlineData(12, GamepadButton.UpArrow)]
    [InlineData(13, GamepadButton.DownArrow)]
    [InlineData(14, GamepadButton.LeftArrow)]
    [InlineData(15, GamepadButton.RightArrow)]
    public void WhenAButtonIsPressed_ThenOnlyItIsRead(int number, GamepadButton button)
    {
        var gamepad = new BrowserGamepad { Buttons = (BrowserGamepadButtons)(1 << number) };

        BrowserGamepads.ReadGamepad(gamepad, out var reading);

        Assert.Equal([button], HeldButtons.Get(reading));
    }

    [Fact]
    public void WhenTheSticksAndTriggersMove_ThenEachIsReadWithUpAsPositive()
    {
        var gamepad = new BrowserGamepad
        {
            LeftStickRight = 1,
            LeftStickDown = 0.5f,
            RightStickRight = -0.25f,
            RightStickDown = -1,
            LeftTrigger = 1,
            RightTrigger = 0.2f
        };

        BrowserGamepads.ReadGamepad(gamepad, out var reading);

        var expected = new GamepadReading
        {
            LeftStick = new Vector2(1, -0.5f),
            RightStick = new Vector2(-0.25f, 1),
            LeftTrigger = 1,
            RightTrigger = 0.2f
        };
        Assert.Equal(expected, reading);
    }

    [Fact]
    public void WhenThePageWritesAGamepad_ThenItsSizeIsTheOneThatThePageUses()
    {
        Assert.Equal(32, sizeof(BrowserGamepad));
    }

    [Fact]
    public void WhenAGamepadIsFound_ThenItIsAddedOnceWithTheNumberOfItsSlot()
    {
        BrowserGamepads.Update(2, SouthPressed, true);
        BrowserGamepads.Update(2, SouthPressed, true);

        Assert.Equal([CreateEvent(InputEventType.GamepadAdded, 3), CreateSouth(InputEventType.GamepadButtonDown, 3)], TakeEvents());
    }

    [Fact]
    public void WhenASlotIsEmpty_ThenNothingHappens()
    {
        BrowserGamepads.Update(0, default, true);

        Assert.Empty(TakeEvents());
    }

    [Fact]
    public void GivenAHeldButton_WhenTheGamepadIsGone_ThenItIsReleasedAndRemovedOnce()
    {
        BrowserGamepads.Update(0, SouthPressed, true);
        _ = TakeEvents();

        BrowserGamepads.Update(0, default, true);
        BrowserGamepads.Update(0, default, true);

        Assert.Equal([CreateSouth(InputEventType.GamepadButtonUp, 1), CreateEvent(InputEventType.GamepadRemoved, 1)], TakeEvents());
    }

    [Fact]
    public void GivenAHeldButton_WhenThePageLosesFocus_ThenItIsReleased()
    {
        BrowserGamepads.Update(0, SouthPressed, true);
        _ = TakeEvents();

        BrowserGamepads.Update(0, SouthPressed, false);

        Assert.Equal([CreateSouth(InputEventType.GamepadButtonUp, 1)], TakeEvents());
    }

    private static InputEvent CreateEvent(InputEventType type, int gamepad)
    {
        return new InputEvent
        {
            Type = type,
            Gamepad = gamepad
        };
    }

    private static InputEvent CreateSouth(InputEventType type, int gamepad)
    {
        return CreateEvent(type, gamepad) with { GamepadButton = GamepadButton.South };
    }

    private InputEvent[] TakeEvents()
    {
        return Input.TakeEvents(_stack).AsSpan().ToArray();
    }
}
