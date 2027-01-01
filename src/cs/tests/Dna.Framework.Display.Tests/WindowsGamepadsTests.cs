// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Display))]
public sealed unsafe class WindowsGamepadsTests : IDisposable
{
    private static readonly XInputGamepad SouthPressed = new() { Buttons = XInputButtons.A };

    private static readonly List<int> ReadSlots = [];
    private static int _connectedSlot;

    private readonly MemoryStack _stack;

    public WindowsGamepadsTests()
    {
        Assert.False(Input.Initialize().IsError);
        ReadSlots.Clear();
        _connectedSlot = 0;
        _stack = MemoryStack.Create(Memory.Allocator);
    }

    public void Dispose()
    {
        WindowsGamepads.Shutdown();
        _stack.Destroy();
        Input.Shutdown();
    }

    [Theory]
    [InlineData(0x1000, GamepadButton.South)]
    [InlineData(0x2000, GamepadButton.East)]
    [InlineData(0x4000, GamepadButton.West)]
    [InlineData(0x8000, GamepadButton.North)]
    [InlineData(0x0100, GamepadButton.LeftShoulder)]
    [InlineData(0x0200, GamepadButton.RightShoulder)]
    [InlineData(0x0040, GamepadButton.LeftStick)]
    [InlineData(0x0080, GamepadButton.RightStick)]
    [InlineData(0x0010, GamepadButton.Menu)]
    [InlineData(0x0020, GamepadButton.View)]
    [InlineData(0x0001, GamepadButton.UpArrow)]
    [InlineData(0x0002, GamepadButton.DownArrow)]
    [InlineData(0x0004, GamepadButton.LeftArrow)]
    [InlineData(0x0008, GamepadButton.RightArrow)]
    public void WhenAButtonIsPressed_ThenOnlyItIsRead(int bit, GamepadButton button)
    {
        var gamepad = new XInputGamepad { Buttons = (XInputButtons)bit };

        WindowsGamepads.ReadGamepad(gamepad, out var reading);

        var buttons = reading.Buttons;
        Assert.Equal([button], Enum.GetValues<GamepadButton>().Where(other => buttons.IsHeld((int)other)));
    }

    [Fact]
    public void WhenTheSticksAndTriggersMove_ThenEachIsRead()
    {
        var gamepad = new XInputGamepad
        {
            LeftStickX = short.MaxValue,
            LeftStickY = -short.MaxValue,
            RightStickY = short.MaxValue,
            LeftTrigger = byte.MaxValue,
            RightTrigger = 51
        };

        WindowsGamepads.ReadGamepad(gamepad, out var reading);

        var expected = new GamepadReading
        {
            LeftStick = new Vector2(1, -1),
            RightStick = new Vector2(0, 1),
            LeftTrigger = 1,
            RightTrigger = 0.2f
        };
        Assert.Equal(expected, reading);
    }

    [Fact]
    public void WhenAStickIsAllTheWayLeft_ThenItsPositionIsNoLongerThanOne()
    {
        var gamepad = new XInputGamepad { LeftStickX = short.MinValue };

        WindowsGamepads.Update(0, gamepad, true);

        var events = TakeEvents();
        Assert.Equal(2, events.Length);
        Assert.Equal(new Vector2(-1, 0), events[1].StickPosition);
    }

    [Fact]
    public void WhenAGamepadIsFound_ThenItIsAddedOnceWithTheNumberOfItsSlot()
    {
        WindowsGamepads.Update(2, SouthPressed, true);
        WindowsGamepads.Update(2, SouthPressed, true);

        Assert.Equal([CreateEvent(InputEventType.GamepadAdded, 3), CreateSouth(InputEventType.GamepadButtonDown, 3)], TakeEvents());
    }

    [Fact]
    public void GivenAHeldButton_WhenTheGamepadIsGone_ThenItIsReleasedAndRemovedOnce()
    {
        WindowsGamepads.Update(0, SouthPressed, true);
        _ = TakeEvents();

        WindowsGamepads.Remove(0);
        WindowsGamepads.Remove(0);

        Assert.Equal([CreateSouth(InputEventType.GamepadButtonUp, 1), CreateEvent(InputEventType.GamepadRemoved, 1)], TakeEvents());
    }

    [Fact]
    public void GivenAHeldButton_WhenTheWindowLosesFocus_ThenItIsReleased()
    {
        WindowsGamepads.Update(0, SouthPressed, true);
        _ = TakeEvents();

        WindowsGamepads.Update(0, SouthPressed, false);

        Assert.Equal([CreateSouth(InputEventType.GamepadButtonUp, 1)], TakeEvents());
    }

    [Fact]
    public void WhenEveryFrameLooksForGamepads_ThenOneSlotIsCheckedEachHalfSecond()
    {
        var checkedSlots = CheckEachTenthOfASecond(21);

        Assert.Equal([(0, 0), (5, 1), (10, 2), (15, 3), (20, 0)], checkedSlots);
    }

    [Fact]
    public void GivenConnectedGamepads_WhenEveryFrameLooksForMore_ThenOnlyEmptySlotsAreChecked()
    {
        WindowsGamepads.Update(0, default, true);
        WindowsGamepads.Update(2, default, true);

        var checkedSlots = CheckEachTenthOfASecond(11);

        Assert.Equal([(0, 1), (5, 3), (10, 1)], checkedSlots);
    }

    [Fact]
    public void GivenFourGamepads_WhenEveryFrameLooksForMore_ThenNoSlotIsChecked()
    {
        for (var slot = 0; slot < Input.MostGamepads; slot++)
        {
            WindowsGamepads.Update(slot, default, true);
        }

        Assert.Empty(CheckEachTenthOfASecond(11));
    }

    [Fact]
    public void GivenAConnectedGamepad_WhenEachFrameReads_ThenItIsReadEachTimeAndOnlyOneEmptySlotIsChecked()
    {
        WindowsGamepads.GetState = &GetFakeState;
        WindowsGamepads.Update(1, default, true);
        _connectedSlot = 1;
        _ = TakeEvents();

        WindowsGamepads.Read(true, Stopwatch.Frequency);
        WindowsGamepads.Read(true, Stopwatch.Frequency);

        Assert.Equal([0, 1, 1], ReadSlots);
        Assert.Equal([CreateSouth(InputEventType.GamepadButtonDown, 2)], TakeEvents());
    }

    [Fact]
    public void GivenAConnectedGamepad_WhenXInputNoLongerHasIt_ThenItIsRemoved()
    {
        WindowsGamepads.GetState = &GetFakeState;
        WindowsGamepads.Update(1, default, true);
        _ = TakeEvents();
        _connectedSlot = -1;

        WindowsGamepads.Read(true, Stopwatch.Frequency);

        Assert.Equal([CreateEvent(InputEventType.GamepadRemoved, 2)], TakeEvents());
    }

    [Fact]
    public void GivenNoXInput_WhenGamepadsAreRead_ThenNothingHappens()
    {
        WindowsGamepads.Read(true, Stopwatch.Frequency);

        Assert.Empty(TakeEvents());
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenWindows_WhenGamepadsAreInitialized_ThenTheyCanBeRead()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "XInput is only on Windows.");

        WindowsGamepads.Initialize();
        WindowsGamepads.Read(true, Stopwatch.Frequency);

        Assert.True(WindowsGamepads.IsAvailable);
    }

    [UnmanagedCallersOnly]
    private static uint GetFakeState(uint slot, XInputState* state)
    {
        const uint NotConnected = 1167;
        ReadSlots.Add((int)slot);
        if (slot != _connectedSlot)
        {
            return NotConnected;
        }

        *state = new XInputState { Gamepad = SouthPressed };
        return 0;
    }

    private static List<(int Tenth, int Slot)> CheckEachTenthOfASecond(int count)
    {
        var checkedSlots = new List<(int Tenth, int Slot)>();
        for (var tenth = 0; tenth < count; tenth++)
        {
            var timestamp = Stopwatch.Frequency + (tenth * Stopwatch.Frequency / 10);
            if (WindowsGamepads.TryChooseSlotToCheck(timestamp, out var slot))
            {
                checkedSlots.Add((tenth, slot));
            }
        }

        return checkedSlots;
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
