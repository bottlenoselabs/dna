// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputTextTests
{
    [Fact]
    public void WhenAKeyAButtonOrATypeIsWritten_ThenItIsWrittenByItsName()
    {
        foreach (var key in Enum.GetValues<Key>())
        {
            Assert.Equal(key.ToString(), Encoding.UTF8.GetString(InputText.GetName(key)));
        }

        foreach (var button in Enum.GetValues<MouseButton>())
        {
            Assert.Equal(button.ToString(), Encoding.UTF8.GetString(InputText.GetName(button)));
        }

        foreach (var button in Enum.GetValues<GamepadButton>())
        {
            Assert.Equal(button.ToString(), Encoding.UTF8.GetString(InputText.GetName(button)));
        }

        foreach (var stick in Enum.GetValues<GamepadStick>())
        {
            Assert.Equal(stick.ToString(), Encoding.UTF8.GetString(InputText.GetName(stick)));
        }

        foreach (var type in Enum.GetValues<InputEventType>())
        {
            Assert.Equal(type.ToString(), Encoding.UTF8.GetString(InputText.GetName(type)));
        }
    }

    [Fact]
    public void WhenAnEventIsWrittenAndRead_ThenItIsReadAsItWasWritten()
    {
        var events = new List<InputEvent>();
        AddMouseMove(events, new Vector2(0.1f, -3), new Vector2(1e-7f, 3.4e38f));
        AddKey(events, InputEventType.KeyDown, Key.NumLock, new Vector2(0.1f, -3));
        AddKey(events, InputEventType.KeyRepeat, Key.A, new Vector2(7, 8));
        AddKey(events, InputEventType.KeyUp, Key.Digit0, new Vector2(7, 8));
        AddMouseButton(events, InputEventType.MouseButtonDown, MouseButton.Forward, new Vector2(412.34766f, 9));
        AddMouseButton(events, InputEventType.MouseButtonUp, MouseButton.Left, new Vector2(412.34766f, 9));
        AddMouseWheel(events, new Vector2(-0.5f, float.Epsilon), new Vector2(1, 2));
        AddText(events, ' ', new Vector2(1, 2));
        AddText(events, 0xE9, new Vector2(1, 2));
        AddText(events, 0x1F642, new Vector2(5, 6));
        AddTextCommand(events, InputTextCommand.SelectAll, new Vector2(5, 6));
        AddTextCommand(events, InputTextCommand.Copy, new Vector2(5, 6));
        AddTextCommand(events, InputTextCommand.Cut, new Vector2(7, 8));
        var writtenPosition = Vector2.Zero;
        var readPosition = Vector2.Zero;
        var line = new byte[InputText.MaximumLineLength];

        for (var i = 0; i < events.Count; i++)
        {
            var length = InputText.WriteEvent(i + 1, events[i], ref writtenPosition, line);
            Assert.Equal((byte)'\n', line[length - 1]);

            var kind = InputText.ReadLine(line.AsSpan(0, length - 1), ref readPosition, out var frame, out _, out _, out var inputEvent);

            Assert.Equal(InputTextLine.Event, kind);
            Assert.Equal(i + 1, frame);
            Assert.Equal(events[i], inputEvent);
        }
    }

    [Theory]
    [InlineData("4 KeyDown W", "4 KeyDown W\n")]
    [InlineData("4 MouseButtonUp Right 3 4", "4 MouseButtonUp Right 3 4\n")]
    [InlineData("4 MouseMove 1.5 2 0 -1", "4 MouseMove 1.5 2 0 -1\n")]
    [InlineData("12  MouseWheel  0 1 ", "12 MouseWheel 0 1\n")]
    [InlineData("4 Text 233", "4 Text 233\n")]
    [InlineData("4 Text 32 3 4", "4 Text 32 3 4\n")]
    [InlineData("4 TextCommand Copy", "4 TextCommand Copy\n")]
    [InlineData("4 GamepadButtonDown 1 South", "4 GamepadButtonDown 1 South\n")]
    [InlineData("4 GamepadButtonUp 4 RightArrow 3 4", "4 GamepadButtonUp 4 RightArrow 3 4\n")]
    [InlineData("4 GamepadStickMove 2 Left 0.5 -0.25", "4 GamepadStickMove 2 Left 0.5 -0.25\n")]
    [InlineData("4 GamepadRemoved 1", "4 GamepadRemoved 1\n")]
    [InlineData("4 GamepadAdded 4", "4 GamepadAdded 4\n")]
    public void WhenAnEventIsWritten_ThenItsPositionIsOnlyWrittenIfTheMouseJumped(string text, string written)
    {
        var position = Vector2.Zero;
        Assert.Equal(InputTextLine.Event, InputText.ReadLine(Encoding.UTF8.GetBytes(text), ref position, out var frame, out _, out _, out var inputEvent));
        var writtenPosition = Vector2.Zero;
        var line = new byte[InputText.MaximumLineLength];

        var length = InputText.WriteEvent(frame, inputEvent, ref writtenPosition, line);

        Assert.Equal(written, Encoding.UTF8.GetString(line, 0, length));
    }

    [Fact]
    public void WhenAFramesTimeIsWrittenAndRead_ThenItIsInSecondsAndTheSame()
    {
        var line = new byte[InputText.MaximumLineLength];
        var position = Vector2.Zero;

        var length = InputText.WriteTime(3, TimeSpan.FromTicks(166667), line);
        var kind = InputText.ReadLine(line.AsSpan(0, length - 1), ref position, out var frame, out var elapsedTime, out _, out _);

        Assert.Equal("3 Time 0.0166667\n", Encoding.UTF8.GetString(line, 0, length));
        Assert.Equal(InputTextLine.Time, kind);
        Assert.Equal(3, frame);
        Assert.Equal(166667, elapsedTime.Ticks);
    }

    [Theory]
    [InlineData(0x0123456789ABCDEFUL, "3 State 0123456789abcdef\n")]
    [InlineData(1UL, "3 State 0000000000000001\n")]
    [InlineData(ulong.MaxValue, "3 State ffffffffffffffff\n")]
    public void WhenAFramesStateHashIsWrittenAndRead_ThenItIsInHexadecimalAndTheSame(ulong stateHash, string written)
    {
        var line = new byte[InputText.MaximumLineLength];
        var position = Vector2.Zero;

        var length = InputText.WriteState(3, stateHash, line);
        var kind = InputText.ReadLine(line.AsSpan(0, length - 1), ref position, out var frame, out _, out var readHash, out _);

        Assert.Equal(written, Encoding.UTF8.GetString(line, 0, length));
        Assert.Equal(InputTextLine.State, kind);
        Assert.Equal(3, frame);
        Assert.Equal(stateHash, readHash);
    }

    [Fact]
    public void WhenALineWithAWidgetIsRead_ThenItsNamesAreTheRestOfTheLine()
    {
        var position = Vector2.Zero;
        var line = "7  MouseMoveTo  \"Solar system\" > [2] > \"New > solar system\" \r"u8;

        var kind = InputText.ReadLine(line, ref position, out var frame, out _, out _, out _);

        Assert.Equal(InputTextLine.Widget, kind);
        Assert.Equal(7, frame);
        Assert.Equal("\"Solar system\" > [2] > \"New > solar system\"", Encoding.UTF8.GetString(InputText.GetWidgetNames(line)));
    }

    [Fact]
    public void WhenALineWithTheLargestSizeIsRead_ThenItHasThatSize()
    {
        var position = Vector2.Zero;
        var line = Encoding.UTF8.GetBytes($"7 Size {InputText.MaximumSide} {InputText.MaximumSide}");

        var kind = InputText.ReadLine(line, ref position, out _, out _, out _, out _);
        InputText.GetSize(line, out var width, out var height);

        Assert.Equal(InputTextLine.Size, kind);
        Assert.Equal(InputText.MaximumSide, width);
        Assert.Equal(InputText.MaximumSide, height);
    }

    [Fact]
    public void WhenALineWithATooLargeSizeIsRead_ThenItIsDamaged()
    {
        var position = Vector2.Zero;
        var line = Encoding.UTF8.GetBytes($"7 Size {InputText.MaximumSide + 1} 1");

        Assert.Equal(InputTextLine.Damaged, InputText.ReadLine(line, ref position, out _, out _, out _, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r")]
    [InlineData("# 1 KeyDown W")]
    public void WhenABlankLineOrACommentIsRead_ThenItIsSkipped(string text)
    {
        var position = Vector2.Zero;

        Assert.Equal(InputTextLine.Empty, InputText.ReadLine(Encoding.UTF8.GetBytes(text), ref position, out _, out _, out _, out _));
    }

    [Theory]
    [InlineData("KeyDown W")]
    [InlineData("0 KeyDown W")]
    [InlineData("-1 KeyDown W")]
    [InlineData("1 KeyDown")]
    [InlineData("1 KeyDown w")]
    [InlineData("1 KeyDown None")]
    [InlineData("1 KeyDown W 3")]
    [InlineData("1 KeyDown W 3 4 5")]
    [InlineData("1 None")]
    [InlineData("1 Jump")]
    [InlineData("1 MouseButtonDown Up")]
    [InlineData("1 MouseMove 1 2 3")]
    [InlineData("1 MouseMove 1 2 3 4 5 6")]
    [InlineData("1 MouseWheel x 1")]
    [InlineData("1 Text")]
    [InlineData("1 Text a")]
    [InlineData("1 Text 65a")]
    [InlineData("4 GamepadButtonDown 1x South")]
    [InlineData("1 Text 9")]
    [InlineData("1 Text 127")]
    [InlineData("1 Text 55296")]
    [InlineData("1 Text 1114112")]
    [InlineData("1 Text 65 3")]
    [InlineData("1 TextCommand")]
    [InlineData("1 TextCommand None")]
    [InlineData("1 TextCommand Paste")]
    [InlineData("1 TextCommand copy")]
    [InlineData("1 Time")]
    [InlineData("1 Time -1")]
    [InlineData("1 Time 1 2")]
    [InlineData("1 State")]
    [InlineData("1 State 1")]
    [InlineData("1 State 0123456789ABCDEF")]
    [InlineData("1 State 0123456789abcdeg")]
    [InlineData("1 State 0123456789abcdef0")]
    [InlineData("1 State 0123456789abcdef 1")]
    [InlineData("1 MouseMoveTo")]
    [InlineData("1 MouseMoveTo Window")]
    [InlineData("1 MouseMoveTo \"Window")]
    [InlineData("1 MouseMoveTo \"Window\" >")]
    [InlineData("1 MouseMoveTo \"Window\" >  > \"Button\"")]
    [InlineData("1 MouseMoveTo \"Window\" \"Button\"")]
    [InlineData("1 MouseMoveTo \"Window\" > Button")]
    [InlineData("1 MouseMoveTo \"Window\" > \"\"")]
    [InlineData("1 MouseMoveTo \"Window\" > [x]")]
    [InlineData("1 MouseMoveTo \"Window\" > [2")]
    [InlineData("4 GamepadButtonDown 0 South")]
    [InlineData("4 GamepadButtonDown 5 South")]
    [InlineData("4 GamepadButtonDown South")]
    [InlineData("4 GamepadButtonUp 1 Nowhere")]
    [InlineData("4 GamepadStickMove 1 Middle 0 0")]
    [InlineData("4 GamepadStickMove 1 Left 0")]
    [InlineData("4 GamepadStickMove 1 Left 1 1")]
    [InlineData("4 GamepadRemoved")]
    [InlineData("4 GamepadAdded 5")]
    public void WhenALineThatIsNotATimeAStateAnEventOrAWidgetIsRead_ThenItIsDamaged(string text)
    {
        var position = Vector2.Zero;

        Assert.Equal(InputTextLine.Damaged, InputText.ReadLine(Encoding.UTF8.GetBytes(text), ref position, out _, out _, out _, out _));
    }

    private static void AddMouseMove(
        List<InputEvent> events,
        Vector2 position,
        Vector2 movement)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position,
            MouseMovement = movement
        };
        events.Add(inputEvent);
    }

    private static void AddKey(
        List<InputEvent> events,
        InputEventType type,
        Key key,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key,
            MousePosition = position
        };
        events.Add(inputEvent);
    }

    private static void AddMouseButton(
        List<InputEvent> events,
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
        events.Add(inputEvent);
    }

    private static void AddText(
        List<InputEvent> events,
        int character,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character,
            MousePosition = position
        };
        events.Add(inputEvent);
    }

    private static void AddTextCommand(
        List<InputEvent> events,
        InputTextCommand command,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.TextCommand,
            TextCommand = command,
            MousePosition = position
        };
        events.Add(inputEvent);
    }

    private static void AddMouseWheel(
        List<InputEvent> events,
        Vector2 wheel,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = wheel,
            MousePosition = position
        };
        events.Add(inputEvent);
    }
}
